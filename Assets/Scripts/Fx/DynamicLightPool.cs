using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering.Universal;

/// <summary>
/// Dinamik 2D ışık havuzu (ana kamerada): her kare etkin <see cref="LightEmitter"/>'lar arasından kameraya en yakın ve en parlak
/// olanları seçer (<see cref="LightRules.Select"/>) ve onlara sınırlı sayıda <c>Light2D</c> dağıtır. Sınır grafik kalitesinden gelir
/// (<see cref="GraphicsQualityRules.MaxLights"/>; Düşük'te 0 = eski düz görünüm). Yalnızca görüntüdür.
/// </summary>
[DefaultExecutionOrder(10020)] // Kamera ve sarsıntı yerleştikten sonra
public class DynamicLightPool : MonoBehaviour
{
    readonly List<Light2D> lights = new List<Light2D>();
    readonly List<Vector2> positions = new List<Vector2>();
    readonly List<float> brightness = new List<float>();
    readonly List<LightEmitter> candidates = new List<LightEmitter>();
    readonly List<int> chosen = new List<int>();

    Camera cam;
    GameConfig config;

    /// <summary>Şu an aynı anda yanabilecek ışık sayısı (0 ise ışıklar kapalı; flaş kurulmaz).</summary>
    public static int Budget { get; private set; }

    /// <summary>Şu an yanan ışık sayısı (performans ölçümü ve test için).</summary>
    public static int LitCount { get; private set; }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void ResetStatics()
    {
        Budget = 0;
        LitCount = 0;
    }

    /// <summary>Kameraya havuzu ekler (varsa olanı döner).</summary>
    public static DynamicLightPool Ensure(GameObject cameraObject)
    {
        if (cameraObject == null) return null;
        var pool = cameraObject.GetComponent<DynamicLightPool>();
        if (pool == null) pool = cameraObject.AddComponent<DynamicLightPool>();
        return pool;
    }

    void Awake()
    {
        cam = GetComponent<Camera>();
        config = GameConfigLoader.Get();
        Budget = GraphicsQualityRules.MaxLights(SettingsService.Graphics, config);
    }

    void OnDisable()
    {
        foreach (Light2D light in lights) if (light != null) light.enabled = false;
        LitCount = 0;
    }

    void LateUpdate()
    {
        if (config == null) config = GameConfigLoader.Get();
        Budget = GraphicsQualityRules.MaxLights(SettingsService.Graphics, config);

        chosen.Clear();
        if (Budget > 0 && cam != null) Choose();

        while (lights.Count < chosen.Count) lights.Add(CreateLight(lights.Count));

        float time = Time.time;
        float darkness = AtmosphereDirector.Darkness;
        bool normals = GraphicsQualityRules.NormalMaps(SettingsService.Graphics); // Orta/Yüksek'te ışığa bakan yüz aydınlanır
        for (int i = 0; i < lights.Count; i++)
        {
            Light2D light = lights[i];
            if (i >= chosen.Count)
            {
                if (light.enabled) light.enabled = false;
                continue;
            }

            LightEmitter emitter = candidates[chosen[i]];
            LightDefinition definition = emitter.Definition;
            float radius = Mathf.Max(0.1f, definition.radius * emitter.RadiusScale);
            light.transform.position = new Vector3(positions[chosen[i]].x, positions[chosen[i]].y, 0f);
            light.color = emitter.CurrentColor;
            light.intensity = LightRules.Brightness(definition, time, emitter.Age, emitter.Seed, darkness) * emitter.IntensityScale;
            light.pointLightOuterRadius = radius;
            light.pointLightInnerRadius = radius * config.lightInnerRadiusRatio;
            light.falloffIntensity = config.lightFalloff;
            Light2DNormals.Apply(light, normals, config.lightNormalHeight);
            if (!light.enabled) light.enabled = true;
        }
        LitCount = chosen.Count;
    }

    /// <summary>Görünen alanın (ve biraz dışının) içindeki kaynaklardan bütçe kadarını seçer.</summary>
    void Choose()
    {
        positions.Clear();
        brightness.Clear();
        candidates.Clear();

        float time = Time.time;
        float darkness = AtmosphereDirector.Darkness;
        IReadOnlyList<LightEmitter> all = LightEmitter.Active;
        for (int i = 0; i < all.Count; i++)
        {
            LightEmitter emitter = all[i];
            if (emitter == null || emitter.Definition == null || !emitter.isActiveAndEnabled) continue;
            candidates.Add(emitter);
            positions.Add(emitter.transform.position);
            brightness.Add(LightRules.Brightness(emitter.Definition, time, emitter.Age, emitter.Seed, darkness) * emitter.IntensityScale);
        }

        float halfHeight = cam.orthographic ? cam.orthographicSize : 10f;
        float halfWidth = halfHeight * cam.aspect;
        float reach = Mathf.Sqrt(halfWidth * halfWidth + halfHeight * halfHeight) + config.lightCullMargin;
        LightRules.Select(positions, brightness, cam.transform.position, reach, Budget, chosen);
    }

    Light2D CreateLight(int index)
    {
        var go = new GameObject("Dinamik ışık " + index);
        go.transform.SetParent(transform, false);
        var light = go.AddComponent<Light2D>();
        light.lightType = Light2D.LightType.Point;
        light.shadowsEnabled = false;
        light.enabled = false;
        return light;
    }
}
