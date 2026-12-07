/// <summary>
/// Maçtaki bir oyuncunun durumu (insan ya da bot). Unity'den bağımsız düz C# sınıfı.
/// Can <see cref="Health"/> içindedir; can 0 olunca oyuncu elenmiş sayılır.
/// </summary>
public class PlayerState
{
    public int Id { get; }
    public string Name { get; }
    /// <summary>Bot mu? İnsan oyuncu maç sırasında koparsa bota dönüşür (<see cref="BecomeBot"/>).</summary>
    public bool IsBot { get; private set; }
    public Health Health { get; }

    /// <summary>Üzerindeki süreli etkiler (yavaşlama...). Süreyi karakterin kendisi ilerletir.</summary>
    public StatusEffects Status { get; } = new StatusEffects();

    /// <summary>O anki emote'u (dans, el salla...). Kuralları <see cref="EmoteRules"/>; görüntüsü <see cref="EmotePlayer"/>.</summary>
    public EmoteState Emote { get; } = new EmoteState();

    /// <summary>Zar için: üst üste kaç tur seçilmedi. Ne kadar büyükse seçilme şansı o kadar artar.</summary>
    public int MissedTurns { get; set; }

    /// <summary>
    /// Hasar alır. Kalkan varsa hasarı engeller (hakkı bir azalır, can düşmez). Gerçekten düşen canı döndürür.
    /// Oyundaki bütün hasar bu yoldan geçer ki kalkan her yerde işlesin.
    /// </summary>
    /// <summary>
    /// Dokunulmaz: hiçbir hasar, düşme ya da eleme işlemez. Maç bitince kazanana verilir (maç bittikten sonra hâlâ dolaşan
    /// yaratıklar, ateş ya da lav kazananı öldürüp "Kazanan: Sen" yazarken "Elendin" gösterilmesin).
    /// </summary>
    public bool IsInvulnerable { get; private set; }

    /// <summary>Oyuncuyu dokunulmaz yapar (bkz. <see cref="IsInvulnerable"/>).</summary>
    public void MakeInvulnerable()
    {
        IsInvulnerable = true;
        Falling = FallKind.None;
    }

    public int TakeDamage(int amount)
    {
        if (amount <= 0 || !IsAlive || IsInvulnerable) return 0;
        if (Status.IsSanctuaried) return 0; // Sığınak yaratığının (kapibara) yanında hasar işlemez; kalkan da harcanmaz
        if (Status.TryAbsorbHit()) return 0;
        return Health.TakeDamage(amount);
    }

    /// <summary>Lava ya da uçuruma düşüyor mu? Düşerken hareket edemez; animasyon bitince <see cref="Eliminate"/> çağrılır.</summary>
    public FallKind Falling { get; set; }

    /// <summary>Bütün canı anında alır (lava/uçuruma düşme). Kalkan da engelleyemez.</summary>
    /// <summary>Ateşten hasar: can gider (kalkan korur) ve hasar işlediyse karakter tutuşur, biraz kömürleşir.</summary>
    public void TakeFireDamage(int amount, GameConfig config)
    {
        int before = Health.Current;
        TakeDamage(amount);
        if (Health.Current < before && config != null) Status.Ignite(config.burnSeconds, config.charPerFireHit);
    }

    public void Eliminate()
    {
        Falling = FallKind.None;
        if (IsInvulnerable) return;
        if (IsAlive) Health.TakeDamage(Health.Current);
    }

    /// <summary>Elendi mi? Elenenler hayalet olur: izlemeye devam eder, hiçbir şeyi etkilemez, hiçbir şey ona işlemez.</summary>
    public bool IsGhost => Health.IsDead;

    /// <summary>Hayatta mı? (Elenenler hayalet olur, zarda seçilmez.)</summary>
    public bool IsAlive => !Health.IsDead;

    /// <summary>Oyuncuyu bota çevirir (bağlantısı koptu): bundan sonra tur sırası gelince kelimeyi bot yazar, hedefi bot seçer.</summary>
    public void BecomeBot()
    {
        IsBot = true;
    }

    public PlayerState(int id, string name, int startingHealth, bool isBot = false)
    {
        Id = id;
        Name = name;
        IsBot = isBot;
        Health = new Health(startingHealth);
    }
}
