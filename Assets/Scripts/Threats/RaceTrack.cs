using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Kırmızı ışık yarışının yatay koşu pisti: arenanın ortasında soldan sağa uzanan, <see cref="GameConfig.redLightTrackHeight"/>
/// yüksekliğinde bir şerit. Solda başlangıç çizgisi (oyuncular gerisine dizilir), sağda bitiş çizgisi (<see cref="FinishLine"/>).
/// Üst ve alt kenarında duvar vardır. Geometri yalnızca ayarlardan gelir; ağda istemci de aynı pisti kendisi kurar.
/// Düz C# sınıfı, test edilebilir.
/// </summary>
public class RaceTrack
{
    public ArenaBounds Arena { get; }

    /// <summary>Pistin yarı yüksekliği (pist y = -HalfHeight..+HalfHeight).</summary>
    public float HalfHeight { get; }

    /// <summary>Başlangıç çizgisinin x'i.</summary>
    public float StartX { get; }

    /// <summary>Bitiş çizgisi (sağa doğru).</summary>
    public FinishLine Finish { get; }

    RaceTrack(ArenaBounds arena, float halfHeight, float startX, FinishLine finish)
    {
        Arena = arena;
        HalfHeight = halfHeight;
        StartX = startX;
        Finish = finish;
    }

    /// <summary>Pisti ayarlardan kurar (pist arenaya sığacak kadar kısaltılır).</summary>
    public static RaceTrack Build(ArenaBounds arena, GameConfig config)
    {
        if (arena == null) throw new System.ArgumentNullException(nameof(arena));
        if (config == null) throw new System.ArgumentNullException(nameof(config));

        float halfX = arena.HalfSize.x;
        float halfHeight = Mathf.Clamp(config.redLightTrackHeight * 0.5f, 1f, arena.HalfSize.y);
        float finishOffset = Mathf.Max(0f, halfX - Mathf.Clamp(config.redLightFinishDepth, 0f, halfX));
        float startX = Mathf.Min(-halfX + Mathf.Max(1f, config.redLightStartInset), finishOffset - 1f);
        return new RaceTrack(arena, halfHeight, startX, new FinishLine(Vector2.right, finishOffset));
    }

    /// <summary>Nokta pistin içinde mi?</summary>
    public bool Contains(Vector2 point) => Mathf.Abs(point.y) <= HalfHeight && Mathf.Abs(point.x) <= Arena.HalfSize.x;

    /// <summary>
    /// Başlangıç yerleri: başlangıç çizgisinin gerisinde, pistin yüksekliğince sıralar hâlinde, gerektikçe geriye yeni sütun.
    /// Sütunlar arenanın sol kenarını geçecekse aralık daraltılır. <paramref name="count"/> kadar yer döner.
    /// </summary>
    public List<Vector2> StartSlots(int count, float spacing, float playerRadius)
    {
        var slots = new List<Vector2>();
        if (count <= 0) return slots;

        float gap = Mathf.Max(0.1f, spacing);
        float usable = Mathf.Max(0f, HalfHeight * 2f - Mathf.Max(gap, playerRadius * 2f + 0.2f));
        int rows = Mathf.Max(1, Mathf.FloorToInt(usable / gap) + 1);
        int columns = Mathf.CeilToInt(count / (float)rows);

        float firstX = StartX - gap * 0.5f;
        float room = firstX - (-Arena.HalfSize.x + playerRadius); // Sola doğru sığacak yer
        float columnGap = columns > 1 ? Mathf.Min(gap, room / (columns - 1)) : gap;
        float rowGap = rows > 1 ? usable / (rows - 1) : 0f;

        for (int i = 0; i < count; i++)
        {
            int column = i / rows, row = i % rows;
            float y = rows > 1 ? -usable * 0.5f + row * rowGap : 0f;
            slots.Add(new Vector2(firstX - column * columnGap, y));
        }
        return slots;
    }

    /// <summary>Pistin üst ve alt kenar duvarları (arenayı boydan boya).</summary>
    public List<WallSegment> BuildWalls(float thickness, float life)
    {
        float length = Arena.HalfSize.x * 2f;
        float offset = HalfHeight + thickness * 0.5f;
        return new List<WallSegment>
        {
            new WallSegment(new Vector2(0f, offset), Vector2.right, length, thickness, life) { Style = TrackStyle },
            new WallSegment(new Vector2(0f, -offset), Vector2.right, length, thickness, life) { Style = TrackStyle },
        };
    }

    /// <summary>Pist duvarlarının görünüş adı (<see cref="WallSegment.Style"/>; çizimi "wall_track", yoksa tuğla).</summary>
    public const string TrackStyle = "track";
}
