using System;

/// <summary>
/// Global tehdidin haritada çıkardığı çözüm (words.json içindeki "counter").
/// Örnek: atom bombası → "shelter" (sınırlı kapasiteli sığınak).
/// </summary>
[Serializable]
public class WordCounter
{
    /// <summary>Çözüm türü: shelter, tower, cave, shadows, houses, weapons, furniture (yer lav: masa/kanepe/sandalye).</summary>
    public string type;
    /// <summary>Kaç tane çözüm nesnesi çıkar.</summary>
    public int count;
    /// <summary>Her birinin alabileceği oyuncu sayısı.</summary>
    public int capacityPerItem;
    /// <summary>Kapasite, hayattaki oyuncuların bu oranı kadardır (sığınak için).</summary>
    public float capacityRatio;
    /// <summary>"weapons": yere düşen silah sayısı, hayattaki oyuncuların bu oranı kadardır (yazmıyorsa GameConfig'teki oran).</summary>
    public float countRatio;
    /// <summary>"weapons": yere düşen silahın kelime kimliği (words.json'daki bir "weapon" etiketli kelime, ör. "tabanca").</summary>
    public string weapon;
    /// <summary>
    /// Ek olarak haritaya paraşütle silah kutuları iner mi? (Sığınağı olmayan yağmurlar ve vurulabilen tek yaratıklı tehditler.)
    /// Kutu yeni bir çözüm türü değildir; asıl çözüm (gölgeler, mağara) yerinde kalır. Bkz. <see cref="WeaponCrateRules"/>.
    /// </summary>
    public bool crates;
}
