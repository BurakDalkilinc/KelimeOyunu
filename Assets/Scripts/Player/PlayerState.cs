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
    /// yaratıklar, ateş ya da lav kazananı öldürüp "Kazanan: Sen" yazarken "Elendin" gösterilmesin). Yazma sırası
    /// kendisindeyken de (<see cref="IsWriting"/>) dokunulmazdır.
    /// </summary>
    public bool IsInvulnerable => wonMatch || IsWriting;

    bool wonMatch;

    /// <summary>
    /// Şu an kelime yazıyor mu? Yazan oyuncu hasar almaz, düşmez, elenmez (yazarken kaçamaz). Tur yöneticisi
    /// (<see cref="TurnManager"/>, host'ta) yazma aşaması başlayınca açar, bitince kapatır.
    /// </summary>
    public bool IsWriting { get; set; }

    /// <summary>Oyuncuyu kalıcı olarak dokunulmaz yapar (maçı kazanan; bkz. <see cref="IsInvulnerable"/>).</summary>
    public void MakeInvulnerable()
    {
        wonMatch = true;
        Falling = FallKind.None;
    }

    /// <summary>Nedeni bilinmeyen hasar (eski yol; yenileri <see cref="TakeDamage(int, DamageCause)"/> kullanır).</summary>
    public int TakeDamage(int amount) => TakeDamage(amount, DamageCause.Unknown);

    /// <summary>
    /// Hasar alır; bu hasar öldürürse nedeni <see cref="LastDeathCause"/>'a yazılır (itilerek ölüm iten oyuncuya, bkz.
    /// <see cref="DeathCauseRules.Resolve"/>). Kalkan, sığınak ve dokunulmazlık burada işler. Gerçekten düşen canı döndürür.
    /// </summary>
    public int TakeDamage(int amount, DamageCause cause)
    {
        if (amount <= 0 || !IsAlive || IsInvulnerable) return 0;
        if (Status.IsSanctuaried) return 0; // Sığınak yaratığının (kapibara) yanında hasar işlemez; kalkan da harcanmaz
        if (Status.TryAbsorbHit()) return 0;
        if (amount >= Health.Current) RecordDeath(cause); // Ölüm olayı (Health.Died) tetiklenmeden önce yazılsın
        return Health.TakeDamage(amount);
    }

    /// <summary>
    /// Son ölümün nedeni (kim, ne ile). Elenmediyse <see cref="DamageCause.Unknown"/>. Ağda istemci host'un bildirdiğini
    /// <see cref="SetDeathCause"/> ile yazar. Maç sonu özeti ve başarımlar da okuyabilir.
    /// </summary>
    public DamageCause LastDeathCause { get; private set; } = DamageCause.Unknown;

    /// <summary>Ölüm nedenini doğrudan yazar (istemci, host'tan gelen bilgiyle). Oyun mantığını değiştirmez.</summary>
    public void SetDeathCause(DamageCause cause) => LastDeathCause = cause;

    void RecordDeath(DamageCause cause)
    {
        LastDeathCause = DeathCauseRules.Resolve(cause, Status.PushCredit.Current, Id);
    }

    /// <summary>Lava ya da uçuruma düşüyor mu? Düşerken hareket edemez; animasyon bitince <see cref="Eliminate"/> çağrılır.</summary>
    public FallKind Falling { get; set; }

    /// <summary>Bütün canı anında alır (lava/uçuruma düşme). Kalkan da engelleyemez.</summary>
    /// <summary>Ateşten hasar: can gider (kalkan korur) ve hasar işlediyse karakter tutuşur, biraz kömürleşir.</summary>
    public void TakeFireDamage(int amount, GameConfig config) => TakeFireDamage(amount, config, new DamageCause(DamageKind.Fire));

    /// <summary>Ateşten hasar, nedeniyle (yanan zemin, araç patlaması, yer lav tehdidi...).</summary>
    public void TakeFireDamage(int amount, GameConfig config, DamageCause cause)
    {
        int before = Health.Current;
        TakeDamage(amount, cause);
        if (Health.Current < before && config != null) Status.Ignite(config.burnSeconds, config.charPerFireHit);
    }

    /// <summary>
    /// Kan kaybı (<see cref="BleedOut"/>): kalkan durduramaz (iç kanama), sığınak yaratığının yanında ve dokunulmazken işlemez.
    /// Gerçekten düşen canı döndürür.
    /// </summary>
    public int Bleed(int amount)
    {
        if (amount <= 0 || !IsAlive || IsInvulnerable || Status.IsSanctuaried) return 0;
        var cause = new DamageCause(DamageKind.Bleed);
        if (amount >= Health.Current) RecordDeath(cause);
        return Health.TakeDamage(amount);
    }

    public void Eliminate() => Eliminate(DamageCause.Unknown);

    /// <summary>Bütün canı anında alır, nedeniyle (lava/uçuruma düşme, kırmızı ışık sonuncusu, araç patlaması). Kalkan engelleyemez.</summary>
    public void Eliminate(DamageCause cause)
    {
        Falling = FallKind.None;
        if (IsInvulnerable) return;
        if (!IsAlive) return;
        RecordDeath(cause);
        Health.TakeDamage(Health.Current);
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
