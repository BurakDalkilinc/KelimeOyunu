using UnityEngine;

/// <summary>
/// Grafik kalitesine göre hangi efektin ne kadar açık olduğu (düz C#, test edilebilir): aynı anda en çok kaç ışık, post-processing,
/// bloom, yumuşak gölge, ortam parçacığı çarpanı. İlk açılışta ekran kartına göre otomatik seviye seçer.
/// </summary>
public static class GraphicsQualityRules
{
    /// <summary>Ayar kaydında "henüz seçilmedi" (ilk açılışta otomatik seçilir).</summary>
    public const int Unset = -1;

    /// <summary>Ayar değerini seviyeye çevirir; tanınmayan değer Orta.</summary>
    public static GraphicsQuality FromInt(int value)
    {
        if (value == (int)GraphicsQuality.Low) return GraphicsQuality.Low;
        if (value == (int)GraphicsQuality.High) return GraphicsQuality.High;
        return GraphicsQuality.Medium;
    }

    /// <summary>Sıradaki seviye (ayar düğmesi: Düşük → Orta → Yüksek → Düşük).</summary>
    public static GraphicsQuality Next(GraphicsQuality quality) => (GraphicsQuality)(((int)quality + 1) % 3);

    /// <summary>Aynı anda yanabilecek dinamik ışık sayısı: Düşük'te 0 (eski düz görünüm).</summary>
    public static int MaxLights(GraphicsQuality quality, GameConfig config)
    {
        if (config == null) return 0;
        switch (quality)
        {
            case GraphicsQuality.High: return Mathf.Max(0, config.maxDynamicLights);
            case GraphicsQuality.Medium: return Mathf.Clamp(config.maxDynamicLightsMedium, 0, Mathf.Max(0, config.maxDynamicLights));
            default: return 0;
        }
    }

    /// <summary>Işıklandırma (global ışığın rengi, gece kararması, ışık kaynakları) açık mı? Düşük'te kapalı.</summary>
    public static bool Lighting(GraphicsQuality quality) => quality != GraphicsQuality.Low;

    /// <summary>Post-processing (renk düzeltme, vinyet) açık mı? Düşük'te kapalı.</summary>
    public static bool PostProcessing(GraphicsQuality quality) => quality != GraphicsQuality.Low;

    /// <summary>Bloom (parlama) açık mı? Yalnızca Yüksek'te ve oyuncu "Parlama"yı kapatmadıysa.</summary>
    public static bool Bloom(GraphicsQuality quality, bool bloomSetting) => quality == GraphicsQuality.High && bloomSetting;

    /// <summary>Karakter ve yaratıkların altında yumuşak gölge: Düşük'te yok.</summary>
    public static bool SoftShadows(GraphicsQuality quality) => quality != GraphicsQuality.Low;

    /// <summary>Normal map (ışığa bakan yüz aydınlanır, arkası gölgede) ve güneş ışığı: Orta ve Yüksek'te; Düşük'te eski düz görünüm.</summary>
    public static bool NormalMaps(GraphicsQuality quality) => quality != GraphicsQuality.Low;

    /// <summary>
    /// Katmanlı çizimlerin (karakter, yaratık, araç) dilim kaymasının çarpanı: 3/4 görünüm için yığınlar biraz daha yüksek çizilir.
    /// Düşük'te 1 (eski görünüm). Yalnızca görüntü; çarpışma ve menzil değişmez.
    /// </summary>
    public static float StackTilt(GraphicsQuality quality, GameConfig config)
    {
        if (config == null || quality == GraphicsQuality.Low) return 1f;
        return Mathf.Clamp(config.stackTiltLayerScale, 1f, 3f);
    }

    /// <summary>Ortam parçacıklarının (toz, kıvılcım, ateş böceği) çarpanı.</summary>
    public static float ParticleScale(GraphicsQuality quality, GameConfig config)
    {
        if (config == null) return 0f;
        switch (quality)
        {
            case GraphicsQuality.High: return 1f;
            case GraphicsQuality.Medium: return Mathf.Clamp01(config.ambientParticleScaleMedium);
            default: return Mathf.Clamp01(config.ambientParticleScaleLow);
        }
    }

    /// <summary>
    /// İlk açılışta seviye: ekran kartı belleği (MB) ve shader düzeyine göre. Bilinmiyorsa (0 ya da eksi) Orta.
    /// Küçük bellekli ya da eski kart Düşük, güçlü kart Yüksek.
    /// </summary>
    public static GraphicsQuality AutoPick(int graphicsMemoryMb, int shaderLevel, GameConfig config)
    {
        if (graphicsMemoryMb <= 0 || config == null) return GraphicsQuality.Medium;
        if (shaderLevel > 0 && shaderLevel < 45) return GraphicsQuality.Low;
        if (graphicsMemoryMb < config.graphicsAutoLowBelowMb) return GraphicsQuality.Low;
        if (graphicsMemoryMb >= config.graphicsAutoHighFromMb) return GraphicsQuality.High;
        return GraphicsQuality.Medium;
    }
}
