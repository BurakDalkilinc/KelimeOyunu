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
