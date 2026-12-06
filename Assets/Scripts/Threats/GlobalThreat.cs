using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

/// <summary>Global tehdidin aşamaları.</summary>
public enum ThreatPhase
{
    /// <summary>Uyarı süresi: çözüm alanları görünür, oyuncular sığınmaya çalışır.</summary>
    Warning,

    /// <summary>Etki başladı (patlama, dalga...).</summary>
    Active,

    /// <summary>Bitti; çözüm alanları kaldırıldı.</summary>
    Finished
}

/// <summary>
/// Bir global tehdit (atom bombası, tsunami...). Kelime kabul edilince uyarı süresi başlar ve çözüm alanları çıkar;
/// süre dolunca etkiler (etiketlerden) başlar; bitince kısa bir toparlanma süresi sonra alanlar kalkar.
/// Düz C# sınıfı; ekran ve girdi bağlantısı <see cref="ThreatDirector"/>'dadır.
/// </summary>
public class GlobalThreat
{
    readonly ThreatContext context;
    readonly System.Func<Vector2, bool> isBlockedPoint;
    readonly List<IThreatEffect> effects;
    float lingerLeft;
    bool effectsFinished;

    public WordEntry Word => context.Word;
    public PlayerState Writer => context.Writer;
    public SafeZoneField Zones => context.Zones;

    /// <summary>Yere düşen silahlar ("weapons" çözümü); diğer tehditlerde boştur.</summary>
    public WeaponDropField Weapons => context.Weapons;
    public ThreatPhase Phase { get; private set; }

    /// <summary>Etkilerin hepsi işini bitirdi mi? (Toparlanma süresi ayrıdır.)</summary>
    public bool EffectsFinished => effectsFinished;

    /// <summary>Botlara yol gösteren etki (labirent sürerken); yoksa null.</summary>
    public IPathHint PathHint
    {
        get
        {
            foreach (IThreatEffect effect in effects)
                if (effect is IPathHint hint && hint.IsGuiding) return hint;
            return null;
        }
    }

    /// <summary>Oyuncuyu ışınlayan bağlantı (kırmızı ışık yarışı). Etki başlamadan atanmalı.</summary>
    public Action<int, Vector2> Teleport
    {
        get => context.Teleport;
        set => context.Teleport = value;
    }

    /// <summary>Araziyi askıya alan bağlantı (kırmızı ışık yarışı). Etki başlamadan atanmalı.</summary>
    public Action<bool> SuspendTerrain
    {
        get => context.SuspendTerrain;
        set => context.SuspendTerrain = value;
    }

    /// <summary>Botlara nereye gideceğini kendisi söyleyen etki (kırmızı ışık sürerken); yoksa null.</summary>
    public IGoalHint GoalHint
    {
        get
        {
            foreach (IThreatEffect effect in effects)
                if (effect is IGoalHint hint && hint.IsGuiding) return hint;
            return null;
        }
    }

    /// <summary>Tehdidin etkileri (ekranda çizilecek olanlar için).</summary>
    public IReadOnlyList<IThreatEffect> Effects => effects;

    /// <summary>Etkinin başlamasına kalan süre (sn). Etkin ya da bittiyse 0.</summary>
    public float WarningLeft { get; private set; }

    /// <summary>Etkiler başladığı anda bir kez çağrılır (ekran parlaması için).</summary>
    public event Action Impacted;

    public GlobalThreat(WordEntry word, PlayerState writer, GameConfig config, ArenaBounds arena,
                        IPlayerLocator world, System.Random random, ICreatureSink creatures = null,
                        System.Func<Vector2, bool> isBlockedPoint = null, System.Func<string, WordEntry> findWord = null,
                        WallField walls = null, IReadOnlyList<WordEntry> cratePool = null)
    {
        this.isBlockedPoint = isBlockedPoint;
        if (word == null) throw new ArgumentNullException(nameof(word));
        if (config == null) throw new ArgumentNullException(nameof(config));
        if (arena == null) throw new ArgumentNullException(nameof(arena));
        if (world == null) throw new ArgumentNullException(nameof(world));
        if (random == null) throw new ArgumentNullException(nameof(random));

        var zones = new SafeZoneField();
        context = new ThreatContext(word, writer, config, arena, world, random, zones, creatures, findWord)
        {
            Walls = walls,
            IsBlockedPoint = isBlockedPoint,
            WeaponPool = cratePool,
        };
        effects = TagRegistry.CreateThreatEffects(word);

        PlaceZones();
        PlaceWeapons();
        PlaceCrates(cratePool);

        // Uyarı süresi yalnızca ani felaketlerde (patlama, dalga) ve yere silah düşen tehditte (silahı kapma süresi) gerekir;
        // diğer yaratıklar hemen görünür.
        bool needsWarning = effects.Exists(e => e.NeedsWarning) || ThreatSpec.HasWeaponDrops(word);
        WarningLeft = needsWarning ? ThreatSpec.GetWarningSeconds(word, config) : 0f;
        Phase = ThreatPhase.Warning;
        if (WarningLeft <= 0f) Activate();
    }

    void PlaceZones()
    {
        GameConfig config = context.Config;
        int alive = context.World.Players.Count(p => p.IsAlive);

        if (ThreatSpec.ZonesComeWithEffect(Word)) return; // Çıkış kapıları labirentle birlikte çıkar
        int count = ThreatSpec.GetZoneCount(Word, alive, config);
        if (count == 0) return;

        int capacity = ThreatSpec.GetZoneCapacity(Word, alive, config);
        List<Vector2> positions = ZonePlacement.Pick(context.Arena, count, config.safeZoneEdgeMargin, config.safeZoneSeparation, context.Random, isBlockedPoint);

        foreach (Vector2 position in positions)
            context.Zones.Add(new SafeZone(Word.counter.type, position, config.safeZoneRadius, capacity, float.MaxValue));
    }

    /// <summary>
    /// "weapons" çözümü: hayattaki oyuncuların bir kısmı kadar silah haritaya dağılır (herkese yetmez).
    /// Silahın kelimesi counter'daki "weapon" kimliğinden bulunur; bulunamazsa silah düşmez.
    /// </summary>
    void PlaceWeapons()
    {
        if (!ThreatSpec.HasWeaponDrops(Word) || context.FindWord == null) return;

        WordEntry weapon = context.FindWord(Word.counter.weapon);
        if (weapon == null) return;

        GameConfig config = context.Config;
        int alive = context.World.Players.Count(p => p.IsAlive);
        int count = ThreatSpec.GetWeaponDropCount(Word, alive, config);
        List<Vector2> positions = ZonePlacement.Pick(context.Arena, count, config.safeZoneEdgeMargin, config.weaponDropSeparation, context.Random, isBlockedPoint);

        foreach (Vector2 position in positions)
            context.Weapons.Add(new WeaponDrop(weapon, position, config.weaponDropPickupRadius));
    }

    /// <summary>
    /// "counter.crates": sığınağı olmayan tehditte haritaya paraşütle silah kutuları iner (oyuncuların üçte biri kadar).
    /// İçlerindeki silah <paramref name="pool"/>'dan seçilir; havuz yoksa kutu inmez. Bkz. <see cref="WeaponCrateRules"/>.
    /// </summary>
    void PlaceCrates(IReadOnlyList<WordEntry> pool)
    {
        if (!ThreatSpec.HasCrates(Word)) return;

        int alive = context.World.Players.Count(p => p.IsAlive);
        WeaponCrateRules.Place(context.Weapons, pool, this, alive, context.Arena, context.Config, context.Random, isBlockedPoint);
    }

    /// <summary>Zamanı ilerletir: korunanları günceller, yerdeki silahları dağıtır, uyarıyı sayar, etkileri çalıştırır.</summary>
    public void Tick(float deltaSeconds)
    {
        if (Phase == ThreatPhase.Finished) return;

        float dt = Mathf.Max(0f, deltaSeconds);
        context.Zones.Update(context.World, dt);
        context.Weapons.Update(context.World, context.Config, dt); // Kutular iner, üstüne basan kapar
        ExtinguishSheltered();

        if (Phase == ThreatPhase.Warning)
        {
            WarningLeft -= dt;
            if (WarningLeft <= 0f)
            {
                WarningLeft = 0f;
                Activate();
            }
            return;
        }

        // Etkin: etkiler çalışır; hepsi bitince toparlanma süresi, sonra son.
        if (!effectsFinished)
        {
            bool allDone = true;
            foreach (IThreatEffect effect in effects)
            {
                if (effect.IsFinished) continue;
                effect.Tick(dt);
                if (!effect.IsFinished) allDone = false;
            }

            if (allDone)
            {
                effectsFinished = true;
                lingerLeft = context.Config.safeZoneLingerSeconds;
            }
            return;
        }

        lingerLeft -= dt;
        if (lingerLeft <= 0f)
        {
            Phase = ThreatPhase.Finished;
            context.Zones.Clear();
            context.Weapons.Clear(); // Kapılmayan silahlar ve kutular kaybolur
            WeaponCrateRules.DisarmAll(context.World, this); // Kutu silahı tehditle biter
        }
    }

    /// <summary>
    /// Çözüm alanı tehdidin bütün hasar türlerinden korur: içeride korunan oyuncunun üstündeki alev söner
    /// (ateş alanında tutuşup mağaraya kaçan yanmaya devam etmesin). Yerdeki ateşi <see cref="TerrainHazards.IsSheltered"/> keser.
    /// </summary>
    void ExtinguishSheltered()
    {
        foreach (PlayerState player in context.World.Players)
            if (player.IsAlive && player.Status.IsBurning && context.Zones.IsProtected(player.Id)) player.Status.Extinguish();
    }

    void Activate()
    {
        // Korunanlar en güncel hâlinde olsun diye etkiden hemen önce bir kez daha güncelle.
        context.Zones.Update(context.World, 0f);

        Phase = ThreatPhase.Active;
        foreach (IThreatEffect effect in effects)
            effect.Begin(context);

        effectsFinished = effects.TrueForAll(e => e.IsFinished);
        if (effectsFinished) lingerLeft = context.Config.safeZoneLingerSeconds;

        Impacted?.Invoke();
    }
}
