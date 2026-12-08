/// <summary>
/// Ayarlardaki "Grafik kalitesi": Düşük (ışık, post-processing ve gölge kapalı, parçacık az = eski düz görünüm),
/// Orta (sınırlı ışık, bloom yok), Yüksek (hepsi). Yalnızca görüntüyü değiştirir; oyun mantığı aynıdır.
/// </summary>
public enum GraphicsQuality
{
    Low = 0,
    Medium = 1,
    High = 2,
}
