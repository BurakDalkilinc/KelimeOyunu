using UnityEngine;

/// <summary>
/// Yer lav ("fire" + "map_wide"): uyarı bitince bütün zemin lav olur. Etki süresince ("stats.duration", yazmıyorsa
/// <see cref="GameConfig.lavaFloorDefaultSeconds"/>) her <see cref="GameConfig.lavaFloorDamageIntervalSeconds"/> saniyede bir,
/// eşyanın (çözüm alanı: masa, kanepe, sandalye) üstünde olmayan, uçmayan her hayattaki oyuncu kelimenin "stats.damage"
/// kadar ateş hasarı alır (tutuşur, kömürleşir). Kalkan ve kapibara (sığınak yaratığı) hasarı her zamanki gibi engeller.
/// Düz C# sınıfı, test edilebilir.
/// </summary>
public class LavaFloorEffect : IThreatEffect
{
    ThreatContext context;
    float timeLeft;
    float damageClock;
    float interval;
    int damage;

    public bool IsFinished { get; private set; }

    /// <summary>Oyunculara eşyaya çıkacak süre verilir.</summary>
    public bool NeedsWarning => true;

    /// <summary>Lav etkin mi (zemin şu an yakıyor mu)?</summary>
    public bool IsActive => context != null && !IsFinished;

    /// <summary>Lavın şimdiye kadar verdiği toplam hasar sayısı (her oyuncunun her yanışı bir).</summary>
    public int Burns { get; private set; }

    public void Begin(ThreatContext context)
    {
        this.context = context;
        GameConfig config = context.Config;
        WordStats stats = context.Word?.stats;

        timeLeft = stats != null && stats.duration > 0f ? stats.duration : config.lavaFloorDefaultSeconds;
        damage = stats != null ? Mathf.Max(1, Mathf.RoundToInt(stats.damage)) : 1;
        interval = Mathf.Max(0.1f, config.lavaFloorDamageIntervalSeconds);
        damageClock = 0f;
    }

    public void Tick(float deltaSeconds)
    {
        if (IsFinished || context == null) return;

        float dt = Mathf.Max(0f, deltaSeconds);
        float burnTime = Mathf.Min(dt, timeLeft); // Süre bittikten sonraki kısım yakmaz
        timeLeft -= dt;

        damageClock += burnTime;
        while (damageClock >= interval - 0.0001f) // Küçük pay: kare sürelerinin toplamındaki yuvarlama son yanışı yutmasın
        {
            damageClock -= interval;
            BurnFloor();
        }

        if (timeLeft <= 0f) IsFinished = true;
    }

    /// <summary>Eşyanın üstünde olmayan, uçmayan herkese bir lav hasarı.</summary>
    void BurnFloor()
    {
        foreach (PlayerState player in context.World.Players)
        {
            if (!player.IsAlive || player.Status.IsFlying) continue;     // Uçan lavın üstünden geçer
            if (context.Zones.IsProtected(player.Id)) continue;          // Eşyanın üstünde

            player.TakeFireDamage(damage, context.Config, context.Cause());
            Burns++;
        }
    }
}
