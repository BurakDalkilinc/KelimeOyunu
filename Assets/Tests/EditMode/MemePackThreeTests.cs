using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;
using Random = System.Random;

/// <summary>
/// Meme paketi parti 3 testleri: backrooms ("maze" etiketi, "exits" çözümü): 5 sn uyarıdan sonra harita labirente döner,
/// labirentte çıkış kapıları çıkar, süre sonunda kapıda olmayan can kaybeder; botlara ızgarada yol gösterilir.
/// </summary>
public class MemePackThreeTests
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
        config = ScriptableObject.CreateInstance<GameConfig>();
        arena = new ArenaBounds(config.arenaSize);
    }

    [TearDown]
    public void TearDown()
    {
        if (config != null) Object.DestroyImmediate(config);
    }

    WordEntry Backrooms => words.FindById("backrooms");

    // ---- Kelime verisi ----

    [Test]
    public void Word_IsGlobalMaze_WithExits()
    {
        WordEntry word = Backrooms;
        Assert.IsNotNull(word);
        Assert.AreEqual(WordEntry.ScopeGlobal, word.scope);
        Assert.IsTrue(word.HasTag("maze"));
        Assert.AreEqual(ThreatSpec.ExitsType, word.counter.type);
        Assert.IsTrue(ThreatSpec.HasZones(word), "Çıkış kapısı bir çözüm alanıdır");
        Assert.IsTrue(ThreatSpec.ZonesComeWithEffect(word));
        Assert.AreEqual(5f, ThreatSpec.GetWarningSeconds(word, config), 0.001f);

        List<IThreatEffect> effects = TagRegistry.CreateThreatEffects(word);
        Assert.AreEqual(1, effects.Count);
        Assert.IsInstanceOf<MazeEffect>(effects[0]);
    }

    [TestCase("backrooms", "backrooms")]
    [TestCase("arka odalar", "backrooms")]
    [TestCase("sarı odalar", "backrooms")]
    [TestCase("level 0", "backrooms")]
    public void Aliases_FindTheWord(string written, string id)
    {
        WordLookupResult result = words.Lookup(written);
        Assert.IsNotNull(result.Entry, written);
        Assert.AreEqual(id, result.Entry.id);
    }

    // ---- Labirent ----

    [Test]
    public void Maze_ReachesEveryCell()
    {
        MazeLayout maze = MazeLayout.Generate(arena, config.mazeCellSize, 0f, new Random(7));
        Assert.GreaterOrEqual(maze.Cols, 2);
        Assert.GreaterOrEqual(maze.Rows, 2);

        var origin = maze.CenterOf(Vector2Int.zero);
        for (int c = 0; c < maze.Cols; c++)
            for (int r = 0; r < maze.Rows; r++)
                Assert.IsTrue(maze.TryRoute(origin, maze.CenterOf(new Vector2Int(c, r)), out _, out _), c + "," + r);
    }

    [Test]
    public void Maze_IsAPerfectTree_WithoutExtraOpenings()
    {
        MazeLayout maze = MazeLayout.Generate(arena, config.mazeCellSize, 0f, new Random(3));
        int cells = maze.Cols * maze.Rows;
        int internalEdges = (maze.Cols - 1) * maze.Rows + maze.Cols * (maze.Rows - 1);

        List<WallSegment> walls = maze.BuildWalls(0.4f, 10f, MazeEffect.MazeStyle);
        Assert.AreEqual(internalEdges - (cells - 1), walls.Count, "Ağaç: hücre-1 geçit açık, gerisi duvar");
        foreach (WallSegment wall in walls) Assert.AreEqual("backrooms", wall.Style);
    }

    [Test]
    public void Maze_SameSeed_SameLayout()
    {
        List<WallSegment> a = MazeLayout.Generate(arena, config.mazeCellSize, 0.12f, new Random(11)).BuildWalls(0.4f, 10f, "");
        List<WallSegment> b = MazeLayout.Generate(arena, config.mazeCellSize, 0.12f, new Random(11)).BuildWalls(0.4f, 10f, "");
        Assert.AreEqual(a.Count, b.Count);
        for (int i = 0; i < a.Count; i++) Assert.AreEqual(a[i].Center, b[i].Center);
    }

    [Test]
    public void Route_StepsThroughOpenings_AndWaypointIsNeighbour()
    {
        MazeLayout maze = MazeLayout.Generate(arena, config.mazeCellSize, 0f, new Random(5));
        Vector2 from = maze.CenterOf(Vector2Int.zero);
        Vector2 to = maze.CenterOf(new Vector2Int(maze.Cols - 1, maze.Rows - 1));

        Assert.IsTrue(maze.TryRoute(from, to, out Vector2 waypoint, out int steps));
        Assert.GreaterOrEqual(steps, maze.Cols - 1 + maze.Rows - 1, "Manhattan uzaklığından kısa olamaz");

        Vector2Int next = maze.CellOf(waypoint);
        Assert.AreEqual(1, Mathf.Abs(next.x) + Mathf.Abs(next.y), "Sıradaki nokta komşu hücre");
        Assert.IsTrue(maze.IsOpen(Vector2Int.zero, next), "Geçitten geçer");

        // Yürüyerek hedefe varılır.
        Vector2 at = from;
        for (int i = 0; i < steps; i++)
        {
            Assert.IsTrue(maze.TryRoute(at, to, out at, out _));
        }
        Assert.AreEqual(maze.CellOf(to), maze.CellOf(at));

        Assert.IsTrue(maze.TryRoute(to, to + Vector2.one * 0.2f, out Vector2 same, out int zero));
        Assert.AreEqual(0, zero, "Aynı hücrede doğrudan gider");
    }

    // ---- Tehdit akışı ----

    GlobalThreat Start(FakeWorld world, WallField walls, int seed = 1)
    {
        return new GlobalThreat(Backrooms, null, config, arena, world, new Random(seed), walls: walls);
    }

    [Test]
    public void Warning_HasNoMazeYet_ThenMazeAndExitsAppear()
    {
        var world = new FakeWorld();
        for (int i = 1; i <= 20; i++) world.Add(i, new Vector2(-15f + i * 1.4f, (i % 3) - 1f));
        var walls = new WallField();

        GlobalThreat threat = Start(world, walls);
        Assert.AreEqual(ThreatPhase.Warning, threat.Phase);
        Assert.AreEqual(0, threat.Zones.Zones.Count, "Kapılar uyarıda çıkmaz");
        Assert.AreEqual(0, walls.Walls.Count);

        threat.Tick(5.1f);
        Assert.AreEqual(ThreatPhase.Active, threat.Phase);
        Assert.Greater(walls.Walls.Count, 10, "Labirent kuruldu");
        Assert.AreEqual(3, threat.Zones.Zones.Count, "3 çıkış kapısı");
        foreach (SafeZone zone in threat.Zones.Zones)
        {
            Assert.AreEqual(ThreatSpec.ExitsType, zone.Type);
            Assert.AreEqual(4, zone.Capacity, "20 oyuncuda kapı başı 4 (herkese yetmez)");
        }
        Assert.IsNotNull(threat.PathHint, "Labirent sürerken botlara yol gösterilir");
    }

    [Test]
    public void ExitsAreNotNextToEachOther()
    {
        var world = new FakeWorld();
        world.Add(1, Vector2.zero);
        GlobalThreat threat = Start(world, new WallField(), 4);
        threat.Tick(5.1f);

        var effect = (MazeEffect)threat.Effects[0];
        List<SafeZone> zones = new List<SafeZone>(threat.Zones.Zones);
        for (int i = 0; i < zones.Count; i++)
            for (int j = i + 1; j < zones.Count; j++)
            {
                Vector2Int a = effect.Layout.CellOf(zones[i].Position), b = effect.Layout.CellOf(zones[j].Position);
                Assert.Greater(Mathf.Abs(a.x - b.x) + Mathf.Abs(a.y - b.y), 1);
            }
    }

    [Test]
    public void AtTheEnd_OnlyThoseOutsideExitsLoseALife_AndWallsFall()
    {
        var world = new FakeWorld();
        PlayerState lost = world.Add(1, Vector2.zero, health: 100);
        PlayerState saved = world.Add(2, new Vector2(3f, 3f), health: 100);
        var walls = new WallField();

        GlobalThreat threat = Start(world, walls, 2);
        threat.Tick(5.1f);
        world.Move(saved.Id, threat.Zones.Zones[0].Position);
        world.Move(lost.Id, FarFrom(threat.Zones.Zones));

        threat.Tick(10f);
        Assert.AreEqual(100, lost.Health.Current, "Süre bitmeden hasar yok");

        threat.Tick(5.5f);
        Assert.AreEqual(75, lost.Health.Current, "Kapıda olmayan 25 can kaybeder");
        Assert.AreEqual(100, saved.Health.Current, "Kapıdaki kurtulur");
        Assert.AreEqual(1, ((MazeEffect)threat.Effects[0]).Affected);
        Assert.IsTrue(threat.EffectsFinished);
        Assert.IsNull(threat.PathHint);

        walls.Tick(0.01f);
        Assert.AreEqual(0, walls.Walls.Count, "Labirent kalktı");
    }

    Vector2 FarFrom(IReadOnlyList<SafeZone> zones)
    {
        Vector2 best = Vector2.zero;
        float bestDistance = -1f;
        foreach (Vector2 corner in new[] { new Vector2(-15f, -8f), new Vector2(15f, -8f), new Vector2(-15f, 8f), new Vector2(15f, 8f), Vector2.zero })
        {
            float nearest = float.MaxValue;
            foreach (SafeZone zone in zones) nearest = Mathf.Min(nearest, (zone.Position - corner).magnitude);
            if (nearest > bestDistance) { bestDistance = nearest; best = corner; }
        }
        return best;
    }

    [Test]
    public void Bots_FollowTheMaze_ToAFreeExit()
    {
        var world = new FakeWorld();
        PlayerState bot = world.Add(1, Vector2.zero);
        GlobalThreat threat = Start(world, new WallField(), 6);
        threat.Tick(5.1f);
        var threats = new List<GlobalThreat> { threat };
        MazeLayout maze = ((MazeEffect)threat.Effects[0]).Layout;

        Vector2 at = world.TryGetPosition(bot.Id, out Vector2 p) ? p : Vector2.zero;
        Assert.IsTrue(RefugeFinder.TryGetRefuge(threats, bot, at, out Vector2 point));
        Vector2Int here = maze.CellOf(at), next = maze.CellOf(point);
        Assert.IsTrue(here == next || maze.IsOpen(here, next), "Yön duvardan geçmez");

        // Adım adım yürüyen bot bir kapıya varır.
        for (int i = 0; i < 200 && !threat.Zones.IsProtected(bot.Id); i++)
        {
            Assert.IsTrue(RefugeFinder.TryGetRefuge(threats, bot, at, out point));
            at = point;
            world.Move(bot.Id, at);
            threat.Tick(0.01f);
        }
        Assert.IsTrue(threat.Zones.IsProtected(bot.Id), "Bot kapıyı buldu");
    }

    [Test]
    public void WallSnapshot_CarriesMazeStyle()
    {
        var walls = new List<WallSnapshot> { new WallSnapshot { Id = 3, DirX = 1f, Length = 3f, Thickness = 0.4f, LifeRatio = 1f, Style = MazeEffect.MazeStyle } };
        Assert.IsTrue(WallSnapshotCodec.TryDecode(WallSnapshotCodec.Encode(walls), out List<WallSnapshot> back));
        Assert.AreEqual("backrooms", back[0].Style);
    }
}
