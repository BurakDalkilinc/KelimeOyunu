using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;
using Random = System.Random;

/// <summary>
/// Kırmızı ışık testleri ("freeze_watch" etiketi, "finish_line" çözümü): lamba yeşil → sarı → kırmızı döner, kırmızıda kımıldayan
/// hasar alıp en başa döner (bir kırmızıda bir kez), çizgiyi geçen güvendedir; yarış sonunda birinci silah alır, sonuncu elenir;
/// botlara yol söylenir.
/// </summary>
public class RedLightTests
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

        public Vector2 PositionOf(int id) => positions[id];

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
        config = ScriptableObject.CreateInstance<GameConfig>();
        arena = new ArenaBounds(config.arenaSize);
    }

    [TearDown]
    public void TearDown()
    {
        if (config != null) Object.DestroyImmediate(config);
    }

    WordEntry RedLight => words.FindById("kirmizi_isik");

    // ---- Kelime verisi ----

    [Test]
    public void Word_IsGlobalFreezeWatch_WithFinishLine()
    {
        WordEntry word = RedLight;
        Assert.IsNotNull(word);
        Assert.AreEqual(WordEntry.ScopeGlobal, word.scope);
        Assert.IsTrue(word.HasTag("freeze_watch"));
        Assert.AreEqual(ThreatSpec.FinishLineType, word.counter.type);
        Assert.IsFalse(ThreatSpec.HasZones(word), "Bitiş çizgisi daire biçimli bir sığınak değildir");
        Assert.AreEqual(5f, ThreatSpec.GetWarningSeconds(word, config), 0.001f);

        List<IThreatEffect> effects = TagRegistry.CreateThreatEffects(word);
        Assert.AreEqual(1, effects.Count);
        Assert.IsInstanceOf<FreezeWatchEffect>(effects[0]);
    }

    [TestCase("kırmızı ışık")]
    [TestCase("KIRMIZI IŞIK")]
    [TestCase("kırmızı ışık yeşil ışık")]
    [TestCase("heykel")]
    [TestCase("red light green light")]
    [TestCase("statue")]
    public void Aliases_FindTheWord(string written)
    {
        WordLookupResult result = words.Lookup(written);
        Assert.IsNotNull(result.Entry, written);
        Assert.AreEqual("kirmizi_isik", result.Entry.id);
    }

    [Test]
    public void Sounds_AndSprites_Exist()
    {
        Assert.IsNotNull(Resources.Load<AudioClip>("Audio/" + SoundId.RedLightTick));
        Assert.IsNotNull(Resources.Load<AudioClip>("Audio/" + SoundId.RedLightTurn));
        Assert.IsNotNull(Resources.Load<AudioClip>("Audio/" + SoundId.RedLightScan));
        Assert.IsNotNull(SpriteLibrary.Get("kirmizi_isik"));
        Assert.IsNotNull(SpriteLibrary.Get("kirmizi_isik_back"));
        Assert.IsNotNull(SpriteLibrary.Get("finish_line"));
    }

    // ---- Lamba zamanlaması ----

    [Test]
    public void Cycle_StartsGreen_ThenYellow_ThenRed_ThenGreen()
    {
        var cycle = new RedLightCycle(config, new Random(3));
        Assert.AreEqual(LightPhase.Green, cycle.Phase);
        Assert.That(cycle.TimeLeft, Is.InRange(config.redLightGreenMin, config.redLightGreenMax));
        Assert.AreEqual(0, cycle.RedCount);

        Assert.IsTrue(cycle.Tick(cycle.TimeLeft + 0.001f));
        Assert.AreEqual(LightPhase.Yellow, cycle.Phase);

        cycle.Tick(cycle.TimeLeft + 0.001f);
        Assert.AreEqual(LightPhase.Red, cycle.Phase);
        Assert.AreEqual(1, cycle.RedCount);
        Assert.That(cycle.TimeLeft + cycle.Elapsed, Is.InRange(config.redLightRedMin, config.redLightRedMax + 0.01f));

        cycle.Tick(cycle.TimeLeft + 0.001f);
        Assert.AreEqual(LightPhase.Green, cycle.Phase);
    }

    [Test]
    public void Cycle_BigStep_PassesSeveralLights()
    {
        var cycle = new RedLightCycle(config, new Random(1));
        cycle.Tick(30f);
        Assert.GreaterOrEqual(cycle.RedCount, 4, "30 sn'de en az 4 kırmızı yanar (yeşil ≤4 + sarı + kırmızı ≤3)");
    }

    [Test]
    public void Cycle_NoYellow_GoesStraightToRed()
    {
        config.redLightYellowSeconds = 0f;
        var cycle = new RedLightCycle(config, new Random(2));
        cycle.Tick(cycle.TimeLeft + 0.001f);
        Assert.AreEqual(LightPhase.Red, cycle.Phase);
    }

    // ---- Bitiş çizgisi ----

    // ---- Pist ----

    [Test]
    public void Track_RunsLeftToRight_InTheMiddle()
    {
        RaceTrack track = RaceTrack.Build(arena, config);
        Assert.AreEqual(Vector2.right, track.Finish.Direction, "Bitiş sağda");
        Assert.AreEqual(arena.HalfSize.x - config.redLightFinishDepth, track.Finish.Offset, 0.001f);
        Assert.AreEqual(-arena.HalfSize.x + config.redLightStartInset, track.StartX, 0.001f);
        Assert.AreEqual(config.redLightTrackHeight * 0.5f, track.HalfHeight, 0.001f);
        Assert.IsTrue(track.Contains(Vector2.zero));
        Assert.IsFalse(track.Contains(new Vector2(0f, track.HalfHeight + 1f)));

        List<WallSegment> walls = track.BuildWalls(0.4f, 10f);
        Assert.AreEqual(2, walls.Count, "Üst ve alt kenar duvarı");
    }

    [TestCase(1)]
    [TestCase(8)]
    [TestCase(20)]
    [TestCase(40)]
    public void StartSlots_AreBehindTheLine_InsideTheTrack_AndApart(int count)
    {
        RaceTrack track = RaceTrack.Build(arena, config);
        List<Vector2> slots = track.StartSlots(count, config.redLightGridSpacing, config.playerRadius);
        Assert.AreEqual(count, slots.Count);
        foreach (Vector2 slot in slots)
        {
            Assert.Less(slot.x, track.StartX, "Başlangıç çizgisinin gerisinde");
            Assert.GreaterOrEqual(slot.x, -arena.HalfSize.x + config.playerRadius - 0.001f, "Arenanın içinde");
            Assert.LessOrEqual(Mathf.Abs(slot.y), track.HalfHeight - config.playerRadius + 0.001f, "Pistin içinde");
        }
        for (int a = 0; a < slots.Count; a++)
            for (int b = a + 1; b < slots.Count; b++)
                Assert.Greater((slots[a] - slots[b]).magnitude, 0.3f, "İki kişi aynı yere konmaz");
    }

    [Test]
    public void FinishLine_IsAcross_AndTarget()
    {
        var line = new FinishLine(Vector2.left, 10f);
        Assert.IsTrue(line.IsAcross(new Vector2(-10f, 3f)), "Çizginin üstü geçmiş sayılır");
        Assert.IsTrue(line.IsAcross(new Vector2(-14f, 0f)));
        Assert.IsFalse(line.IsAcross(new Vector2(-9f, 0f)));
        Assert.AreEqual(4f, line.DistanceTo(new Vector2(-6f, 0f)), 0.001f);

        Vector2 target = line.TargetFrom(new Vector2(2f, 5f), 1.5f);
        Assert.AreEqual(new Vector2(-11.5f, 5f), target, "Çizgiye dik gidilir, yan konum korunur");
    }

    // ---- Etki ----

    bool terrainSuspended;

    (GlobalThreat threat, FreezeWatchEffect effect) Start(FakeWorld world, int seed = 7, IReadOnlyList<WordEntry> pool = null)
    {
        var threat = new GlobalThreat(RedLight, null, config, arena, world, new Random(seed), cratePool: pool)
        {
            Teleport = world.Move,
            SuspendTerrain = suspended => terrainSuspended = suspended,
        };
        threat.Tick(ThreatSpec.GetWarningSeconds(RedLight, config) + 0.01f); // Uyarı biter, oyun başlar
        Assert.AreEqual(ThreatPhase.Active, threat.Phase);
        var effect = (FreezeWatchEffect)threat.Effects[0];
        Assert.IsTrue(effect.IsActive);
        Assert.AreEqual(LightPhase.Green, effect.Light);
        return (threat, effect);
    }

    /// <summary>Kırmızı yanana dek bekler (oyuncular yerinde) ve payı geçirir.</summary>
    static void WaitForRed(GlobalThreat threat, FreezeWatchEffect effect, float extra)
    {
        int guard = 0;
        while (effect.Light != LightPhase.Red && guard++ < 1000) threat.Tick(0.05f);
        Assert.AreEqual(LightPhase.Red, effect.Light);
        threat.Tick(extra);
    }

    [Test]
    public void Warning_ShowsNoGameYet()
    {
        var world = new FakeWorld();
        world.Add(1, Vector2.zero);
        var threat = new GlobalThreat(RedLight, null, config, arena, world, new Random(1));
        Assert.AreEqual(ThreatPhase.Warning, threat.Phase);
        var effect = (FreezeWatchEffect)threat.Effects[0];
        Assert.AreEqual(LightPhase.None, effect.Light, "Pist, çizgi ve robot uyarı bitince çıkar");
        Assert.IsNull(threat.GoalHint);
    }

    [Test]
    public void MovingOnGreen_IsFine()
    {
        var world = new FakeWorld();
        PlayerState runner = world.Add(1, new Vector2(-10f, 0f));
        (GlobalThreat threat, FreezeWatchEffect effect) = Start(world);

        world.Move(1, world.PositionOf(1) + new Vector2(0.25f, 0f)); // 5 birim/sn
        threat.Tick(0.05f);

        Assert.AreEqual(3, runner.Health.Current);
        Assert.AreEqual(0, effect.Caught);
    }

    [Test]
    public void MovingOnRed_LosesOneLife_AndGoesBackToStart_OncePerRed()
    {
        var world = new FakeWorld();
        PlayerState runner = world.Add(1, new Vector2(-10f, 0f), health: 100);
        PlayerState statue = world.Add(2, new Vector2(-10f, 4f), health: 100);
        (GlobalThreat threat, FreezeWatchEffect effect) = Start(world);

        world.Move(1, new Vector2(5f, 1f)); // Yeşilde pistin ortasına kadar koştu
        threat.Tick(0.01f);
        WaitForRed(threat, effect, config.redLightGraceSeconds + 0.01f);

        Vector2 statueAt = world.PositionOf(2);
        world.Move(1, world.PositionOf(1) + effect.Finish.Direction * 0.25f);
        threat.Tick(0.05f);

        Assert.AreEqual(75, runner.Health.Current, "Kırmızıda kımıldayan 25 can kaybeder");
        Vector2 back = world.PositionOf(1);
        Assert.Less(back.x, effect.Track.StartX, "ve en başa, başlangıç çizgisinin gerisine döner");
        Assert.AreEqual(1f, back.y, 0.001f, "Kendi kulvarında");
        Assert.AreEqual(statueAt, world.PositionOf(2), "Kımıldamayan yerinde kalır");
        Assert.AreEqual(100, statue.Health.Current, "Kımıldamayan kurtulur");
        Assert.IsTrue(effect.WasCaught(1));

        world.Move(1, world.PositionOf(1) + effect.Finish.Direction * 0.25f);
        threat.Tick(0.05f);
        Assert.AreEqual(75, runner.Health.Current, "Aynı kırmızıda ikinci kez yakalanmaz");
        Assert.AreEqual(1, effect.Caught);
    }

    [Test]
    public void MovingRightAfterRed_IsForgiven_ByGrace()
    {
        var world = new FakeWorld();
        PlayerState runner = world.Add(1, new Vector2(-10f, 0f));
        (GlobalThreat threat, FreezeWatchEffect effect) = Start(world);
        WaitForRed(threat, effect, 0f);
        Assert.Less(effect.Cycle.Elapsed, config.redLightGraceSeconds);

        world.Move(1, world.PositionOf(1) + effect.Finish.Direction * 0.25f);
        threat.Tick(0.05f);

        Assert.AreEqual(3, runner.Health.Current, "Kırmızının ilk anı (ağ gecikmesi payı) sayılmaz");
    }

    [Test]
    public void TinyDrift_BelowThreshold_IsNotMovement()
    {
        var world = new FakeWorld();
        PlayerState player = world.Add(1, new Vector2(-10f, 0f));
        (GlobalThreat threat, FreezeWatchEffect effect) = Start(world);
        WaitForRed(threat, effect, config.redLightGraceSeconds + 0.01f);

        world.Move(1, world.PositionOf(1) + new Vector2(config.redLightMoveThreshold * 0.05f * 0.5f, 0f));
        threat.Tick(0.05f);

        Assert.AreEqual(3, player.Health.Current);
    }

    [Test]
    public void ShovedOnRed_CountsAsMoving()
    {
        var world = new FakeWorld();
        PlayerState victim = world.Add(1, new Vector2(-10f, 0f), health: 100);
        (GlobalThreat threat, FreezeWatchEffect effect) = Start(world);
        WaitForRed(threat, effect, config.redLightGraceSeconds + 0.01f);

        world.Move(1, world.PositionOf(1) + new Vector2(0f, 1f)); // Biri itti
        threat.Tick(0.05f);

        Assert.AreEqual(75, victim.Health.Current, "Robot affetmez");
    }

    [Test]
    public void RaceStart_TeleportsEveryoneToTheTrack_AndSuspendsTerrain()
    {
        var world = new FakeWorld();
        world.Add(1, new Vector2(10f, 8f));
        world.Add(2, new Vector2(-5f, -8f));
        PlayerState ghost = world.Add(3, new Vector2(0f, 8f));
        ghost.Eliminate();
        (GlobalThreat threat, FreezeWatchEffect effect) = Start(world);

        Assert.IsTrue(terrainSuspended, "Yarışta arazi askıda");
        foreach (int id in new[] { 1, 2 })
        {
            Vector2 at = world.PositionOf(id);
            Assert.IsTrue(effect.Track.Contains(at), id + " pistte");
            Assert.Less(at.x, effect.Track.StartX, id + " başlangıcın gerisinde");
        }
        Assert.AreEqual(new Vector2(0f, 8f), world.PositionOf(3), "Hayalet ışınlanmaz");
        Assert.AreEqual(2, effect.Walls.Count);
    }

    [Test]
    public void AcrossTheLine_IsSafe_OnRed()
    {
        var world = new FakeWorld();
        PlayerState winner = world.Add(1, new Vector2(-10f, 0f));
        world.Add(2, new Vector2(-10f, 4f));
        (GlobalThreat threat, FreezeWatchEffect effect) = Start(world);

        world.Move(1, effect.Finish.TargetFrom(world.PositionOf(1), 1f)); // Yeşilde çizgiyi geçti
        threat.Tick(0.05f);
        Assert.IsTrue(effect.HasCrossed(1));

        WaitForRed(threat, effect, config.redLightGraceSeconds + 0.01f);
        world.Move(1, world.PositionOf(1) + new Vector2(0f, 0.5f)); // Çizginin ötesinde dans eder
        threat.Tick(0.05f);
        Assert.AreEqual(3, winner.Health.Current, "Çizgiyi geçen kırmızıda yakalanmaz");
    }

    [Test]
    public void RaceEnd_FirstGetsAWeapon_LastIsEliminated_EveryoneGoesHome()
    {
        var world = new FakeWorld();
        PlayerState first = world.Add(1, new Vector2(10f, 8f));
        PlayerState middle = world.Add(2, new Vector2(-10f, -8f));
        PlayerState last = world.Add(3, new Vector2(0f, 6f), health: 5);
        last.Status.ApplyShield(3, 60f);
        WordEntry gun = words.FindById("tabanca") ?? words.FindById("silah");
        Assert.IsNotNull(gun, "Testte kullanılacak bir silah kelimesi olmalı");
        (GlobalThreat threat, FreezeWatchEffect effect) = Start(world, pool: new List<WordEntry> { gun });

        world.Move(1, effect.Finish.TargetFrom(world.PositionOf(1), 1f));
        threat.Tick(0.01f);
        world.Move(2, effect.Finish.TargetFrom(world.PositionOf(2), -2f)); // Çizgiye 2 birim kala
        world.Move(3, effect.Finish.TargetFrom(world.PositionOf(3), -9f)); // Çok geride

        int guard = 0;
        while (!effect.IsFinished && guard++ < 1000) threat.Tick(0.1f);

        Assert.IsTrue(effect.IsFinished);
        Assert.AreEqual(1, effect.WinnerId);
        Assert.AreEqual(gun, effect.Reward);
        Assert.IsTrue(first.Status.HasWeapon, "Birinci silah alır");
        Assert.IsFalse(first.Status.IsCrateWeapon, "Normal silah: gerçek hasar verir");
        Assert.AreEqual(3, effect.LoserId);
        Assert.IsFalse(last.IsAlive, "Sonuncu canı ve kalkanı ne olursa olsun elenir");
        Assert.IsTrue(middle.IsAlive);
        Assert.IsFalse(middle.Status.HasWeapon);

        Assert.IsFalse(terrainSuspended, "Yarış bitince arazi geri gelir");
        Assert.AreEqual(new Vector2(10f, 8f), world.PositionOf(1), "Herkes eski yerine döner");
        Assert.AreEqual(new Vector2(-10f, -8f), world.PositionOf(2));
        foreach (WallSegment wall in effect.Walls) Assert.LessOrEqual(wall.LifeLeft, 0f, "Pist duvarları kalkar");
        Assert.AreEqual(LightPhase.None, effect.Light);
    }

    [Test]
    public void EveryoneAcross_EndsEarly_LastToCrossIsEliminated()
    {
        var world = new FakeWorld();
        PlayerState a = world.Add(1, Vector2.zero);
        PlayerState b = world.Add(2, Vector2.zero);
        (GlobalThreat threat, FreezeWatchEffect effect) = Start(world);

        world.Move(2, effect.Finish.TargetFrom(world.PositionOf(2), 1f));
        threat.Tick(0.01f);
        Assert.IsFalse(effect.IsFinished);
        world.Move(1, effect.Finish.TargetFrom(world.PositionOf(1), 1f));
        threat.Tick(0.01f);

        Assert.IsTrue(effect.IsFinished, "Herkes geçince süre beklenmez");
        Assert.AreEqual(2, effect.WinnerId);
        Assert.AreEqual(1, effect.LoserId, "En son geçen sonuncudur");
        Assert.IsFalse(a.IsAlive);
        Assert.IsTrue(b.IsAlive);
    }

    [Test]
    public void SoleSurvivor_IsNotEliminated()
    {
        var world = new FakeWorld();
        PlayerState only = world.Add(1, Vector2.zero);
        (GlobalThreat threat, FreezeWatchEffect effect) = Start(world);

        threat.Tick(RedLight.stats.duration + 0.1f);
        Assert.IsTrue(effect.IsFinished);
        Assert.AreEqual(1, effect.WinnerId);
        Assert.AreEqual(-1, effect.LoserId, "Tek kişi kendi kendinin sonuncusu olmaz");
        Assert.IsTrue(only.IsAlive);
    }

    [Test]
    public void Duration_ComesFromTheWord()
    {
        var world = new FakeWorld();
        world.Add(1, new Vector2(-10f, 0f));
        (GlobalThreat threat, FreezeWatchEffect effect) = Start(world);
        Assert.AreEqual(RedLight.stats.duration, effect.TimeLeft, 0.05f);

        threat.Tick(RedLight.stats.duration - 0.2f);
        Assert.IsFalse(effect.IsFinished);
        threat.Tick(0.3f);
        Assert.IsTrue(effect.IsFinished);
    }

    [Test]
    public void ShieldAbsorbsTheRedLightHit()
    {
        var world = new FakeWorld();
        PlayerState player = world.Add(1, new Vector2(-10f, 0f));
        player.Status.ApplyShield(1, 60f);
        (GlobalThreat threat, FreezeWatchEffect effect) = Start(world);
        WaitForRed(threat, effect, config.redLightGraceSeconds + 0.01f);

        world.Move(1, world.PositionOf(1) + new Vector2(0f, 1f));
        threat.Tick(0.05f);

        Assert.AreEqual(3, player.Health.Current);
        Assert.IsFalse(player.Status.HasShield);
    }

    // ---- Botlar ----

    [Test]
    public void Bots_RunOnGreen_StopOnRed_StayAcross()
    {
        config.redLightBotLateChance = 0f;
        var world = new FakeWorld();
        PlayerState bot = world.Add(1, new Vector2(-10f, 0f));
        world.Add(2, new Vector2(-10f, 3f)); // Geride kalan biri: yarış hemen bitmesin
        (GlobalThreat threat, FreezeWatchEffect effect) = Start(world);
        var threats = new List<GlobalThreat> { threat };

        Vector2 here = world.PositionOf(1);
        Assert.IsTrue(RefugeFinder.TryGetRefuge(threats, bot, here, out Vector2 goal));
        Assert.IsTrue(effect.Finish.IsAcross(goal), "Yeşilde çizginin ötesine koşar");

        WaitForRed(threat, effect, 0f);
        Assert.IsTrue(RefugeFinder.TryGetRefuge(threats, bot, here, out goal));
        Assert.AreEqual(here, goal, "Kırmızıda olduğu yerde durur");

        Vector2 across = effect.Finish.TargetFrom(here, 1f);
        world.Move(1, across);
        threat.Tick(0.01f);
        Assert.IsTrue(RefugeFinder.TryGetRefuge(threats, bot, across, out goal));
        Assert.AreEqual(across, goal, "Çizgiyi geçen orada kalır");
    }

    [Test]
    public void LateBots_KeepRunningIntoTheRed()
    {
        config.redLightBotLateChance = 1f;
        var world = new FakeWorld();
        PlayerState bot = world.Add(1, new Vector2(-10f, 0f));
        (GlobalThreat threat, FreezeWatchEffect effect) = Start(world);

        WaitForRed(threat, effect, 0f);
        Vector2 here = world.PositionOf(1);
        Assert.IsTrue(effect.TryGetGoal(bot, here, out Vector2 goal));
        Assert.AreNotEqual(here, goal, "Geç duran bot kırmızının ilk anında hâlâ koşar");

        threat.Tick(config.redLightBotLateSeconds + 0.01f);
        if (effect.Light == LightPhase.Red)
        {
            Assert.IsTrue(effect.TryGetGoal(bot, here, out goal));
            Assert.AreEqual(here, goal, "Sonra o da durur");
        }
    }

    // ---- Ağ ----

    [Test]
    public void StatusCodec_CarriesTheLightAndTheLine()
    {
        var status = new ThreatStatus
        {
            AlarmWordId = "kirmizi_isik", Light = (int)LightPhase.Red, FinishDirX = -1f, FinishDirY = 0f, FinishOffset = 13.5f,
        };
        Assert.IsTrue(ThreatStatusCodec.TryDecode(ThreatStatusCodec.Encode(status), out ThreatStatus back));
        Assert.AreEqual((int)LightPhase.Red, back.Light);
        Assert.AreEqual(-1f, back.FinishDirX, 0.001f);
        Assert.AreEqual(13.5f, back.FinishOffset, 0.001f);
    }

    [Test]
    public void StatusCodec_RejectsUnknownLight()
    {
        string text = ThreatStatusCodec.Encode(new ThreatStatus { AlarmWordId = "", Light = 9 });
        Assert.IsFalse(ThreatStatusCodec.TryDecode(text, out _));
    }

    // ---- Başarım ----

    [Test]
    public void StatueAchievement_UnlocksWhenSurvivingUnharmed()
    {
        AchievementCatalog catalog = AchievementCatalog.FromJson(Resources.Load<TextAsset>("Data/achievements").text);
        var book = new AchievementBook(catalog.Achievements);
        book.RecordThreatSurvived(1, RedLight, false);
        Assert.IsFalse(book.IsUnlocked("heykel"), "Can kaybeden alamaz");
        book.RecordThreatSurvived(2, RedLight, true);
        Assert.IsTrue(book.IsUnlocked("heykel"));
    }
}
