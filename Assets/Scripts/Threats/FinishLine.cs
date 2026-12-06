using UnityEngine;

/// <summary>
/// Kırmızı ışık oyununun bitiş çizgisi ("counter.type": "finish_line"): arenayı boydan boya kesen düz bir çizgi.
/// <see cref="Direction"/> yönünde, arena merkezinden <see cref="Offset"/> uzaklıkta durur; çizginin ötesine geçen yarışı bitirmiştir.
/// Pist (<see cref="RaceTrack"/>) çizgiyi sağ kenara koyar.
/// Düz C# sınıfı, test edilebilir.
/// </summary>
public readonly struct FinishLine
{
    /// <summary>Çizginin bulunduğu kenara doğru birim yön (sağ, sol, yukarı ya da aşağı).</summary>
    public Vector2 Direction { get; }

    /// <summary>Çizginin arena merkezinden <see cref="Direction"/> boyunca uzaklığı.</summary>
    public float Offset { get; }

    public FinishLine(Vector2 direction, float offset)
    {
        Direction = direction;
        Offset = offset;
    }

    /// <summary>Nokta çizgiyi geçti mi (çizginin üstü de sayılır)?</summary>
    public bool IsAcross(Vector2 point) => Vector2.Dot(point, Direction) >= Offset;

    /// <summary>Noktanın çizgiye kalan uzaklığı (geçtiyse 0).</summary>
    public float DistanceTo(Vector2 point) => Mathf.Max(0f, Offset - Vector2.Dot(point, Direction));

    /// <summary>Noktadan çizgiye dik olarak gidilince, çizginin <paramref name="beyond"/> birim ötesindeki nokta.</summary>
    public Vector2 TargetFrom(Vector2 point, float beyond)
    {
        return point + Direction * (Offset + beyond - Vector2.Dot(point, Direction));
    }
}
