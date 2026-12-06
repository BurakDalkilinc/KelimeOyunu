using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Arenayı hücrelere bölen labirent (backrooms): hangi hücreler arasında geçit olduğu, duvar parçalarına dönüşümü ve
/// botlar için ızgara üzerinde en kısa yol (genişlik öncelikli arama). Düzen sunucuda rastgele kurulur; duvarlar ağa
/// <see cref="WallSnapshot"/> ile gider. Düz C# sınıfı, test edilebilir.
/// </summary>
public class MazeLayout
{
    // Doğu (c → c+1) ve kuzey (r → r+1) geçitleri; [c, r].
    readonly bool[,] openEast;
    readonly bool[,] openNorth;

    public int Cols { get; }
    public int Rows { get; }

    /// <summary>Bir hücrenin boyu (birim).</summary>
    public Vector2 CellSize { get; }

    /// <summary>Labirentin sol alt köşesi.</summary>
    public Vector2 Min { get; }

    MazeLayout(int cols, int rows, Vector2 min, Vector2 cellSize)
    {
        Cols = cols;
        Rows = rows;
        Min = min;
        CellSize = cellSize;
        openEast = new bool[cols, rows];
        openNorth = new bool[cols, rows];
    }

    /// <summary>
    /// Arenayı yaklaşık <paramref name="cellSize"/> boyunda hücrelere böler ve rastgele bir labirent kazar (her hücreye
    /// ulaşılır); sonra iç duvarların <paramref name="extraOpenings"/> oranını da açar ki tek yol olmasın, kalabalık sıkışmasın.
    /// </summary>
    public static MazeLayout Generate(ArenaBounds arena, float cellSize, float extraOpenings, System.Random random)
    {
        if (arena == null) throw new System.ArgumentNullException(nameof(arena));
        if (random == null) throw new System.ArgumentNullException(nameof(random));

        Vector2 size = arena.HalfSize * 2f;
        float wanted = Mathf.Max(1f, cellSize);
        int cols = Mathf.Max(2, Mathf.FloorToInt(size.x / wanted));
        int rows = Mathf.Max(2, Mathf.FloorToInt(size.y / wanted));
        var maze = new MazeLayout(cols, rows, -arena.HalfSize, new Vector2(size.x / cols, size.y / rows));

        maze.Carve(random);
        maze.OpenExtra(Mathf.Clamp01(extraOpenings), random);
        return maze;
    }

    /// <summary>Derinlik öncelikli kazı (yığınla): her hücreye tam bir yol açar.</summary>
    void Carve(System.Random random)
    {
        var visited = new bool[Cols, Rows];
        var stack = new Stack<Vector2Int>();
        var start = new Vector2Int(random.Next(Cols), random.Next(Rows));
        visited[start.x, start.y] = true;
        stack.Push(start);

        var options = new List<Vector2Int>(4);
        while (stack.Count > 0)
        {
            Vector2Int cell = stack.Peek();
            options.Clear();
            foreach (Vector2Int step in Steps)
            {
                Vector2Int next = cell + step;
                if (Inside(next) && !visited[next.x, next.y]) options.Add(next);
            }

            if (options.Count == 0)
            {
                stack.Pop();
                continue;
            }

            Vector2Int chosen = options[random.Next(options.Count)];
            SetOpen(cell, chosen, true);
            visited[chosen.x, chosen.y] = true;
            stack.Push(chosen);
        }
    }

    void OpenExtra(float ratio, System.Random random)
    {
        if (ratio <= 0f) return;
        for (int c = 0; c < Cols; c++)
            for (int r = 0; r < Rows; r++)
            {
                if (c + 1 < Cols && !openEast[c, r] && random.NextDouble() < ratio) openEast[c, r] = true;
                if (r + 1 < Rows && !openNorth[c, r] && random.NextDouble() < ratio) openNorth[c, r] = true;
            }
    }

    static readonly Vector2Int[] Steps = { Vector2Int.right, Vector2Int.left, Vector2Int.up, Vector2Int.down };

    public bool Inside(Vector2Int cell) => cell.x >= 0 && cell.y >= 0 && cell.x < Cols && cell.y < Rows;

    /// <summary>Komşu iki hücre arasında geçit var mı? Komşu değillerse false.</summary>
    public bool IsOpen(Vector2Int a, Vector2Int b)
    {
        if (!Inside(a) || !Inside(b)) return false;
        Vector2Int d = b - a;
        if (d == Vector2Int.right) return openEast[a.x, a.y];
        if (d == Vector2Int.left) return openEast[b.x, b.y];
        if (d == Vector2Int.up) return openNorth[a.x, a.y];
        if (d == Vector2Int.down) return openNorth[b.x, b.y];
        return false;
    }

    void SetOpen(Vector2Int a, Vector2Int b, bool open)
    {
        Vector2Int d = b - a;
        if (d == Vector2Int.right) openEast[a.x, a.y] = open;
        else if (d == Vector2Int.left) openEast[b.x, b.y] = open;
        else if (d == Vector2Int.up) openNorth[a.x, a.y] = open;
        else if (d == Vector2Int.down) openNorth[b.x, b.y] = open;
    }

    /// <summary>Hücrenin kaç geçidi var (1 = çıkmaz).</summary>
    public int Openings(Vector2Int cell)
    {
        int count = 0;
        foreach (Vector2Int step in Steps)
            if (IsOpen(cell, cell + step)) count++;
        return count;
    }

    /// <summary>Noktanın bulunduğu hücre (dışarıdaysa en yakın kenar hücresi).</summary>
    public Vector2Int CellOf(Vector2 point)
    {
        Vector2 local = point - Min;
        int c = Mathf.Clamp(Mathf.FloorToInt(local.x / CellSize.x), 0, Cols - 1);
        int r = Mathf.Clamp(Mathf.FloorToInt(local.y / CellSize.y), 0, Rows - 1);
        return new Vector2Int(c, r);
    }

    public Vector2 CenterOf(Vector2Int cell)
    {
        return Min + new Vector2((cell.x + 0.5f) * CellSize.x, (cell.y + 0.5f) * CellSize.y);
    }

    /// <summary>
    /// İç duvarları (kapalı her kenar bir parça) kurar; arenanın dış kenarı zaten sınırdır. Parçalar köşelerde birleşsin
    /// diye kalınlık kadar uzatılır.
    /// </summary>
    public List<WallSegment> BuildWalls(float thickness, float life, string style)
    {
        var walls = new List<WallSegment>();
        for (int c = 0; c < Cols; c++)
            for (int r = 0; r < Rows; r++)
            {
                Vector2 center = CenterOf(new Vector2Int(c, r));
                if (c + 1 < Cols && !openEast[c, r])
                    walls.Add(new WallSegment(center + new Vector2(CellSize.x * 0.5f, 0f), Vector2.up, CellSize.y + thickness, thickness, life) { Style = style });
                if (r + 1 < Rows && !openNorth[c, r])
                    walls.Add(new WallSegment(center + new Vector2(0f, CellSize.y * 0.5f), Vector2.right, CellSize.x + thickness, thickness, life) { Style = style });
            }
        return walls;
    }

    /// <summary>
    /// <paramref name="from"/> noktasından <paramref name="to"/> noktasına labirentte gitmek için şimdi yönelinecek nokta ve
    /// aradaki hücre adımı. Aynı hücredeyse doğrudan hedef. Yol yoksa false.
    /// </summary>
    public bool TryRoute(Vector2 from, Vector2 to, out Vector2 waypoint, out int steps)
    {
        Vector2Int start = CellOf(from);
        Vector2Int goal = CellOf(to);
        waypoint = to;
        steps = 0;
        if (start == goal) return true;

        // Hedeften geriye arama: her hücre hedefe giden ilk adımını bilir.
        var distance = new int[Cols, Rows];
        for (int c = 0; c < Cols; c++)
            for (int r = 0; r < Rows; r++) distance[c, r] = -1;

        var queue = new Queue<Vector2Int>();
        distance[goal.x, goal.y] = 0;
        queue.Enqueue(goal);
        while (queue.Count > 0)
        {
            Vector2Int cell = queue.Dequeue();
            if (cell == start) break;
            foreach (Vector2Int step in Steps)
            {
                Vector2Int next = cell + step;
                if (!IsOpen(cell, next) || distance[next.x, next.y] >= 0) continue;
                distance[next.x, next.y] = distance[cell.x, cell.y] + 1;
                queue.Enqueue(next);
            }
        }

        if (distance[start.x, start.y] < 0) return false;
        steps = distance[start.x, start.y];

        foreach (Vector2Int step in Steps)
        {
            Vector2Int next = start + step;
            if (IsOpen(start, next) && distance[next.x, next.y] == steps - 1)
            {
                waypoint = next == goal ? to : CenterOf(next);
                return true;
            }
        }
        return false;
    }
}
