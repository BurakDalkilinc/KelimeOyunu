using UnityEngine;

/// <summary>
/// Normal map'li "güneş" ışığının hesabı (düz C#, test edilebilir). 2D ışıkta yönlü ışık olmadığı için güneş, kameradan uzakta ve
/// yüksekte duran büyük bir nokta ışıktır. Düz (kameraya bakan) bir yüzey ona eğik baktığından ışığın yalnızca bir kısmını alır;
/// parlaklık buna göre büyütülür ki düz zemin eskisi kadar aydınlık kalsın.
/// </summary>
public static class SunMath
{
    /// <summary>Güneşin kameraya göre yeri: gölgelerin uzandığı yönün tersinde, <paramref name="distance"/> birim uzakta.</summary>
    public static Vector2 Offset(Vector2 shadowDirection, float distance)
    {
        Vector2 toward = shadowDirection.sqrMagnitude > 0.0001f ? -shadowDirection.normalized : Vector2.up;
        return toward * Mathf.Max(0f, distance);
    }

    /// <summary>
    /// Işığın güneşe verilecek payı: istenen <paramref name="sunShare"/>, ama gölgedeki yüz (güneşten hiç almayan) düz zeminin en az
    /// <paramref name="minBrightness"/> katı aydınlık kalacak kadar kısılır (okunabilirlik alt sınırı).
    /// </summary>
    public static float Share(float sunShare, float minBrightness) =>
        Mathf.Clamp(sunShare, 0f, 1f - Mathf.Clamp01(minBrightness));

    /// <summary>Düz yüzeyin aldığı pay (ışığa bakış kosinüsü): yükseklik / ışığa uzaklık.</summary>
    public static float FlatFactor(float distance, float height)
    {
        float h = Mathf.Max(0.01f, height);
        return h / Mathf.Sqrt(distance * distance + h * h);
    }

    /// <summary>Düz yüzeye <paramref name="flatIntensity"/> düşmesi için güneşin parlaklığı.</summary>
    public static float IntensityForFlat(float flatIntensity, float distance, float height) =>
        Mathf.Max(0f, flatIntensity) / FlatFactor(distance, height);

    /// <summary>
    /// Normali <paramref name="normal"/> olan yüzeyin güneşten aldığı pay (0..1): güneşe bakan yan aydınlanır, arkası 0.
    /// Yüzey kameranın ortasında kabul edilir.
    /// </summary>
    public static float Facing(Vector3 normal, Vector2 shadowDirection, float distance, float height)
    {
        Vector2 offset = Offset(shadowDirection, distance);
        Vector3 toSun = new Vector3(offset.x, offset.y, Mathf.Max(0.01f, height)).normalized;
        return Mathf.Max(0f, Vector3.Dot(normal.normalized, toSun));
    }
}
