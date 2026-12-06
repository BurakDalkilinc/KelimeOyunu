using UnityEngine;

/// <summary>Kırmızı ışık oyununda lambanın durumu.</summary>
public enum LightPhase
{
    /// <summary>Oyun yok (ya da bitti).</summary>
    None = 0,

    /// <summary>Yeşil: koşabilirsin, robot arkasını dönmüş.</summary>
    Green = 1,

    /// <summary>Sarı: robot dönüyor, birazdan kırmızı (refleks payı).</summary>
    Yellow = 2,

    /// <summary>Kırmızı: robot bakıyor, kımıldayan yakalanır.</summary>
    Red = 3
}

/// <summary>
/// Kırmızı ışık lambasının zamanlaması: yeşil (rastgele uzunlukta) → sarı (kısa uyarı) → kırmızı (rastgele uzunlukta) → yeşil...
/// Yeşilden başlar. Süreler <see cref="GameConfig"/>'ten gelir, rastgelelik sunucudadır. Düz C# sınıfı, test edilebilir.
/// </summary>
public class RedLightCycle
{
    readonly System.Random random;
    readonly float greenMin, greenMax, yellowSeconds, redMin, redMax;
    float phaseLength;

    public LightPhase Phase { get; private set; }

    /// <summary>Şu anki ışığın bitmesine kalan süre (sn).</summary>
    public float TimeLeft { get; private set; }

    /// <summary>Şu anki ışık ne zamandır yanıyor (sn).</summary>
    public float Elapsed => Mathf.Max(0f, phaseLength - TimeLeft);

    /// <summary>Şimdiye kadar kaç kez kırmızı yandı (her kırmızı ayrı bir "tur").</summary>
    public int RedCount { get; private set; }

    public RedLightCycle(GameConfig config, System.Random random)
    {
        if (config == null) throw new System.ArgumentNullException(nameof(config));
        this.random = random ?? throw new System.ArgumentNullException(nameof(random));

        greenMin = Mathf.Max(0.05f, Mathf.Min(config.redLightGreenMin, config.redLightGreenMax));
        greenMax = Mathf.Max(greenMin, config.redLightGreenMax);
        yellowSeconds = Mathf.Max(0f, config.redLightYellowSeconds);
        redMin = Mathf.Max(0.05f, Mathf.Min(config.redLightRedMin, config.redLightRedMax));
        redMax = Mathf.Max(redMin, config.redLightRedMax);

        Enter(LightPhase.Green);
    }

    /// <summary>Zamanı ilerletir. Bu karede ışık değiştiyse true (büyük adımda birden çok kez değişebilir).</summary>
    public bool Tick(float deltaSeconds)
    {
        float dt = Mathf.Max(0f, deltaSeconds);
        bool changed = false;
        while (dt > 0f)
        {
            if (dt < TimeLeft)
            {
                TimeLeft -= dt;
                break;
            }

            dt -= TimeLeft;
            Enter(Next(Phase));
            changed = true;
        }
        return changed;
    }

    LightPhase Next(LightPhase phase)
    {
        switch (phase)
        {
            case LightPhase.Green: return yellowSeconds > 0f ? LightPhase.Yellow : LightPhase.Red;
            case LightPhase.Yellow: return LightPhase.Red;
            default: return LightPhase.Green;
        }
    }

    void Enter(LightPhase phase)
    {
        Phase = phase;
        switch (phase)
        {
            case LightPhase.Green: phaseLength = Range(greenMin, greenMax); break;
            case LightPhase.Yellow: phaseLength = yellowSeconds; break;
            default:
                phaseLength = Range(redMin, redMax);
                RedCount++;
                break;
        }
        TimeLeft = phaseLength;
    }

    float Range(float min, float max) => min + (float)random.NextDouble() * (max - min);
}
