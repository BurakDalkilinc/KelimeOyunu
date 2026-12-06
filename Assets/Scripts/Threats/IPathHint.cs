using UnityEngine;

/// <summary>
/// Haritayı düz yürünemez hâle getiren bir tehdit etkisi (labirent) botlara yol gösterir: bir noktadan hedefe gitmek için
/// şimdi yönelinecek ara nokta ve kalan adım sayısı. <see cref="RefugeFinder"/> bunu kullanır.
/// </summary>
public interface IPathHint
{
    /// <summary>Şu an yol gösteriyor mu (etki sürüyor mu)?</summary>
    bool IsGuiding { get; }

    /// <summary>Hedefe giden yoldaki sıradaki nokta; yol yoksa false.</summary>
    bool TryGetWaypoint(Vector2 from, Vector2 to, out Vector2 waypoint, out int steps);
}
