using UnityEngine;

/// <summary>
/// Bir andaki ortam havası (global ışık, renk düzeltme, vinyet, bloom çarpanı, titreme): harita havası ile tehdit havası arasında
/// karıştırılır (<see cref="Lerp"/>). Düz veri; <see cref="AtmosphereDirector"/> sahneye uygular.
/// </summary>
public struct AmbientState
{
    public Color LightColor;
    public float Intensity;
    public Color Filter;
    public float Saturation;
    public float Contrast;
    public float Vignette;
    public float Bloom;
    public float Flicker;

    /// <summary>Değişmemiş gündüz: beyaz ışık, ton yok (Düşük ayardaki görünüm).</summary>
    public static AmbientState Neutral => new AmbientState
    {
        LightColor = Color.white, Intensity = 1f, Filter = Color.white, Saturation = 0f, Contrast = 0f, Vignette = 0f, Bloom = 1f, Flicker = 0f,
    };

    /// <summary>JSON tanımından; tanım yoksa <see cref="Neutral"/>.</summary>
    public static AmbientState From(AmbientDefinition definition)
    {
        if (definition == null) return Neutral;
        return new AmbientState
        {
            LightColor = LightRules.ParseColor(definition.color, Color.white),
            Intensity = Mathf.Max(0f, definition.intensity),
            Filter = LightRules.ParseColor(definition.filter, Color.white),
            Saturation = Mathf.Clamp(definition.saturation, -100f, 100f),
            Contrast = Mathf.Clamp(definition.contrast, -100f, 100f),
            Vignette = Mathf.Clamp01(definition.vignette),
            Bloom = Mathf.Max(0f, definition.bloom),
            Flicker = Mathf.Max(0f, definition.flicker),
        };
    }

    /// <summary><paramref name="a"/>'dan <paramref name="b"/>'ye <paramref name="t"/> (0..1) kadar geçiş.</summary>
    public static AmbientState Lerp(AmbientState a, AmbientState b, float t)
    {
        t = Mathf.Clamp01(t);
        return new AmbientState
        {
            LightColor = Color.Lerp(a.LightColor, b.LightColor, t),
            Intensity = Mathf.Lerp(a.Intensity, b.Intensity, t),
            Filter = Color.Lerp(a.Filter, b.Filter, t),
            Saturation = Mathf.Lerp(a.Saturation, b.Saturation, t),
            Contrast = Mathf.Lerp(a.Contrast, b.Contrast, t),
            Vignette = Mathf.Lerp(a.Vignette, b.Vignette, t),
            Bloom = Mathf.Lerp(a.Bloom, b.Bloom, t),
            Flicker = Mathf.Lerp(a.Flicker, b.Flicker, t),
        };
    }
}
