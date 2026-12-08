using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

/// <summary>
/// Sahnenin havası (ana kamerada): global 2D ışığın rengi ve parlaklığı haritaya ve süren büyük tehdide göre değişir (lights.json
/// "maps"/"threats"; köy sıcak, kar soğuk, gece kararır ama okunur kalır, backrooms titrer), etki anında global ışık parlar
/// (atom bombası: beyaz flaş → turuncu). Post-processing (renk düzeltme, vinyet, Yüksek'te bloom) bir Volume ile uygulanır.
/// Ortam parçacıkları: havada toz, lav/alev üstünde kıvılcım (ışık tanımındaki "sparks"), karanlıkta ateş böcekleri.
/// Grafik kalitesi Düşük'te bunların hepsi kapanır: beyaz global ışık, post-processing yok (eski görünüm).
/// Tehdidin teması ve ilerleyişi <see cref="ThreatAtmosphere"/>'den okunur. Yalnızca görüntüdür.
/// Aşama 2a (Orta ve Yüksek): ışığın bir kısmını gölge yönünün tersinden vuran normal map'li bir "güneş" verir (<see cref="SunMath"/>): katmanlı
/// karakter ve yaratıkların güneşe bakan yanı aydınlanır, arkası gölgede kalır; düz zemin aynı parlaklıkta kalır. 3/4 görünüm
/// çarpanını (<see cref="SpriteStack.TiltScale"/>) her kare yazar; kalite değişince katmanlı dilim önbelleğini boşaltır.
/// </summary>
[DefaultExecutionOrder(10005)]
public class AtmosphereDirector : MonoBehaviour
{
    const int VolumePriority = 50;
    const string FireflyEvent = "firefly";

    Camera cam;
    GameConfig config;
    Light2D global;
    bool ownsGlobal;
    Light2D sun;
    GraphicsQuality lastQuality;
    bool qualityKnown;
    Volume volume;
    VolumeProfile profile;
    Bloom bloom;
    ColorAdjustments colorAdjustments;
    Vignette vignette;
    UniversalAdditionalCameraData cameraData;

    AmbientState current = AmbientState.Neutral;
    bool placed;
    float flash;
    Color flashColor = Color.white;
    float flickerDim;
    float dustBudget;
    float sparkBudget;
    float fireflyBudget;
    readonly List<LightEmitter> sparkSources = new List<LightEmitter>();

    /// <summary>Ortamın karanlığı (0 gündüz, 1 gece); "yalnızca karanlıkta" ışıklar ve gölgeler bunu okur.</summary>
    public static float Darkness { get; private set; }

    /// <summary>Gölgelerin uzandığı yön (ışığın tersi; birim vektör).</summary>
    public static Vector2 ShadowDirection { get; private set; } = new Vector2(0.8f, -0.6f);

    /// <summary>Şu an uygulanan hava (test ve hata ayıklama için).</summary>
    public AmbientState Current => current;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void ResetStatics()
    {
        Darkness = 0f;
        ShadowDirection = new Vector2(0.8f, -0.6f);
    }

    /// <summary>Ana kameradaki yönetmen (yoksa kurar).</summary>
    public static AtmosphereDirector Instance
    {
        get
        {
            Camera main = Camera.main;
            return main != null ? Ensure(main.gameObject) : null;
        }
    }

    /// <summary>Kameraya yönetmeni ve ışık havuzunu ekler (varsa olanı döner).</summary>
    public static AtmosphereDirector Ensure(GameObject cameraObject)
    {
        if (cameraObject == null) return null;
        var director = cameraObject.GetComponent<AtmosphereDirector>();
        if (director == null) director = cameraObject.AddComponent<AtmosphereDirector>();
        DynamicLightPool.Ensure(cameraObject);
        return director;
    }

    /// <summary>Büyük tehdidin etki anı: temanın flaş rengi global ışıkta parlar ve yavaşça söner.</summary>
    public void Impact(string fx)
    {
        AmbientDefinition threat = LightCatalog.Rules.ThreatAmbient(fx);
        if (threat == null || threat.flashIntensity <= 0f) return;
        flashColor = LightRules.ParseColor(threat.flash, Color.white);
        flash = Mathf.Max(flash, threat.flashIntensity * SettingsService.ScreenFlashScale);
    }

    void Awake()
    {
        cam = GetComponent<Camera>();
        config = GameConfigLoader.Get();
        ShadowDirection = config.softShadowDirection.sqrMagnitude > 0.0001f ? config.softShadowDirection.normalized : Vector2.down;
    }

    void OnDestroy()
    {
        if (profile != null) Destroy(profile);
        if (volume != null) Destroy(volume.gameObject);
        if (ownsGlobal && global != null) Destroy(global.gameObject);
        if (sun != null) Destroy(sun.gameObject);
    }

    void LateUpdate()
    {
        if (config == null) return;
        GraphicsQuality quality = SettingsService.Graphics;
        EnsureGlobalLight();
        if (qualityKnown && quality != lastQuality) StackLibrary.Clear(); // Dilimler yeni ayarla (normal map'li/siz) yeniden kesilsin
        lastQuality = quality;
        qualityKnown = true;
        SpriteStack.TiltScale = GraphicsQualityRules.StackTilt(quality, config);

        float dt = Time.unscaledDeltaTime;
        bool lighting = GraphicsQualityRules.Lighting(quality);
        AmbientState target = lighting ? TargetAmbient() : AmbientState.Neutral;
        float blend = placed ? 1f - Mathf.Exp(-config.ambientBlendSpeed * dt) : 1f;
        current = AmbientState.Lerp(current, target, blend);
        placed = true;

        // Floresan titremesi: rastgele anlarda global ışık bir an kararır.
        if (lighting && current.Flicker > 0f && Random.value < current.Flicker * dt)
            flickerDim = config.ambientFlickerDim * Random.Range(0.6f, 1f);
        flickerDim = Mathf.MoveTowards(flickerDim, 0f, config.ambientFlickerRecover * dt);
        flash = Mathf.MoveTowards(flash, 0f, dt / Mathf.Max(0.05f, config.ambientFlashSeconds));
        if (!lighting) { flash = 0f; flickerDim = 0f; }

        bool sunOn = lighting && GraphicsQualityRules.NormalMaps(quality) && Light2DNormals.Supported;
        float share = sunOn ? SunMath.Share(config.sunShare, config.normalMapMinBrightness) : 0f;
        float lit = current.Intensity * (1f - flickerDim);
        if (global != null)
        {
            float glow = flash / (1f + flash);
            global.color = Color.Lerp(current.LightColor, flashColor, glow);
            global.intensity = lit * (1f - share) + flash;
        }
        UpdateSun(sunOn, lit * share);
        Darkness = lighting ? LightRules.Darkness(current.Intensity, config.darkLightsFrom, config.darkLightsFull) : 0f;

        ApplyPost(quality);
        SpawnParticles(quality, dt);
    }

    /// <summary>
    /// Güneş: kameranın gölge yönünün tersinde, yüksekte duran büyük bir ışık. Düz zemine <paramref name="flatIntensity"/> kadar ışık
    /// düşecek şekilde parlaklığı ayarlanır (toplam parlaklık değişmez, yalnızca yan yüzler ayrışır).
    /// </summary>
    void UpdateSun(bool on, float flatIntensity)
    {
        if (!on)
        {
            if (sun != null && sun.enabled) sun.enabled = false;
            return;
        }
        if (sun == null)
        {
            var go = new GameObject("Güneş (normal map ışığı)");
            sun = go.AddComponent<Light2D>();
            sun.lightType = Light2D.LightType.Point;
            sun.shadowsEnabled = false;
        }

        Vector2 offset = SunMath.Offset(ShadowDirection, config.sunDistance);
        Vector3 at = cam != null ? cam.transform.position : Vector3.zero;
        sun.transform.position = new Vector3(at.x + offset.x, at.y + offset.y, 0f);
        float radius = config.sunDistance + config.sunReach;
        sun.pointLightOuterRadius = radius;
        sun.pointLightInnerRadius = radius * 0.98f;
        sun.falloffIntensity = 0f;
        sun.color = current.LightColor;
        sun.intensity = SunMath.IntensityForFlat(flatIntensity, config.sunDistance, config.sunHeight);
        Light2DNormals.Apply(sun, true, config.sunHeight);
        if (!sun.enabled) sun.enabled = true;
    }

    /// <summary>Haritanın teması ve süren tehdidin havası karışımı.</summary>
    AmbientState TargetAmbient()
    {
        TerrainView terrain = TerrainView.Active;
        string mapId = terrain != null && !terrain.Hidden ? terrain.ThemeId : null;
        ThreatAtmosphere threat = GetComponent<ThreatAtmosphere>();
        string fx = threat != null ? threat.AmbientFx : null;
        float weight = threat != null ? threat.AmbientWeight : 0f;
        return LightCatalog.Rules.Ambient(mapId, fx, weight, config.nightMinGlobalIntensity);
    }

    /// <summary>Sahnedeki global ışığı bulur; yoksa kurar (ışık kaynakları eklenince sahne kararmasın diye).</summary>
    void EnsureGlobalLight()
    {
        if (global != null) return;
        foreach (Light2D each in FindObjectsByType<Light2D>(FindObjectsInactive.Exclude))
        {
            if (each.lightType != Light2D.LightType.Global) continue;
            global = each;
            return;
        }

        var go = new GameObject("Global ışık (atmosfer)");
        global = go.AddComponent<Light2D>();
        global.lightType = Light2D.LightType.Global;
        global.color = Color.white;
        global.intensity = 1f;
        ownsGlobal = true;
    }

    /// <summary>Renk düzeltme, vinyet ve bloom; Düşük'te post-processing tamamen kapalı.</summary>
    void ApplyPost(GraphicsQuality quality)
    {
        bool post = GraphicsQualityRules.PostProcessing(quality);
        if (cam != null)
        {
            if (cameraData == null) cameraData = cam.GetUniversalAdditionalCameraData();
            if (cameraData != null && cameraData.renderPostProcessing != post) cameraData.renderPostProcessing = post;
        }
        if (!post)
        {
            if (volume != null && volume.enabled) volume.enabled = false;
            return;
        }

        EnsureVolume();
        if (!volume.enabled) volume.enabled = true;

        colorAdjustments.colorFilter.value = current.Filter;
        colorAdjustments.saturation.value = current.Saturation;
        colorAdjustments.contrast.value = current.Contrast;
        vignette.intensity.value = Mathf.Clamp01(current.Vignette * config.vignetteScale);

        bool bloomOn = GraphicsQualityRules.Bloom(quality, SettingsService.Current.bloom);
        bloom.active = bloomOn;
        bloom.intensity.value = config.bloomIntensity * current.Bloom;
        bloom.threshold.value = config.bloomThreshold;
        bloom.scatter.value = config.bloomScatter;
    }

    void EnsureVolume()
    {
        if (volume != null) return;
        profile = ScriptableObject.CreateInstance<VolumeProfile>();
        profile.name = "Atmosfer (çalışma anı)";

        colorAdjustments = profile.Add<ColorAdjustments>(true);
        vignette = profile.Add<Vignette>(true);
        vignette.smoothness.Override(0.45f);
        vignette.color.Override(Color.black);
        bloom = profile.Add<Bloom>(true);

        var go = new GameObject("Atmosfer hacmi");
        volume = go.AddComponent<Volume>();
        volume.isGlobal = true;
        volume.priority = VolumePriority;
        volume.sharedProfile = profile;
    }

    /// <summary>Havada toz, ışık kaynaklarının üstünde kıvılcım, karanlıkta ateş böcekleri (kaliteye göre azalır).</summary>
    void SpawnParticles(GraphicsQuality quality, float dt)
    {
        if (cam == null || !cam.orthographic) return;
        float scale = GraphicsQualityRules.ParticleScale(quality, config);
        if (scale <= 0f || Time.timeScale <= 0f) return;

        float halfHeight = cam.orthographicSize;
        float halfWidth = halfHeight * cam.aspect;
        Vector2 center = cam.transform.position;
        bool room = AmbientMote.Alive < config.maxAmbientMotes;

        dustBudget += config.ambientDustPerSecond * scale * dt;
        while (dustBudget >= 1f)
        {
            dustBudget -= 1f;
            if (!room) continue;
            Vector2 at = center + new Vector2(Random.Range(-halfWidth, halfWidth), Random.Range(-halfHeight, halfHeight));
            Color dust = Color.Lerp(current.LightColor, Color.white, 0.5f);
            dust.a = config.ambientDustAlpha;
            AmbientMote.Spawn(at, new Vector2(Random.Range(0.05f, 0.3f), Random.Range(-0.05f, 0.15f)), Random.Range(3f, 6f), Random.Range(0.05f, 0.09f), dust);
        }

        CollectSparkSources(center, halfWidth + 1f, halfHeight + 1f);
        float sparkRate = 0f;
        foreach (LightEmitter each in sparkSources) sparkRate += each.Definition.sparks;
        sparkBudget += sparkRate * scale * dt;
        while (sparkBudget >= 1f)
        {
            sparkBudget -= 1f;
            if (!room || sparkSources.Count == 0) continue;
            LightEmitter source = sparkSources[Random.Range(0, sparkSources.Count)];
            Color c = Color.Lerp(source.CurrentColor, new Color(1f, 0.9f, 0.4f), Random.value);
            Vector2 at = (Vector2)source.transform.position + Random.insideUnitCircle * 0.4f;
            AmbientMote.Spawn(at, new Vector2(Random.Range(-0.3f, 0.3f), Random.Range(0.6f, 1.4f)), Random.Range(0.6f, 1.2f), Random.Range(0.05f, 0.08f), c);
        }

        fireflyBudget += config.ambientFirefliesPerSecond * Darkness * scale * dt;
        while (fireflyBudget >= 1f)
        {
            fireflyBudget -= 1f;
            if (!room) continue;
            LightDefinition firefly = LightCatalog.Rules.Event(FireflyEvent);
            Color c = firefly != null ? LightRules.ParseColor(firefly.color, new Color(0.8f, 1f, 0.4f)) : new Color(0.8f, 1f, 0.4f);
            Vector2 at = center + new Vector2(Random.Range(-halfWidth, halfWidth), Random.Range(-halfHeight, halfHeight));
            AmbientMote.Spawn(at, Random.insideUnitCircle * 0.3f, Random.Range(3f, 5f), 0.07f, c, Random.Range(0.4f, 0.9f));
        }
    }

    void CollectSparkSources(Vector2 center, float halfWidth, float halfHeight)
    {
        sparkSources.Clear();
        IReadOnlyList<LightEmitter> all = LightEmitter.Active;
        for (int i = 0; i < all.Count; i++)
        {
            LightEmitter each = all[i];
            if (each == null || each.Definition == null || each.Definition.sparks <= 0f) continue;
            Vector2 offset = (Vector2)each.transform.position - center;
            if (Mathf.Abs(offset.x) > halfWidth || Mathf.Abs(offset.y) > halfHeight) continue;
            sparkSources.Add(each);
        }
    }
}
