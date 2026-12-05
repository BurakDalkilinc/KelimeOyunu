using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;
using Random = System.Random;

/// <summary>
/// Meme paketi parti 2 testleri: simitçi martı ("thief": eşyayı kapar, vurulursa düşürür), bober ("builder": kütük duvar,
/// itişle kırılır, ağda görünüşüyle gider), ohio ("shuffle": yaratıklar başka yaratıklara dönüşür, sonra eski hâline döner).
/// </summary>
public class MemePackTwoTests
{
    class FakeWorld : ICreatureWorld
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

        public bool TryApplyKnockback(int playerId, Vector2 offset) => false;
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

    // ---- Kelime verisi ----

    [Test]
    public void Words_Exist_WithExpectedTags()
    {
        WordEntry gull = words.FindById("simitci_marti");
        Assert.IsNotNull(gull);
        Assert.IsTrue(gull.HasTag("thief") && gull.HasTag("flying") && gull.HasTag("swarm") && gull.HasTag("killable"));
        Assert.AreEqual(5, TagRegistry.GetSpawnCount(gull));

        WordEntry bober = words.FindById("bober");
        Assert.IsNotNull(bober);
        Assert.IsTrue(bober.HasTag("builder"));
        Assert.AreEqual(3, TagRegistry.GetSpawnCount(bober));

        WordEntry ohio = words.FindById("ohio");
        Assert.IsNotNull(ohio);
        Assert.IsTrue(ohio.HasTag("shuffle"));
        Assert.AreEqual(WordEntry.ScopeTarget, ohio.scope);
    }

    [TestCase("martı", "simitci_marti")]
    [TestCase("simitçi martı", "simitci_marti")]
    [TestCase("seagull", "simitci_marti")]
    [TestCase("bóbr", "bober")]
    [TestCase("bober", "bober")]
    [TestCase("only in ohio", "ohio")]
    [TestCase("ohio", "ohio")]
    [TestCase("kunduz", "kunduz")]
    [TestCase("pigeon", "guvercin")]
    public void Aliases_FindTheWord(string written, string id)
    {
        WordLookupResult result = words.Lookup(written);
        Assert.IsNotNull(result.Entry, written);
        Assert.AreEqual(id, result.Entry.id);
    }

    // ---- Simitçi martı (thief) ----

    CreatureModel MakeGull(PlayerState target, Vector2 at)
    {
        List<CreatureModel> gulls = CreatureBuilder.BuildAttack(words.FindById("simitci_marti"), target, Vector2.zero, config, arena, new Random(1));
        CreatureModel gull = gulls[0];
        gull.PlaceAt(at);
        return gull;
    }

    [Test]
    public void Gull_IsHarmlessKillableThief()
    {
        var world = new FakeWorld();
        PlayerState target = world.Add(1, Vector2.zero);
        CreatureModel gull = MakeGull(target, new Vector2(5f, 0f));

        Assert.IsTrue(gull.IsThief);
        Assert.IsTrue(gull.IsKillable);
        Assert.AreEqual(0, gull.Damage);
    }

    [Test]
    public void Gull_DivesAtNearestHolder_AndSnatchesWeapon()
    {
        var world = new FakeWorld();
        PlayerState empty = world.Add(1, new Vector2(1f, 0f));
        PlayerState armed = world.Add(2, new Vector2(6f, 0f));
        armed.Status.ArmWeapon(words.FindById("tabanca"), 4, 20f);

        CreatureModel gull = MakeGull(empty, new Vector2(0f, 0f));
        Assert.IsFalse(ThiefRules.Tick(gull, world, config), "Uzaktayken kapamaz");
        Assert.AreSame(armed, gull.Target, "Elinde eşya olana döner");

        gull.PlaceAt(new Vector2(6f, 0f));
        Assert.IsTrue(ThiefRules.Tick(gull, world, config));

        Assert.IsFalse(armed.Status.HasWeapon, "Silah gitti");
        Assert.AreEqual(3, armed.Health.Current, "Hasar yok");
        Assert.IsNotNull(gull.Carried);
        Assert.AreEqual(CarriedItemKind.Weapon, gull.Carried.Kind);
        Assert.AreEqual(4, gull.Carried.Shots);
        Assert.IsTrue(gull.IsLeaving || gull.LifeLeft <= config.thiefEscapeSeconds + 0.001f, "Kapınca kaçar");
    }

    [Test]
    public void Gull_KilledWithLoot_DropsIt_FindersKeepers()
    {
        var world = new FakeWorld();
        PlayerState victim = world.Add(1, Vector2.zero);
        PlayerState finder = world.Add(2, new Vector2(9f, 9f));
        victim.Status.ArmWeapon(words.FindById("tabanca"), 3, 20f);

        CreatureModel gull = MakeGull(victim, Vector2.zero);
        Assert.IsTrue(ThiefRules.Tick(gull, world, config));
        gull.PlaceAt(new Vector2(4f, 2f));
        Assert.IsTrue(gull.Kill(finder));

        var field = new WeaponDropField();
        Assert.IsTrue(ThiefRules.DropLoot(gull, field, config, arena));
        Assert.AreEqual(1, field.Drops.Count);
        Assert.AreEqual("item:tabanca", field.Drops[0].SnapshotType);
        Assert.IsNull(gull.Carried);

        world.Move(finder.Id, new Vector2(4f, 2f));
        Assert.AreEqual(1, field.Update(world, config));
        Assert.IsTrue(finder.Status.HasWeapon);
        Assert.AreEqual(3, finder.Status.WeaponShots, "Kalan mermi korunur");
        Assert.AreEqual(0, field.Drops.Count);
    }

    [Test]
    public void Gull_ThatFliesAway_DropsNothing()
    {
        var world = new FakeWorld();
        PlayerState victim = world.Add(1, Vector2.zero);
        victim.Status.ApplyShield(2, 10f);
        CreatureModel gull = MakeGull(victim, Vector2.zero);
        Assert.IsTrue(ThiefRules.Tick(gull, world, config));

        var field = new WeaponDropField();
        Assert.IsFalse(ThiefRules.DropLoot(gull, field, config, arena), "Kaçan martı eşyayı götürür");
        Assert.AreEqual(0, field.Drops.Count);
    }

    [Test]
    public void CarriedItem_Shield_RoundTrips()
    {
        var owner = new PlayerState(1, "A", 3);
        owner.Status.ApplyShield(2, 10f);
        CarriedItem item = CarriedItem.TakeFrom(owner);

        Assert.IsNotNull(item);
        Assert.AreEqual(CarriedItemKind.Shield, item.Kind);
        Assert.AreEqual(CarriedItem.ShieldId, item.Id);
        Assert.IsFalse(owner.Status.HasShield);

        var other = new PlayerState(2, "B", 3);
        Assert.IsTrue(item.CanGiveTo(other));
        item.GiveTo(other);
        Assert.IsTrue(other.Status.HasShield);
        Assert.AreEqual(2, other.Status.ShieldCharges);
    }

    [Test]
    public void CarriedItem_Vehicle_DismountsDriver()
    {
        var driver = new PlayerState(1, "A", 3);
        driver.Status.Mount(words.FindById("araba"), 10f);
        Assert.IsTrue(CarriedItem.HasAny(driver));

        CarriedItem item = CarriedItem.TakeFrom(driver);
        Assert.AreEqual(CarriedItemKind.Vehicle, item.Kind);
        Assert.IsFalse(driver.Status.IsDriving);
        Assert.IsFalse(CarriedItem.HasAny(driver));
    }

    [Test]
    public void ItemType_Helpers()
    {
        Assert.IsTrue(WeaponDrop.IsItemType("item:shield"));
        Assert.IsFalse(WeaponDrop.IsItemType(ThreatSpec.WeaponsType));
        Assert.AreEqual("tabanca", WeaponDrop.ItemIdOf("item:tabanca"));
        Assert.AreEqual(string.Empty, WeaponDrop.ItemIdOf("shelter"));
    }

    // ---- Bober (builder) ----

    [Test]
    public void Bober_BuildsLogWallInFrontOfTarget()
    {
        var world = new FakeWorld();
        PlayerState target = world.Add(1, new Vector2(2f, 0f));
        List<CreatureModel> beavers = CreatureBuilder.BuildAttack(words.FindById("bober"), target, Vector2.zero, config, arena, new Random(2));
        Assert.AreEqual(3, beavers.Count);

        CreatureModel beaver = beavers[0];
        Assert.IsTrue(beaver.IsBuilder);
        Assert.AreEqual(0, beaver.Damage);

        var walls = new WallField();
        beaver.WallSink = walls;
        beaver.PlaceAt(Vector2.zero);
        beaver.BuildCooldownLeft = 0f;

        WallSegment wall = BuilderRules.Tick(beaver, 0.1f, world, config);
        Assert.IsNotNull(wall);
        Assert.AreEqual(1, walls.Walls.Count);
        Assert.AreEqual(BuilderRules.LogStyle, wall.Style);
        Assert.AreEqual(config.builderWallHits, wall.HitPoints);
        Assert.AreEqual(2f + config.builderWallAhead, wall.Center.x, 0.01f, "Hedefin önünde");
        Assert.AreEqual(0f, Vector2.Dot(wall.Direction, Vector2.right), 0.01f, "Yola dik");
        Assert.AreEqual(config.builderWallLength, wall.Length, 0.001f);
        Assert.AreEqual(config.builderWallSeconds, wall.LifeLeft, 0.001f);

        Assert.IsNull(BuilderRules.Tick(beaver, 0.1f, world, config), "Bekleme süresi dolmadan ikinci duvar yok");
        Assert.IsNotNull(BuilderRules.Tick(beaver, config.builderIntervalSeconds, world, config));
        Assert.AreEqual(2, beaver.WallsBuilt);
    }

    [Test]
    public void Bober_FarFromTarget_DoesNotBuild()
    {
        var world = new FakeWorld();
        PlayerState target = world.Add(1, new Vector2(12f, 0f));
        CreatureModel beaver = CreatureBuilder.BuildAttack(words.FindById("bober"), target, Vector2.zero, config, arena, new Random(2))[0];
        beaver.WallSink = new WallField();
        beaver.PlaceAt(Vector2.zero);
        beaver.BuildCooldownLeft = 0f;

        Assert.IsNull(BuilderRules.Tick(beaver, 0.1f, world, config));
    }

    [Test]
    public void LogWall_BreaksAfterTwoShoves_BrickWallDoesNot()
    {
        var walls = new WallField();
        WallSegment log = walls.Add(BuilderRules.MakeWall(new Vector2(-3f, 0f), Vector2.zero, config));
        WallSegment brick = walls.Add(new WallSegment(new Vector2(-1f, 3f), Vector2.right, 2f, 0.5f, 10f));

        Vector2 standing = log.Center - Vector2.right * 0.6f;
        Assert.AreEqual(0, WallBreakRules.HitWalls(walls, standing, Vector2.left, config, apply: true), "Arkası dönükken vuramaz");
        Assert.AreEqual(1, WallBreakRules.HitWalls(walls, standing, Vector2.right, config, apply: true));
        Assert.IsFalse(log.IsExpired);
        Assert.AreEqual(1, WallBreakRules.HitWalls(walls, standing, Vector2.right, config, apply: true));
        Assert.IsTrue(log.IsExpired && log.WasBroken, "İkinci itişte kırılır");

        Assert.AreEqual(0, WallBreakRules.HitWalls(walls, brick.Center - Vector2.up * 0.6f, Vector2.up, config, apply: true),
                        "Tuğla duvar kırılmaz");
        Assert.IsFalse(brick.IsExpired);
    }

    [Test]
    public void WallSnapshot_CarriesStyle_AndReadsOldFormat()
    {
        var walls = new List<WallSnapshot>
        {
            new WallSnapshot { Id = 1, CenterX = 1f, CenterY = 2f, DirX = 1f, Length = 2f, Thickness = 0.5f, LifeRatio = 0.5f, Style = "log" },
            new WallSnapshot { Id = 2, CenterX = -1f, DirY = 1f, Length = 3f, Thickness = 0.4f, LifeRatio = 1f },
        };
        Assert.IsTrue(WallSnapshotCodec.TryDecode(WallSnapshotCodec.Encode(walls), out List<WallSnapshot> back));
        Assert.AreEqual(2, back.Count);
        Assert.AreEqual("log", back[0].Style);
        Assert.AreEqual(string.Empty, back[1].Style);

        Assert.IsTrue(WallSnapshotCodec.TryDecode("7|1|2|1|0|2|0.5|0.5", out List<WallSnapshot> legacy));
        Assert.AreEqual(7, legacy[0].Id);
        Assert.AreEqual(string.Empty, legacy[0].Style);
    }

    // ---- Ohio (shuffle) ----

    [Test]
    public void ShufflePool_OnlyRunningLocalCreatures()
    {
        List<WordEntry> pool = ShuffleRules.BuildPool(words.Words);
        Assert.Greater(pool.Count, 10);
        Assert.IsTrue(pool.Contains(words.FindById("zombi")));
        Assert.IsFalse(pool.Contains(words.FindById("ohio")), "Kendisi havuzda yok");
        Assert.IsFalse(pool.Contains(words.FindById("kapibara")), "Yerinde duran yok");
        foreach (WordEntry word in pool)
        {
            Assert.AreNotEqual(WordEntry.ScopeGlobal, word.scope, word.id);
            Assert.AreEqual(WordEntry.CategoryAttack, word.category, word.id);
        }
    }

    [Test]
    public void Ohio_DisguisesCreatures_ThenRestoresThem()
    {
        var target = new PlayerState(1, "A", 3);
        List<WordEntry> pool = ShuffleRules.BuildPool(words.Words);

        CreatureModel ohio = CreatureBuilder.BuildAttack(words.FindById("ohio"), target, Vector2.zero, config, arena, new Random(4))[0];
        Assert.IsTrue(ohio.IsShuffler);
        ohio.ShufflePool = pool;
        ohio.ShuffleRandom = new Random(9);

        CreatureModel zombie = CreatureBuilder.BuildAttack(words.FindById("zombi"), target, Vector2.zero, config, arena, new Random(5))[0];
        float zombieSpeed = zombie.Speed;
        var creatures = new List<CreatureModel> { ohio, zombie };

        Assert.AreEqual(1, ShuffleRules.Tick(ohio, 0.1f, creatures, config), "İlk karede dönüştürür (kendisini değil)");
        Assert.AreNotSame(zombie.Word, zombie.ShownWord);
        Assert.IsTrue(pool.Contains(zombie.ShownWord));
        Assert.AreSame(words.FindById("zombi"), zombie.Word, "Asıl kelime değişmez");

        Assert.AreEqual(0, ShuffleRules.Tick(ohio, 1f, creatures, config), "3 sn dolmadan yeniden karıştırmaz");
        Assert.AreEqual(1, ShuffleRules.Tick(ohio, config.shuffleIntervalSeconds, creatures, config));

        for (int i = 0; i < 20 && !ohio.IsFinished; i++) ShuffleRules.Tick(ohio, 1f, creatures, config);
        Assert.IsTrue(ohio.IsFinished);
        Assert.AreSame(zombie.Word, zombie.ShownWord, "Süre bitince eski hâline döner");
        Assert.AreEqual(zombieSpeed, zombie.Speed, 0.001f);
    }

    [Test]
    public void Ohio_WithNoCreatures_SpawnsExtras()
    {
        var target = new PlayerState(1, "A", 3);
        List<WordEntry> pool = ShuffleRules.BuildPool(words.Words);

        List<CreatureModel> extras = ShuffleRules.BuildExtras(new List<CreatureModel>(), pool, target, Vector2.zero, config, arena, new Random(6));
        Assert.AreEqual(config.shuffleExtraCreatures, extras.Count);

        CreatureModel zombie = CreatureBuilder.BuildAttack(words.FindById("zombi"), target, Vector2.zero, config, arena, new Random(5))[0];
        Assert.AreEqual(0, ShuffleRules.BuildExtras(new List<CreatureModel> { zombie }, pool, target, Vector2.zero, config, arena, new Random(6)).Count,
                        "Yaratık varsa ek doğmaz");
    }
}
