using System.Collections.Generic;
using System.Linq;
using UnityEngine;

/// <summary>
/// Labirent ("maze", ör. backrooms): uyarı bitince arena sarı duvarlı bir labirente döner (düzen sunucuda rastgele) ve
/// labirentin içinde çıkış kapıları (çözüm alanı, tür "exits") belirir. Süre ("stats.duration", yazmıyorsa
/// <see cref="GameConfig.mazeDefaultSeconds"/>) bitince kapıda olmayan her hayattaki oyuncu kelimenin "stats.damage" kadar
/// hasar alır, duvarlar kalkar. Kapılar oyunculardan uzak (tercihen çıkmaz) hücrelere konur; botlara yolu
/// <see cref="IPathHint"/> gösterir. Düz C# sınıfı, test edilebilir.
/// </summary>
public class MazeEffect : IThreatEffect, IPathHint
{
    readonly List<WallSegment> walls = new List<WallSegment>();
    ThreatContext context;
    float timeLeft;
    int damage;

    public bool IsFinished { get; private set; }

    /// <summary>Oyunculara (ışıklar titrerken) hazırlanacak süre verilir.</summary>
    public bool NeedsWarning => true;

    /// <summary>Kurulan labirent (etki başlamadıysa null).</summary>
    public MazeLayout Layout { get; private set; }

    /// <summary>Labirentin duvarları.</summary>
    public IReadOnlyList<WallSegment> Walls => walls;

    /// <summary>Süre sonunda kapıda olmadığı için hasar alan oyuncu sayısı.</summary>
    public int Affected { get; private set; }

    public bool IsGuiding => Layout != null && !IsFinished;

    public void Begin(ThreatContext context)
    {
        this.context = context;
        GameConfig config = context.Config;
        WordStats stats = context.Word?.stats;

        timeLeft = stats != null && stats.duration > 0f ? stats.duration : config.mazeDefaultSeconds;
        damage = stats != null ? Mathf.Max(1, Mathf.RoundToInt(stats.damage)) : 1;

        Layout = MazeLayout.Generate(context.Arena, config.mazeCellSize, config.mazeExtraOpenings, context.Random);
        walls.AddRange(Layout.BuildWalls(config.mazeWallThickness, timeLeft + config.mazeWallSpareSeconds, MazeStyle));
        if (context.Walls != null)
            foreach (WallSegment wall in walls) context.Walls.Add(wall);

        PlaceExits();
    }

    /// <summary>Labirent duvarlarının görünüş adı (<see cref="WallSegment.Style"/>; çizimi "wall_backrooms").</summary>
    public const string MazeStyle = "backrooms";

    void PlaceExits()
    {
        WordEntry word = context.Word;
        if (!ThreatSpec.HasZones(word)) return;

        GameConfig config = context.Config;
        int alive = context.World.Players.Count(p => p.IsAlive);
        int count = ThreatSpec.GetZoneCount(word, alive, config);
        int capacity = ThreatSpec.GetZoneCapacity(word, alive, config);

        foreach (Vector2Int cell in PickExitCells(count))
            context.Zones.Add(new SafeZone(word.counter.type, Layout.CenterOf(cell), config.safeZoneRadius, capacity, float.MaxValue));
    }

    /// <summary>
    /// Kapı hücreleri: önce çıkmazlar, oyunculara uzaklığa göre (en uzak önce, biraz rastgele); kapılar yan yana düşmez,
    /// merkezi engelli (ev, lav) hücre atlanır. Yetmezse diğer hücrelerden tamamlanır.
    /// </summary>
    List<Vector2Int> PickExitCells(int count)
    {
        var positions = new List<Vector2>();
        foreach (PlayerState player in context.World.Players)
            if (player.IsAlive && context.World.TryGetPosition(player.Id, out Vector2 at)) positions.Add(at);

        var candidates = new List<(Vector2Int cell, float score)>();
        for (int c = 0; c < Layout.Cols; c++)
            for (int r = 0; r < Layout.Rows; r++)
            {
                var cell = new Vector2Int(c, r);
                Vector2 center = Layout.CenterOf(cell);
                if (context.IsBlockedPoint != null && context.IsBlockedPoint(center)) continue;

                float nearest = float.MaxValue;
                foreach (Vector2 at in positions) nearest = Mathf.Min(nearest, (at - center).magnitude);
                if (positions.Count == 0) nearest = 0f;

                float score = nearest + (Layout.Openings(cell) == 1 ? context.Config.mazeDeadEndBonus : 0f)
                              + (float)context.Random.NextDouble() * context.Config.mazeExitJitter;
                candidates.Add((cell, score));
            }
        candidates.Sort((a, b) => b.score.CompareTo(a.score));

        var chosen = new List<Vector2Int>();
        foreach (var candidate in candidates)
        {
            if (chosen.Count >= count) break;
            if (chosen.Exists(other => Mathf.Abs(other.x - candidate.cell.x) + Mathf.Abs(other.y - candidate.cell.y) <= 1)) continue;
            chosen.Add(candidate.cell);
        }
        foreach (var candidate in candidates) // Yan yana kuralı yüzünden yetmediyse
        {
            if (chosen.Count >= count) break;
            if (!chosen.Contains(candidate.cell)) chosen.Add(candidate.cell);
        }
        return chosen;
    }

    public void Tick(float deltaSeconds)
    {
        if (IsFinished || context == null) return;

        timeLeft -= Mathf.Max(0f, deltaSeconds);
        if (timeLeft > 0f) return;

        foreach (PlayerState player in context.World.Players)
        {
            if (!player.IsAlive || context.Zones.IsProtected(player.Id)) continue; // Kapıdan çıkan kurtuldu
            player.TakeDamage(damage, context.Cause());
            Affected++;
        }

        foreach (WallSegment wall in walls) wall.Collapse(); // Labirent kalkar
        IsFinished = true;
    }

    public bool TryGetWaypoint(Vector2 from, Vector2 to, out Vector2 waypoint, out int steps)
    {
        waypoint = to;
        steps = 0;
        return IsGuiding && Layout.TryRoute(from, to, out waypoint, out steps);
    }
}
