using UnityEngine;

/// <summary>Yumruk animasyonunun evresi.</summary>
public enum PunchPhase
{
    Idle,
    Windup,
    Strike,
    Return,
}

/// <summary>
/// Yumruğun zamanlaması (yalnızca görüntü, kural değil): kurma (kol geri çekilir) → vuruş (hızla ileri uzanır) → geri dönüş.
/// <see cref="Extension"/> yumruğun konumunu verir: 0 duruş yeri, -1 en geride (kurma), 1 en ileride (vuruş). Arka arkaya
/// yumruklarda sağ ve sol el sırayla atılır. Düz C# sınıfı, test edilebilir; çizim <see cref="CharacterArmsVisual"/>'dadır.
/// </summary>
public class PunchAnimation
{
    public const int LeftHand = 0;
    public const int RightHand = 1;

    float duration;
    float windup;
    float strike;
    float time = -1f;
    bool struck;
    int nextHand = RightHand;

    public PunchAnimation(float seconds, float windupFraction, float strikeFraction)
    {
        Configure(seconds, windupFraction, strikeFraction);
    }

    /// <summary>Süreleri değiştirir (ayarlar oyun açıkken değişebilir). Oranların toplamı 1'i geçmez.</summary>
    public void Configure(float seconds, float windupFraction, float strikeFraction)
    {
        duration = Mathf.Max(0.01f, seconds);
        windup = Mathf.Clamp01(windupFraction);
        strike = Mathf.Clamp(strikeFraction, 0.01f, 1f - windup);
    }

    /// <summary>Şu an yumruk atan el (<see cref="LeftHand"/> / <see cref="RightHand"/>).</summary>
    public int Hand { get; private set; } = RightHand;

    public bool IsPlaying => time >= 0f;

    public PunchPhase Phase => IsPlaying ? PhaseAt(time / duration, windup, strike) : PunchPhase.Idle;

    /// <summary>Yumruğun konumu: 0 duruş, -1 en geride, 1 en ileride. Oynamıyorsa 0.</summary>
    public float Extension => IsPlaying ? ExtensionAt(time / duration, windup, strike) : 0f;

    /// <summary>
    /// Yeni yumruk başlatır; el bir öncekinin tersidir. <paramref name="onlyHand"/> verilirse (öbür el silah tutuyor) hep o el atar.
    /// </summary>
    public void Start(int? onlyHand = null)
    {
        Hand = onlyHand ?? nextHand;
        nextHand = Hand == RightHand ? LeftHand : RightHand;
        time = 0f;
        struck = false;
    }

    /// <summary>Zamanı ilerletir. Yumruk bu adımda en ileriye ulaştıysa (vuruş anı) true; her yumrukta bir kez.</summary>
    public bool Tick(float dt)
    {
        if (!IsPlaying) return false;
        time += Mathf.Max(0f, dt);

        bool hitNow = !struck && time >= duration * (windup + strike);
        if (hitNow) struck = true;
        if (time >= duration) time = -1f;
        return hitNow;
    }

    /// <summary>Animasyonun <paramref name="t"/> (0-1) anındaki evresi.</summary>
    public static PunchPhase PhaseAt(float t, float windupFraction, float strikeFraction)
    {
        if (t < 0f || t >= 1f) return PunchPhase.Idle;
        if (t < windupFraction) return PunchPhase.Windup;
        if (t < windupFraction + strikeFraction) return PunchPhase.Strike;
        return PunchPhase.Return;
    }

    /// <summary>
    /// Animasyonun <paramref name="t"/> (0-1) anındaki yumruk konumu (-1..1). Kurma yumuşak geri çekilir, vuruş hızla (sona doğru
    /// yavaşlayarak) ileri atılır, dönüş yumuşakça duruş yerine iner.
    /// </summary>
    public static float ExtensionAt(float t, float windupFraction, float strikeFraction)
    {
        if (t <= 0f || t >= 1f) return 0f;

        if (t < windupFraction)
        {
            float k = t / Mathf.Max(0.0001f, windupFraction);
            return -Mathf.SmoothStep(0f, 1f, k);
        }

        float strikeEnd = windupFraction + strikeFraction;
        if (t < strikeEnd)
        {
            float k = (t - windupFraction) / Mathf.Max(0.0001f, strikeFraction);
            float eased = 1f - (1f - k) * (1f - k); // Hızlı çıkış, sonda yavaşlar
            return Mathf.Lerp(windupFraction > 0f ? -1f : 0f, 1f, eased);
        }

        float back = (t - strikeEnd) / Mathf.Max(0.0001f, 1f - strikeEnd);
        return 1f - Mathf.SmoothStep(0f, 1f, back);
    }
}
