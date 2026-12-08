using UnityEngine;

/// <summary>
/// Büyük tehdidin "havası": uyarı süresince ekran giderek temanın rengine döner ve temaya uygun parçacıklar çıkar (kar, kül,
/// kıvılcım, sis, kor); etki anında temanın renginde güçlü bir parlama ve kamera sarsıntısı olur, ton yavaşça söner.
/// Tek kişilikte <see cref="ThreatDirector"/>, ağda <see cref="NetThreatRenderer"/> her kare durumu bildirir. Yalnızca görüntüdür.
/// Işıklandırma açıkken (grafik kalitesi Orta/Yüksek) temanın asıl havasını <see cref="AtmosphereDirector"/> global ışıkla verir;
/// o zaman ekran tonu hafifler (<see cref="GameConfig.threatOverlayWithLighting"/>). Ton katmanı ışıktan etkilenmez.
/// </summary>
public class ThreatAtmosphere : MonoBehaviour
{
    const int OverlayOrder = 30;

    SpriteRenderer overlay;
    Camera cam;
    ThreatFxPreset preset;
    float tint;            // Şu anki ton yoğunluğu
    float targetTint;
    float flash;           // Etki parlaması (ayrı, hızlı söner)
    Color flashColor = Color.white;
    float spawnBudget;
    float spawnBudgetSecond;
    float intensity;       // 0..1 uyarının ilerleyişi (parçacık yoğunluğu)
    float lastReport = -1f;
    float dim;             // Işık titremesinde anlık kararma (0..1)
    const float FlickerDim = 0.55f;      // Kararma ne kadar koyu
    const float FlickerRecover = 7f;     // Kararmanın sönme hızı (1/sn)

    /// <summary>Ana kameradaki atmosfer bileşeni (yoksa kurar).</summary>
    public static ThreatAtmosphere Instance
    {
        get
        {
            Camera main = Camera.main;
            if (main == null) return null;
            var a = main.GetComponent<ThreatAtmosphere>();
            if (a == null) a = main.gameObject.AddComponent<ThreatAtmosphere>();
            return a;
        }
    }

    /// <summary>
    /// Bu kare süren bir tehdit var: <paramref name="fx"/> teması, <paramref name="progress"/> uyarının ilerleyişi (0 başı,
    /// 1 etki anı). Her kare çağrılmalı; çağrılmazsa ton söner.
    /// </summary>
    public void Report(string fx, float progress)
    {
        ThreatFxPreset p = ThreatFxPreset.For(fx);
        if (p == null) return;
        preset = p;
        intensity = Mathf.Clamp01(progress);
        targetTint = preset.MaxTint * Mathf.SmoothStep(0f, 1f, intensity);
        lastReport = Time.time;
    }

    /// <summary>Etki anı: temanın renginde parlama, sert sarsıntı, ton bir süre kalıp söner.</summary>
    public void Impact(string fx)
    {
        ThreatFxPreset p = ThreatFxPreset.For(fx);
        if (p != null) preset = p;
        flashColor = p != null ? p.Flash : Color.white;
        flash = 0.9f;
        if (p != null) tint = Mathf.Max(tint, p.MaxTint);
        CameraShake.Shake(0.45f, 0.6f);
        AtmosphereDirector.Instance?.Impact(fx); // Global ışık da temanın renginde parlar (Düşük ayarda etkisiz)
    }

    /// <summary>Etki parlamasının rengi (ekran arayüzündeki parlama bunu kullanır).</summary>
    public Color FlashColor => flashColor;

    /// <summary>Süren (ya da sönmekte olan) tehdidin teması; yoksa null. Ortam havası bunu okur.</summary>
    public string AmbientFx => preset != null && tint > 0.001f ? preset.Name : null;

    /// <summary>Tehdit havasının ağırlığı (0..1): uyarı ilerledikçe artar, etkiden sonra yavaşça söner.</summary>
    public float AmbientWeight => preset != null && preset.MaxTint > 0f ? Mathf.Clamp01(tint / preset.MaxTint) : 0f;

    void LateUpdate()
    {
        if (cam == null) cam = GetComponent<Camera>();
        if (overlay == null) BuildOverlay();

        bool reported = Time.time - lastReport < 0.2f;
        if (!reported)
        {
            float fade = preset != null ? preset.MaxTint / Mathf.Max(0.2f, preset.AfterglowSeconds) : 1f;
            targetTint = 0f;
            tint = Mathf.MoveTowards(tint, 0f, fade * Time.deltaTime);
            intensity = 0f;
        }
        else tint = Mathf.MoveTowards(tint, targetTint, Time.deltaTime * 0.5f);

        flash = Mathf.MoveTowards(flash, 0f, Time.deltaTime * 1.2f);

        // Floresan titremesi (backrooms): rastgele anlarda ekran bir an kararır.
        if (reported && preset != null && preset.FlickersPerSecond > 0f && Random.value < preset.FlickersPerSecond * Time.deltaTime)
            dim = FlickerDim * Random.Range(0.6f, 1f);
        dim = Mathf.MoveTowards(dim, 0f, FlickerRecover * Time.deltaTime);

        // Işıklandırma açıksa havayı global ışık verir: ekran tonu ve titreme kararması hafifler (iki kez boyanmasın).
        float overlayScale = OverlayScale();
        float shownTint = tint * overlayScale;
        float shownDim = dim * overlayScale;

        // Ton + parlama birlikte; parlama baskın.
        Color c = preset != null ? preset.Tint : Color.white;
        c = Color.Lerp(c, flashColor, flash);
        c = Color.Lerp(c, Color.black, shownDim / Mathf.Max(0.01f, Mathf.Max(shownTint, flash) + shownDim));
        c.a = Mathf.Clamp01(Mathf.Max(shownTint, flash) + shownDim);
        overlay.color = c;
        overlay.enabled = c.a > 0.003f;

        FitOverlay();
        if (reported && preset != null) SpawnParticles();
    }

    /// <summary>Ekran tonunun çarpanı: ışıklandırma açık ve temanın ortam havası tanımlıysa azalır, değilse 1.</summary>
    float OverlayScale()
    {
        if (preset == null || !GraphicsQualityRules.Lighting(SettingsService.Graphics)) return 1f;
        if (LightCatalog.Rules.ThreatAmbient(preset.Name) == null) return 1f;
        GameConfig config = GameConfigLoader.Get();
        return config != null ? Mathf.Clamp01(config.threatOverlayWithLighting) : 1f;
    }

    void BuildOverlay()
    {
        var go = new GameObject("Tehdit havası");
        go.transform.SetParent(transform, false);
        overlay = go.AddComponent<SpriteRenderer>();
        overlay.sprite = SpriteFactory.Square();
        overlay.sortingOrder = OverlayOrder;
        UnlitSprite.Apply(overlay); // Ton katmanı ışıktan etkilenmez (gece kendi rengini korur)
        overlay.enabled = false;
    }

    void FitOverlay()
    {
        if (cam == null || !cam.orthographic) return;
        float h = cam.orthographicSize * 2f;
        float w = h * cam.aspect;
        Vector2 spriteSize = overlay.sprite != null ? (Vector2)overlay.sprite.bounds.size : Vector2.one;
        overlay.transform.localPosition = new Vector3(0f, 0f, 1f);
        overlay.transform.localScale = new Vector3(w / Mathf.Max(0.01f, spriteSize.x) * 1.1f, h / Mathf.Max(0.01f, spriteSize.y) * 1.1f, 1f);
    }

    /// <summary>Görünen alanın içine temanın parçacıklarını saçar; uyarı ilerledikçe yoğunlaşır.</summary>
    void SpawnParticles()
    {
        float rate = preset.ParticlesPerSecond * (0.25f + 0.75f * intensity);
        spawnBudget += rate * Time.deltaTime;
        spawnBudgetSecond += rate * 0.5f * Time.deltaTime;

        while (spawnBudget >= 1f) { spawnBudget -= 1f; SpawnOne(preset.Particles); }
        if (preset.SecondParticles != ThreatFxPreset.ParticleKind.None)
            while (spawnBudgetSecond >= 1f) { spawnBudgetSecond -= 1f; SpawnOne(preset.SecondParticles); }
        else spawnBudgetSecond = 0f;
    }

    void SpawnOne(ThreatFxPreset.ParticleKind kind)
    {
        if (cam == null) return;
        float h = cam.orthographicSize;
        float w = h * cam.aspect;
        Vector2 center = transform.position;
        Vector2 at = center + new Vector2(Random.Range(-w, w), Random.Range(-h, h));

        switch (kind)
        {
            case ThreatFxPreset.ParticleKind.Snow:
                BloodDrop.Spawn(at, new Vector2(Random.Range(-0.6f, 0.2f), 0f), Random.Range(2f, 5f), -0.5f, Random.Range(0.12f, 0.22f), preset.ParticleColor, false);
                break;
            case ThreatFxPreset.ParticleKind.Ash:
                BloodDrop.Spawn(at, new Vector2(Random.Range(-0.4f, 0.4f), 0f), Random.Range(2f, 4f), -0.2f, Random.Range(0.1f, 0.18f),
                                new Color(0.35f, 0.33f, 0.32f, 0.8f), false);
                break;
            case ThreatFxPreset.ParticleKind.Sparks:
                BloodDrop.Spawn(at, Random.insideUnitCircle * 0.8f, Random.Range(1f, 3f), Random.Range(1f, 3f), Random.Range(0.1f, 0.18f), preset.ParticleColor, false);
                break;
            case ThreatFxPreset.ParticleKind.Embers:
                // Yerden yükselen korlar: yüksek dikey hız, kısa ömür.
                BloodDrop.Spawn(at, new Vector2(Random.Range(-0.3f, 0.3f), Random.Range(0.4f, 1f)), 0.05f, Random.Range(6f, 10f), Random.Range(0.1f, 0.2f),
                                Color.Lerp(preset.ParticleColor, new Color(1f, 0.9f, 0.3f), Random.value), false);
                break;
            case ThreatFxPreset.ParticleKind.Rain:
                // Yukarıdan hızla düşen ince damlalar (iz bırakmaz).
                BloodDrop rain = BloodDrop.Spawn(at, new Vector2(-1.2f, 0f), Random.Range(7f, 11f), -8f, 0.15f, preset.ParticleColor, false);
                rain.transform.localScale = new Vector3(0.14f, Random.Range(0.7f, 1f), 1f); // İnce uzun çizgi
                break;
            case ThreatFxPreset.ParticleKind.Dust:
                // Yerden savrulan toz: yatay sürüklenir, alçakta kalır.
                BloodDrop dust = BloodDrop.Spawn(at, new Vector2(Random.Range(2.5f, 4.5f), Random.Range(-0.3f, 0.3f)), Random.Range(0.5f, 2f), Random.Range(1f, 2.5f),
                                                 0.25f, preset.ParticleColor, false);
                dust.transform.localScale = new Vector3(Random.Range(0.35f, 0.6f), Random.Range(0.15f, 0.25f), 1f); // Yatay savrulan toz
                break;
            case ThreatFxPreset.ParticleKind.Fog:
                FogPuff.Spawn(at, preset.ParticleColor, Random.Range(2f, 4f), Random.Range(3f, 5f));
                break;
        }
    }
}
