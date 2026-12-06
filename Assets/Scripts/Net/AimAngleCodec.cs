using UnityEngine;

/// <summary>
/// Nişan yönünü ağda 1 bayta sıkıştırır (256 adım, ~1,4 derece): diğer oyuncular karakterin ve kolunun fareye dönüşünü görsün diye.
/// Ateşin kendisi bu baytla değil, tam birim vektörle gider (host doğrular). Düz C# sınıfı, test edilebilir.
/// </summary>
public static class AimAngleCodec
{
    const float StepsPerTurn = 256f;

    public static byte Encode(Vector2 direction)
    {
        if (direction.sqrMagnitude < 0.0001f) return 64; // Yukarı
        float degrees = Mathf.Atan2(direction.y, direction.x) * Mathf.Rad2Deg;
        if (degrees < 0f) degrees += 360f;
        return (byte)(Mathf.RoundToInt(degrees / 360f * StepsPerTurn) % 256);
    }

    public static Vector2 Decode(byte value)
    {
        float radians = value / StepsPerTurn * 2f * Mathf.PI;
        return new Vector2(Mathf.Cos(radians), Mathf.Sin(radians));
    }

    /// <summary>
    /// İstemciden gelen nişan yönünü temizler: sayı değilse ya da çok kısaysa false; değilse birim vektöre çevirir.
    /// </summary>
    public static bool TrySanitize(Vector2 raw, out Vector2 direction)
    {
        direction = Vector2.up;
        if (float.IsNaN(raw.x) || float.IsNaN(raw.y) || float.IsInfinity(raw.x) || float.IsInfinity(raw.y)) return false;
        if (raw.sqrMagnitude < 0.0001f) return false;
        direction = raw.normalized;
        return true;
    }
}
