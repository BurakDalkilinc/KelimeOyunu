using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;
using Random = System.Random;

/// <summary>
/// Anahtar istilası testleri: "weapons" çözümü (yere düşen silahlar, kapma), "killable" yaratık (mermi ve itişle ölüm),
/// bot nişanı ve sığınak yerine silaha koşma, GlobalThreat akışı.
/// </summary>
public class KeyInvasionTests
{
    class FakeWorld : IPlayerLocator
    {
        readonly List<PlayerState> players = new List<PlayerState>();
        readonly Dictionary<int, Vector2> positions = new Dictionary<int, Vector2>();

        public IReadOnlyList<PlayerState> Players => players;

        public PlayerState Add(int id, Vector2 position, int health = 3)
        {
            var player = new PlayerState(id, "P" + id, health);
            players.Add(player);
            positions[id] = position;
            return player;
        }

        public void Move(int id, Vector2 position) => positions[id] = position;

        public bool TryGetPosition(int playerId, out Vector2 position) => positions.TryGetValue(playerId, out position);
    }

    class CollectingSink : ICreatureSink
    {
        public readonly List<CreatureModel> Models = new List<CreatureModel>();
        public void Spawn(CreatureModel model, string label) => Models.Add(model);
    }

    static WordDatabase words;
    ArenaBounds arena;
    GameConfig config;

    [OneTimeSetUp]
    public void LoadWords() => words = WordDatabase.LoadFromResources(50);

    [SetUp]
    public void SetUp()
    {
        arena = new ArenaBounds(new Vector2(30f, 20f));
        config = ScriptableObject.CreateInstance<GameConfig>();
    }

    [TearDown]
    public void TearDown()
    {
        if (config != null) Object.DestroyImmediate(config);
    }

    WordEntry Invasion() => words.FindById("anahtar_istilasi");

    FakeWorld Players(int count)
    {
        var world = new FakeWorld();
        for (int i = 1; i <= count; i++) world.Add(i, new Vector2(-12f + i * 1.2f, 0f));
        return world;
    }

    GlobalThreat Start(FakeWorld world, CollectingSink sink, int seed = 1)
        => new GlobalThreat(Invasion(), null, config, arena, world, new Random(seed), sink, null, words.FindById);

    // ---- Kelime verisi ----

    [Test]
    public void Word_IsGlobalThreat_WithWeaponsCounter_AndKillableSwarm()
    {
        WordEntry word = Invasion();
        Assert.IsNotNull(word);
        Assert.AreEqual(WordEntry.ScopeGlobal, word.scope);
        Assert.IsTrue(word.HasTag("killable"));
        Assert.IsTrue(word.HasTag("swarm"));
        Assert.IsTrue(ThreatSpec.HasWeaponDrops(word));
        Assert.IsFalse(ThreatSpec.HasZones(word), "Silah bir sığınak değil, kimseyi korumaz");
        Assert.IsTrue(words.FindById(word.counter.weapon).HasTag("weapon"), "Düşen silah gerçek bir silah kelimesi");
        Assert.IsTrue(TagRegistry.IsKnown("killable"));
    }

    [Test]
    public void Word_SingleKey_DoesNotStartTheInvasion()
    {
        WordLookupResult result = words.Lookup("anahtar");
        Assert.IsFalse(result.Entry != null && result.Entry.id == "anahtar_istilasi");
        Assert.AreEqual("anahtar_istilasi", words.Lookup("anahtar istilası").Entry.id);
        Assert.AreEqual("anahtar_istilasi", words.Lookup("key invasion").Entry.id);
    }

    // ---- Sayılar ----

    [Test]
    public void DropCount_IsHalfOfAlivePlayers_RoundedDown_AtLeastOne()
    {
        WordEntry word = Invasion();
        Assert.AreEqual(10, ThreatSpec.GetWeaponDropCount(word, 20, config));
        Assert.AreEqual(3, ThreatSpec.GetWeaponDropCount(word, 7, config));
        Assert.AreEqual(1, ThreatSpec.GetWeaponDropCount(word, 1, config));
        Assert.AreEqual(0, ThreatSpec.GetWeaponDropCount(words.FindById("atom_bombasi"), 20, config));
    }

    [Test]
    public void Warning_IsAtLeastTheGlobalMinimum()
    {
        Assert.GreaterOrEqual(ThreatSpec.GetWarningSeconds(Invasion(), config), config.globalThreatWarningSeconds);
    }

    // ---- GlobalThreat akışı ----

    [Test]
    public void Threat_DropsWeapons_ThenReleasesKeysAfterWarning()
    {
        var world = Players(8);
        var sink = new CollectingSink();
        var threat = Start(world, sink);

        Assert.AreEqual(ThreatPhase.Warning, threat.Phase);
        Assert.AreEqual(4, threat.Weapons.Drops.Count, "8 oyuncunun yarısı");
        Assert.AreEqual(0, threat.Zones.Zones.Count);
        Assert.AreEqual(0, sink.Models.Count, "Uyarı bitmeden anahtar gelmez");
        foreach (WeaponDrop drop in threat.Weapons.Drops)
        {
            Assert.AreEqual("tabanca", drop.Weapon.id);
            Assert.IsTrue(arena.Contains(drop.Position));
        }

        threat.Tick(ThreatSpec.GetWarningSeconds(Invasion(), config) + 0.1f);

        Assert.AreEqual(ThreatPhase.Active, threat.Phase);
        Assert.AreEqual(16, sink.Models.Count, "words.json: 16 anahtar");
        foreach (CreatureModel key in sink.Models)
            Assert.IsTrue(key.IsKillable);
    }

    [Test]
    public void Threat_WithoutWordLookup_DropsNoWeapons()
    {
        var threat = new GlobalThreat(Invasion(), null, config, arena, Players(6), new Random(1), new CollectingSink());
        Assert.AreEqual(0, threat.Weapons.Drops.Count);
    }

    [Test]
    public void Threat_SteppingOnWeapon_ArmsPlayer_AndRemovesIt()
    {
        var world = Players(6);
        var threat = Start(world, new CollectingSink());
        WeaponDrop drop = threat.Weapons.Drops[0];
        int before = threat.Weapons.Drops.Count;

        world.Move(1, drop.Position);
        threat.Tick(0.05f);

        PlayerState player = world.Players[0];
        Assert.IsTrue(player.Status.HasWeapon);
        Assert.AreEqual("tabanca", player.Status.Weapon.id);
        Assert.AreEqual(words.FindById("tabanca").stats.magazine, player.Status.WeaponShots, "Tabancanın şarjörü kelimeden");
        Assert.AreEqual(words.FindById("tabanca").stats.reserve, player.Status.WeaponReserve, "Yedeği de kelimeden");
        Assert.AreEqual(before - 1, threat.Weapons.Drops.Count);
        Assert.IsTrue(drop.IsTaken);
        Assert.AreSame(player, drop.TakenBy);
    }

    [Test]
    public void Threat_WhenFinished_UntakenWeaponsVanish()
    {
        var world = Players(6);
        var threat = Start(world, new CollectingSink());
        var removed = new List<WeaponDrop>();
        threat.Weapons.Removed += removed.Add;
        int dropped = threat.Weapons.Drops.Count;

        for (int i = 0; i < 400 && threat.Phase != ThreatPhase.Finished; i++) threat.Tick(0.1f);

        Assert.AreEqual(ThreatPhase.Finished, threat.Phase);
        Assert.AreEqual(0, threat.Weapons.Drops.Count);
        Assert.AreEqual(dropped, removed.Count);
    }

    // ---- Kapma kuralı ----

    [Test]
    public void Pickup_FullInventoryOrFlyingPlayers_CannotTake_NearestEligibleWins()
    {
        var world = new FakeWorld();
        PlayerState armed = world.Add(1, Vector2.zero);
        PlayerState flier = world.Add(2, Vector2.zero);
        PlayerState far = world.Add(3, new Vector2(0.5f, 0f));
        PlayerState near = world.Add(4, new Vector2(0.2f, 0f));
        armed.Status.ArmWeapon(words.FindById("tufek"), 1, 10f); // Üç yuva da dolu
        armed.Status.ArmWeapon(words.FindById("silah"), 1, 10f);
        armed.Status.ArmWeapon(words.FindById("kilic"), 1, 10f);
        flier.Status.ApplyFlight(5f, 1f);

        var field = new WeaponDropField();
        field.Add(new WeaponDrop(words.FindById("tabanca"), Vector2.zero, 0.7f));
        Assert.AreEqual(1, field.Update(world, config));

        Assert.AreEqual("kilic", armed.Status.Weapon.id, "Envanteri dolu oyuncunun silahı değişmez");
        Assert.AreEqual(3, armed.Status.Inventory.Count);
        Assert.IsFalse(flier.Status.HasWeapon);
        Assert.IsFalse(far.Status.HasWeapon);
        Assert.IsTrue(near.Status.HasWeapon);
    }

    [Test]
    public void Pickup_OutsideRadius_DoesNothing()
    {
        var world = new FakeWorld();
        PlayerState player = world.Add(1, new Vector2(2f, 0f));
        var field = new WeaponDropField();
        field.Add(new WeaponDrop(words.FindById("tabanca"), Vector2.zero, 0.7f));

        Assert.AreEqual(0, field.Update(world, config));
        Assert.IsFalse(player.Status.HasWeapon);
        Assert.AreEqual(1, field.Drops.Count);
    }

    // ---- Öldürülebilir yaratık ----

    CreatureModel Key(PlayerState target, Vector2 at)
    {
        CreatureModel key = CreatureFactory.CreateAttack(Invasion(), target, at, config, arena, 0, 1);
        return key;
    }

    [Test]
    public void Bullet_KillsKillableCreature_AndStops()
    {
        var world = new FakeWorld();
        PlayerState shooter = world.Add(1, Vector2.zero);
        PlayerState behind = world.Add(2, new Vector2(6f, 0f));
        CreatureModel key = Key(shooter, new Vector2(3f, 0f));

        CreatureModel bullet = WeaponFire.Build(shooter, words.FindById("tabanca"), Vector2.zero, Vector2.right, config, arena);
        var creatures = new List<CreatureModel> { key, bullet };
        PlayerState hit = null;
        for (int i = 0; i < 60 && !bullet.IsFinished; i++) hit = bullet.TickProjectile(0.02f, world, config.playerRadius, creatures) ?? hit;

        Assert.IsTrue(key.IsFinished);
        Assert.IsTrue(key.WasKilled);
        Assert.AreSame(shooter, key.Killer);
        Assert.AreSame(key, bullet.KilledCreature);
        Assert.IsNull(hit, "Mermi anahtarda durur, arkadakine değmez");
        Assert.AreEqual(3, behind.Health.Current);
    }

    [Test]
    public void Bullet_IgnoresNonKillableCreatures()
    {
        var world = new FakeWorld();
        PlayerState shooter = world.Add(1, Vector2.zero);
        CreatureModel zombie = CreatureFactory.CreateAttack(words.FindById("zombi"), shooter, new Vector2(3f, 0f), config, arena, 0, 1);
        CreatureModel bullet = WeaponFire.Build(shooter, words.FindById("tabanca"), Vector2.zero, Vector2.right, config, arena);

        for (int i = 0; i < 60 && !bullet.IsFinished; i++) bullet.TickProjectile(0.02f, world, config.playerRadius, new[] { zombie });

        Assert.IsFalse(zombie.IsFinished);
        Assert.IsFalse(zombie.WasKilled);
    }

    [Test]
    public void Shove_KillsKillableInFront_WithoutReward()
    {
        var world = new FakeWorld();
        PlayerState hitter = world.Add(1, Vector2.zero, health: 2);
        CreatureModel inFront = Key(hitter, new Vector2(config.shoveRange * 0.5f, 0f));
        CreatureModel behind = Key(hitter, new Vector2(-config.shoveRange * 0.5f, 0f));
        var creatures = new[] { inFront, behind };

        Assert.AreEqual(1, BossRules.HitBosses(creatures, hitter, Vector2.zero, Vector2.right, config, apply: false));
        Assert.AreEqual(1, BossRules.HitBosses(creatures, hitter, Vector2.zero, Vector2.right, config, apply: true));

        Assert.IsTrue(inFront.WasKilled);
        Assert.IsFalse(behind.IsFinished);
        Assert.AreEqual(2, hitter.Health.Current, "Anahtar öldürmek boss ödülü vermez");
    }

    [Test]
    public void Kill_OnlyWorksOnKillable_AndOnce()
    {
        var world = new FakeWorld();
        PlayerState p = world.Add(1, Vector2.zero);
        CreatureModel zombie = CreatureFactory.CreateAttack(words.FindById("zombi"), p, Vector2.one, config, arena, 0, 1);
        CreatureModel key = Key(p, Vector2.one);

        Assert.IsFalse(zombie.Kill(p));
        Assert.IsTrue(key.Kill(p));
        Assert.IsFalse(key.Kill(p));
    }

    // ---- Botlar ----

    [Test]
    public void BotAim_PrefersNearestKillable_OverPlayers()
    {
        var world = new FakeWorld();
        PlayerState bot = world.Add(1, Vector2.zero);
        world.Add(2, new Vector2(2f, 0f));
        CreatureModel key = Key(bot, new Vector2(0f, 4f));

        Assert.IsTrue(WeaponFire.TryAimForBot(bot, Vector2.zero, world, new[] { key }, 10f, out Vector2 direction));
        Assert.AreEqual(Vector2.up, direction);

        key.Kill(bot);
        Assert.IsTrue(WeaponFire.TryAimForBot(bot, Vector2.zero, world, new[] { key }, 10f, out direction));
        Assert.AreEqual(Vector2.right, direction, "Anahtar kalmayınca rakibe nişan");
    }

    [Test]
    public void Refuge_UnarmedBotRunsToNearestWeapon_ArmedBotDoesNot()
    {
        var world = Players(6);
        var threat = Start(world, new CollectingSink());
        var threats = new List<GlobalThreat> { threat };
        PlayerState bot = world.Players[0];

        Assert.IsTrue(RefugeFinder.TryGetRefuge(threats, bot, Vector2.zero, out Vector2 point));
        threat.Weapons.TryGetNearest(Vector2.zero, out WeaponDrop nearest);
        Assert.AreEqual(nearest.Position, point);
        Assert.IsFalse(RefugeFinder.IsSheltered(threats, bot), "Silahın yanında durmak korumaz");

        bot.Status.ArmWeapon(words.FindById("tabanca"), 6, 15f);
        Assert.IsFalse(RefugeFinder.TryGetRefuge(threats, bot, Vector2.zero, out _));
    }
}
