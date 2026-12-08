using UnityEngine;

/// <summary>
/// Bir global tehdidin etkilerine verilen bilgi: ayarlar, arena, oyuncular, çözüm alanları ve rastgelelik.
/// Her tehdit kendi bağlamını ve kendi çözüm alanlarını taşır.
/// </summary>
public class ThreatContext
{
    public WordEntry Word { get; }
    public PlayerState Writer { get; }
    public GameConfig Config { get; }
    public ArenaBounds Arena { get; }
    public IPlayerLocator World { get; }
    public System.Random Random { get; }

    /// <summary>Bu tehdidin çözüm alanları ve kimin korunduğu.</summary>
    public SafeZoneField Zones { get; }

    /// <summary>Etkilerin sahneye yaratık koyduğu yer (meteor gibi). Yoksa null; yaratık koyan etkiler bir şey yapmaz.</summary>
    public ICreatureSink Creatures { get; }

    /// <summary>Bu tehdidin yere düşürdüğü silahlar ("weapons" çözümü).</summary>
    public WeaponDropField Weapons { get; } = new WeaponDropField();

    /// <summary>Kelime kimliğinden kelimeyi bulur (yere düşecek silahın kelimesi için). Yoksa null; silah düşmez.</summary>
    public System.Func<string, WordEntry> FindWord { get; }

    /// <summary>Haritanın duvarları (labirent buraya duvar koyar). Yoksa null; duvarlar yalnızca etkide kalır.</summary>
    public WallField Walls { get; set; }

    /// <summary>Nokta engelli mi (ev, lav, uçurum)? Yoksa null.</summary>
    public System.Func<Vector2, bool> IsBlockedPoint { get; set; }

    /// <summary>Oyuncuyu bir noktaya ışınlar (kırmızı ışık yarışı: herkes pistin başına). Yoksa null; ışınlama olmaz.</summary>
    public System.Action<int, Vector2> Teleport { get; set; }

    /// <summary>Araziyi askıya alır/geri açar (yarış sürerken evler, lav, uçurum işlemez). Yoksa null.</summary>
    public System.Action<bool> SuspendTerrain { get; set; }

    /// <summary>Ödül olarak verilebilecek menzilli silahlar (silah kutusu havuzu). Yoksa null.</summary>
    public System.Collections.Generic.IReadOnlyList<WordEntry> WeaponPool { get; set; }

    /// <summary>Bu tehdidin verdiği hasarın nedeni (kelime ve yazan). Tür verilmezse <see cref="DamageKind.Threat"/>.</summary>
    public DamageCause Cause(DamageKind kind = DamageKind.Threat) =>
        new DamageCause(kind, Word?.id, Writer != null ? Writer.Id : DamageCause.NoSource);

    public ThreatContext(WordEntry word, PlayerState writer, GameConfig config, ArenaBounds arena,
                         IPlayerLocator world, System.Random random, SafeZoneField zones, ICreatureSink creatures = null,
                         System.Func<string, WordEntry> findWord = null)
    {
        Word = word;
        Writer = writer;
        Config = config;
        Arena = arena;
        World = world;
        Random = random;
        Zones = zones;
        Creatures = creatures;
        FindWord = findWord;
    }
}
