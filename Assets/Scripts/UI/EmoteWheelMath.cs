using UnityEngine;

/// <summary>
/// Emote çarkının hesabı (düz, test edilebilir): fare çarkın ortasından hangi dilime doğru gitti? Dilim 0 tepede, saat yönünde
/// ilerler. Ortadaki boş alanda (<c>deadZone</c>) seçim yoktur (-1): çark bırakılınca bir şey olmaz.
/// </summary>
public static class EmoteWheelMath
{
    /// <summary>
    /// <paramref name="delta"/>: fareden çark ortasına göre ekran farkı (y aşağı doğru artı, IMGUI gibi). Dilim numarası ya da -1.
    /// </summary>
    public static int SectorAt(Vector2 delta, int count, float deadZone)
    {
        if (count <= 0 || delta.magnitude < deadZone) return -1;
        float angle = Mathf.Atan2(delta.x, -delta.y) * Mathf.Rad2Deg; // 0 = yukarı, saat yönünde artar
        if (angle < 0f) angle += 360f;
        float slice = 360f / count;
        return Mathf.FloorToInt((angle + slice * 0.5f) / slice) % count;
    }

    /// <summary>Dilimin ortasının çark ortasına göre yönü (ekran, y aşağı artı).</summary>
    public static Vector2 SectorDirection(int index, int count)
    {
        float angle = index * (360f / Mathf.Max(1, count)) * Mathf.Deg2Rad;
        return new Vector2(Mathf.Sin(angle), -Mathf.Cos(angle));
    }
}
