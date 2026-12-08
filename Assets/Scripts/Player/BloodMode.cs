/// <summary>
/// Ayarlardaki "Kan ve yaralar": Tam (kan, açık yara, çizgi film tarzı organlar), Çizgi film (kan yerine yıldız ve yama, organ yok,
/// yırtık kumaş), Kapalı (kan ve yara yok; yalnızca topallama ve kararmış renk, ne kadar yaralı olduğun yine anlaşılsın).
/// Yalnızca görüntüyü değiştirir; oyun mantığı ve hasar aynıdır.
/// </summary>
public enum BloodMode
{
    Full = 0,
    Cartoon = 1,
    Off = 2,
}
