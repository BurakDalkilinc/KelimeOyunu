using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;
using Random = System.Random;

/// <summary>
/// Meme paketi parti 1 testleri: yer lav ("fire" + "map_wide", "furniture" çözümü), kapibara ("sanctuary": yanında hasar yok),
/// kuşlar gerçek değil ("reveal": görünmezlik işlemez, "killable" kuşlar).
/// </summary>
public class MemePackOneTests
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
        WordEntry lava = words.FindById("yer_lav");
        Assert.IsNotNull(lava);
        Assert.AreEqual(WordEntry.ScopeGlobal, lava.scope);
        Assert.IsTrue(lava.HasTag("fire") && lava.HasTag("map_wide"));
        Assert.AreEqual("furniture", lava.counter.type);
        Assert.IsTrue(ThreatSpec.HasZones(lava), "Eşya bir çözüm alanıdır");

        WordEntry capybara = words.FindById("kapibara");
        Assert.IsNotNull(capybara);
        Assert.IsTrue(capybara.HasTag("sanctuary"));

        WordEntry birds = words.FindById("kuslar_gercek_degil");
        Assert.IsNotNull(birds);
        Assert.IsTrue(birds.HasTag("reveal") && birds.HasTag("killable") && birds.HasTag("flying"));
        Assert.AreEqual(6, TagRegistry.GetSpawnCount(birds));
    }

    [TestCase("the floor is lava", "yer_lav")]
    [TestCase("yer lav", "yer_lav")]
    [TestCase("capybara", "kapibara")]
    [TestCase("birds aren't real", "kuslar_gercek_degil")]
    [TestCase("kuş dron", "kuslar_gercek_degil")]
    public void Aliases_FindTheWord(string written, string id)
    {
        WordLookupResult result = words.Lookup(written);
        Assert.IsNotNull(result.Entry, written);
        Assert.AreEqual(id, result.Entry.id);
    }

    [Test]
    public void Dron_StillMeansHelicopter()
    {
        Assert.AreEqual("helikopter", words.Lookup("dron").Entry.id);
    }

    // ---- Yer lav ----

    [Test]
    public void MapWide_WithFire_CreatesLavaFloor()
    {
        List<IThreatEffect> effects = TagRegistry.CreateThreatEffects(words.FindById("yer_lav"));
        Assert.AreEqual(1, effects.Count, "Ateş etiketi map_wide ile ikinci etki üretmez");
        Assert.IsInstanceOf<LavaFloorEffect>(effects[0]);
        Assert.IsTrue(effects[0].NeedsWarning);
    }

    [Test]
    public void LavaFloor_DropsFurniture_WithCapacityTwo()
    {
        var world = new FakeWorld();
        for (int i = 1; i <= 8; i++) world.Add(i, new Vector2(-12f + i * 2f, 0f));

        var threat = new GlobalThreat(words.FindById("yer_lav"), null, config, arena, world, new Random(3));

        Assert.AreEqual(ThreatPhase.Warning, threat.Phase);
        Assert.AreEqual(3, threat.Zones.Zones.Count);
        foreach (SafeZone zone in threat.Zones.Zones)
        {
            Assert.AreEqual("furniture", zone.Type);
            Assert.AreEqual(2, zone.Capacity);
        }
        Assert.AreEqual(5f, threat.WarningLeft, 0.001f);
    }

    [Test]
    public void LavaFloor_BurnsOnlyThoseOnTheFloor_EverySecond()
    {
        var world = new FakeWorld();
        PlayerState floor = world.Add(1, new Vector2(-12f, -8f), 680);
        PlayerState safe = world.Add(2, new Vector2(12f, 8f), 680);
        PlayerState flyer = world.Add(3, new Vector2(-12f, 8f), 680);

        var threat = new GlobalThreat(words.FindById("yer_lav"), null, config, arena, world, new Random(5));
        world.Move(safe.Id, threat.Zones.Zones[0].Position); // Eşyanın üstüne çıktı
        flyer.Status.ApplyFlight(60f, 1f);

        Step(threat, 5.1f); // Uyarı biter, lav başlar
        Assert.AreEqual(ThreatPhase.Active, threat.Phase);
        Assert.AreEqual(680, floor.Health.Current, "İlk saniye dolmadan yakmaz");

        Step(threat, 10.4f);
        Assert.AreEqual(580, floor.Health.Current, "10 sn boyunca saniyede 10 can");
        Assert.IsTrue(floor.Status.CharLevel > 0f, "Lav ateş hasarıdır: kömürleştirir");
        Assert.AreEqual(680, safe.Health.Current, "Eşyanın üstündeki yanmaz");
        Assert.AreEqual(680, flyer.Health.Current, "Uçan lavın üstünden geçer");

        Step(threat, 5f);
        Assert.AreEqual(580, floor.Health.Current, "Süre bitince yakmaz");
    }

    [Test]
    public void FurnitureIcon_VariantIsStableForPosition()
    {
        string a = ZoneIcon.VariantName("furniture", new Vector2(3.21f, -4.5f), 3);
        string b = ZoneIcon.VariantName("furniture", new Vector2(3.2101f, -4.4999f), 3);
        Assert.AreEqual(a, b, "Ağdan gelen konumdaki küçük kayma aynı eşyayı çizdirir");
        Assert.AreEqual("houses", ZoneIcon.VariantName("houses", new Vector2(1f, 2f), 1));

        var seen = new HashSet<string>();
        for (int i = 0; i < 40; i++) seen.Add(ZoneIcon.VariantName("furniture", new Vector2(i * 1.3f, i * -0.7f), 3));
        Assert.AreEqual(3, seen.Count, "Kanepe, masa ve sandalye hepsi çıkar");
    }

    [Test]
    public void Furniture_HasOwnTextsAndColor()
    {
        Assert.AreNotEqual(ThreatText.GetHint(null), ThreatText.GetHint("furniture"));
        Assert.AreNotEqual(ThreatText.GetZoneName("zzz"), ThreatText.GetZoneName("furniture"));
    }

    // ---- Kapibara ----

    CreatureModel Capybara(FakeWorld world, PlayerState target)
    {
        List<CreatureModel> models = CreatureBuilder.BuildAttack(words.FindById("kapibara"), target, new Vector2(10f, 5f),
                                                                 config, arena, new Random(1));
        Assert.AreEqual(1, models.Count);
        return models[0];
    }

    [Test]
    public void Capybara_SitsInTheMiddle_AndDoesNotMove()
    {
        var world = new FakeWorld();
        PlayerState target = world.Add(1, new Vector2(10f, 5f));
        CreatureModel capybara = Capybara(world, target);

        Assert.IsTrue(capybara.IsSanctuary);
        Assert.AreEqual(Vector2.zero, capybara.Position);
        Assert.AreEqual(2f, capybara.SanctuaryRadius, 0.001f);
        Assert.IsFalse(capybara.IsHarmful, "Botlar kapibaradan kaçmaz");

        var hits = new List<CreatureHit>();
        for (int i = 0; i < 20; i++) CreatureDriver.Advance(capybara, 0.1f, world, config, hits, null);
        Assert.AreEqual(Vector2.zero, capybara.Position);
    }

    [Test]
    public void Capybara_BlocksDamageNearby_Only()
    {
        var world = new FakeWorld();
        PlayerState near = world.Add(1, new Vector2(1.5f, 0f));
        PlayerState far = world.Add(2, new Vector2(8f, 0f));
        CreatureModel capybara = Capybara(world, far);
        var hits = new List<CreatureHit>();

        CreatureDriver.Advance(capybara, 0.1f, world, config, hits, null);
        Assert.IsTrue(near.Status.IsSanctuaried);
        Assert.IsFalse(far.Status.IsSanctuaried);

        near.Status.ApplyShield(1, 10f);
        Assert.AreEqual(0, near.TakeDamage(1));
        Assert.AreEqual(3, near.Health.Current);
        Assert.IsTrue(near.Status.HasShield, "Kapibara korurken kalkan harcanmaz");
        near.TakeFireDamage(1, config);
        Assert.AreEqual(3, near.Health.Current);
        Assert.AreEqual(1, far.TakeDamage(1));
    }

    [Test]
    public void Capybara_ProtectionFades_AfterLeaving_AndEndsWithLife()
    {
        var world = new FakeWorld();
        PlayerState player = world.Add(1, new Vector2(0.5f, 0f));
        CreatureModel capybara = Capybara(world, player);
        var hits = new List<CreatureHit>();

        CreatureDriver.Advance(capybara, 0.1f, world, config, hits, null);
        world.Move(player.Id, new Vector2(9f, 0f));
        player.Status.Tick(config.sanctuaryLingerSeconds + 0.01f);
        Assert.IsFalse(player.Status.IsSanctuaried);

        player.Eliminate(); // Hedef elense de kapibara kalır
        CreatureDriver.Advance(capybara, 1f, world, config, hits, null);
        Assert.IsFalse(capybara.IsFinished);
        CreatureDriver.Advance(capybara, 10f, world, config, hits, null);
        Assert.IsTrue(capybara.IsFinished);
    }

    [Test]
    public void SanctuaryFinder_SendsBotsToCapybara()
    {
        var world = new FakeWorld();
        PlayerState player = world.Add(1, new Vector2(6f, 0f));
        CreatureModel capybara = Capybara(world, player);
        var creatures = new List<CreatureModel> { capybara };

        Assert.IsTrue(SanctuaryFinder.TryGetSanctuary(creatures, new Vector2(6f, 0f), out Vector2 point, out bool inside));
        Assert.AreEqual(Vector2.zero, point);
        Assert.IsFalse(inside);
        Assert.IsTrue(SanctuaryFinder.TryGetSanctuary(creatures, new Vector2(1f, 1f), out _, out inside));
        Assert.IsTrue(inside);

        capybara.TickSanctuary(100f, world, 0.1f); // Süresi doldu
        Assert.IsFalse(SanctuaryFinder.TryGetSanctuary(creatures, Vector2.zero, out _, out _));
    }

    // ---- Kuşlar gerçek değil ----

    [Test]
    public void Birds_RevealEveryone_StealthStopsWorking()
    {
        var world = new FakeWorld();
        PlayerState hider = world.Add(1, new Vector2(5f, 0f));
        PlayerState other = world.Add(2, new Vector2(-5f, 0f));
        hider.Status.ApplyStealth(30f, "cali");
        Assert.IsTrue(hider.Status.IsStealthed);

        List<CreatureModel> birds = CreatureBuilder.BuildAttack(words.FindById("kuslar_gercek_degil"), other, new Vector2(-5f, 0f),
                                                                config, arena, new Random(2));
        Assert.AreEqual(6, birds.Count);
        foreach (CreatureModel bird in birds)
        {
            Assert.IsTrue(bird.Reveals && bird.IsKillable && bird.IsFlying);
            Assert.IsFalse(bird.IsHarmful, "Kuşlar zarar vermez, botlar kaçmaz");
        }

        var hits = new List<CreatureHit>();
        CreatureDriver.Advance(birds[0], 0.1f, world, config, hits, null);
        Assert.IsTrue(hider.Status.IsRevealed && other.Status.IsRevealed);
        Assert.IsFalse(hider.Status.IsStealthed, "Açığa çıkınca görünmezlik işlemez");
        Assert.IsNull(hider.Status.StealthDisguise, "Kamuflaj da düşer");
        Assert.AreEqual(StatusFlags.Revealed, StatusFlagsUtil.Of(hider.Status) & StatusFlags.Revealed);

        // Bütün kuşlar vurulunca etki kısa sürede biter; kalan görünmezlik geri gelir.
        foreach (CreatureModel bird in birds) bird.Kill(other);
        CreatureDriver.Advance(birds[0], 0.1f, world, config, hits, null);
        hider.Status.Tick(config.revealLingerSeconds + 0.01f);
        Assert.IsFalse(hider.Status.IsRevealed);
        Assert.IsTrue(hider.Status.IsStealthed);
        Assert.AreEqual("cali", hider.Status.StealthDisguise);
    }

    [Test]
    public void Birds_FallToABullet()
    {
        var world = new FakeWorld();
        PlayerState shooter = world.Add(1, new Vector2(-5f, 0f));
        List<CreatureModel> birds = CreatureBuilder.BuildAttack(words.FindById("kuslar_gercek_degil"), shooter, new Vector2(-5f, 0f),
                                                                config, arena, new Random(2));
        CreatureModel bird = birds[0];
        Assert.IsTrue(WeaponFire.TryAimAtNearestKillable(birds, bird.Position + Vector2.left * 2f, 10f, out _),
                      "Silahlı bot kuşlara nişan alır");
    }

    static void Step(GlobalThreat threat, float seconds)
    {
        for (float t = 0f; t < seconds; t += 0.05f) threat.Tick(0.05f);
    }
}
