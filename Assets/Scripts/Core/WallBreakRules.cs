using UnityEngine;

/// <summary>
/// İtişle duvar kırma: Boşluk'a basan oyuncunun önündeki (itiş menzili + oyuncu yarıçapı içinde, itiş açısında) kırılabilir
/// duvarlar (bober kütükleri) bir darbe alır; hakkı biten duvar kalkar. Tek kişilik sahne ve ağ maçı aynı kuralı kullanır.
/// Düz C# sınıfı, test edilebilir.
/// </summary>
public static class WallBreakRules
{
    /// <summary>
    /// Önündeki kırılabilir duvar sayısı. <paramref name="apply"/> true ise her birine bir darbe vurur.
    /// </summary>
    public static int HitWalls(WallField walls, Vector2 from, Vector2 facing, GameConfig config, bool apply)
    {
        if (walls == null || config == null) return 0;

        Vector2 forward = facing.sqrMagnitude > 0.0001f ? facing.normalized : Vector2.up;
        float reach = config.shoveRange + config.playerRadius;
        float cosLimit = Mathf.Cos(config.shoveHalfAngleDegrees * Mathf.Deg2Rad);

        int count = 0;
        foreach (WallSegment wall in walls.Walls)
        {
            if (!wall.IsBreakable) continue;

            float distance = wall.DistanceTo(from, out Vector2 closest);
            if (distance > reach) continue;
            if (distance > 0.001f && Vector2.Dot(forward, (closest - from) / distance) < cosLimit) continue;

            count++;
            if (apply) wall.TakeHit();
        }
        return count;
    }
}
