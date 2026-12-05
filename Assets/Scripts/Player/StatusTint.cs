using UnityEngine;

/// <summary>
/// Oyuncunun üzerindeki etkilere göre karakterin rengini hesaplar: yavaşlayan mavimsi, kalkanlı açık camgöbeği,
/// uçan açık, görünmez soluk (yarı saydam). Düz hesap; renk atamasını karakterler yapar.
/// </summary>
public static class StatusTint
{
    static readonly Color SlowTint = new Color(0.45f, 0.65f, 1f);
    static readonly Color ShieldTint = new Color(0.55f, 0.95f, 1f);
    static readonly Color FlightTint = new Color(1f, 1f, 0.8f);

    /// <summary>Sığınak yaratığının (kapibara) yanında korunan karakterin hafif yeşil tonu.</summary>
    public static readonly Color SanctuaryTint = new Color(0.55f, 1f, 0.6f);

    /// <summary>Görünmez karakterin saydamlığı (0 = tamamen görünmez).</summary>
    public const float StealthAlpha = 0.3f;

    /// <summary>Hayaletin (elenmiş oyuncunun) saydamlığı.</summary>
    public const float GhostAlpha = 0.35f;

    /// <summary>Hayalet görünümü: taban renk beyaza doğru solar ve yarı saydam olur.</summary>
    public static Color Ghost(Color baseColor)
    {
        Color color = Color.Lerp(baseColor, Color.white, 0.5f);
        color.a = GhostAlpha;
        return color;
    }

    /// <summary>Taban rengi etkilere göre değiştirir. Etki yoksa taban renk aynen döner.</summary>
    public static Color Apply(Color baseColor, StatusEffects status)
    {
        if (status == null) return baseColor;

        Color color = baseColor;
        if (status.IsSlowed) color = Color.Lerp(color, SlowTint, 0.6f);
        if (status.HasShield) color = Color.Lerp(color, ShieldTint, 0.5f);
        if (status.IsFlying) color = Color.Lerp(color, FlightTint, 0.5f);
        if (status.IsSanctuaried) color = Color.Lerp(color, SanctuaryTint, 0.35f);
        if (status.IsStealthed) color.a = Mathf.Min(color.a, StealthAlpha);
        return Burnt(color, status.CharLevel, status.IsBurning);
    }

    static readonly Color CharColor = new Color(0.09f, 0.07f, 0.06f);
    static readonly Color BurnGlow = new Color(1f, 0.45f, 0.1f);

    /// <summary>Kömürleşme rengi koyulaştırır; yanarken turuncu titrer. Saydamlık korunur.</summary>
    public static Color Burnt(Color color, float charLevel, bool burning)
    {
        float alpha = color.a;
        if (charLevel > 0f) color = Color.Lerp(color, CharColor, Mathf.Clamp01(charLevel) * 0.85f);
        if (burning) color = Color.Lerp(color, BurnGlow, 0.25f + 0.2f * Mathf.Sin(Time.time * 25f));
        color.a = alpha;
        return color;
    }
}
