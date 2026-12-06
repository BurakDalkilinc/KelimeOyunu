using UnityEngine;

/// <summary>
/// Botun kusurlu nişanı: hedefi ilk gördüğünde hemen ateş etmez, tepki süresi kadar bekler (<see cref="GameConfig.botReactionMinSeconds"/>-
/// <see cref="GameConfig.botReactionMaxSeconds"/>, zorluğa göre çarpılır); ateş edince silahın sapmasına ve bloom'a ek olarak zorluğa göre
/// nişan hatası eklenir. Hareketli hedefin önüne nişan almaz (hedefin şu anki yerine atar). Düz C# sınıfı, test edilebilir.
/// </summary>
public class BotAim
{
    readonly System.Random random;
    object target;
    float waited;
    float reaction;

    public BotAim(System.Random random)
    {
        this.random = random ?? new System.Random(0);
    }

    /// <summary>Şu anki hedefe ateş etmeden önce beklenecek süre (sn).</summary>
    public float ReactionSeconds => reaction;

    /// <summary>Zaman ilerler (hedef seçiliyken bekleme dolar).</summary>
    public void Tick(float dt)
    {
        if (target != null) waited += Mathf.Max(0f, dt);
    }

    /// <summary>
    /// Bot <paramref name="newTarget"/>'a nişan alıyor (oyuncu ya da yaratık; null = kimse yok). Hedef değiştiyse tepki süresi yeniden
    /// başlar. Tepki süresi dolduysa true: ateş edebilir.
    /// </summary>
    public bool Ready(object newTarget, GameConfig config)
    {
        if (newTarget == null) { target = null; waited = 0f; return false; }
        if (!ReferenceEquals(newTarget, target))
        {
            target = newTarget;
            waited = 0f;
            float min = Mathf.Min(config.botReactionMinSeconds, config.botReactionMaxSeconds);
            float max = Mathf.Max(config.botReactionMinSeconds, config.botReactionMaxSeconds);
            reaction = Mathf.Lerp(min, max, (float)random.NextDouble()) * ReactionScale(config);
        }
        return waited >= reaction;
    }

    /// <summary>Botun nişan hatası (derece, ±): silahın sapmasına eklenir.</summary>
    public static float ErrorDegrees(GameConfig config)
    {
        switch (config.botAimDifficulty)
        {
            case BotAimDifficulty.Easy: return config.botAimErrorEasy;
            case BotAimDifficulty.Hard: return config.botAimErrorHard;
            default: return config.botAimErrorNormal;
        }
    }

    /// <summary>Tepki süresinin zorluğa göre katı.</summary>
    public static float ReactionScale(GameConfig config)
    {
        switch (config.botAimDifficulty)
        {
            case BotAimDifficulty.Easy: return config.botReactionScaleEasy;
            case BotAimDifficulty.Hard: return config.botReactionScaleHard;
            default: return config.botReactionScaleNormal;
        }
    }
}
