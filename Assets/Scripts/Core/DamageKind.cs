/// <summary>
/// Hasarın türü: ölüm cümlesini, ölüm bildirimini ve itiş kredisini belirler. Ağda 1 bayt gider (bkz. <see cref="DamageCause.PackKind"/>);
/// sırası değişmesin, yenisi sona eklensin.
/// </summary>
public enum DamageKind : byte
{
    /// <summary>Nedeni bilinmiyor (eski yol, deneme).</summary>
    Unknown = 0,
    /// <summary>Yazılan kelimenin yaratığı (ejderha, zombi, bomba...).</summary>
    Creature = 1,
    /// <summary>Silah mermisi (tüfek, ok...).</summary>
    Bullet = 2,
    /// <summary>Yumruk/itiş (kendisi can götürmez; itiş kredisinde kullanılır).</summary>
    Shove = 3,
    /// <summary>Yakın dövüş silahı (kılıç, sopa).</summary>
    Melee = 4,
    /// <summary>Araç ezmesi.</summary>
    Vehicle = 5,
    /// <summary>Araç patlaması (binaya çarpma).</summary>
    Explosion = 6,
    /// <summary>Büyük tehdit (atom bombası, dalga, labirent, yer lav...).</summary>
    Threat = 7,
    /// <summary>Lava düşme.</summary>
    Lava = 8,
    /// <summary>Uçuruma düşme.</summary>
    Chasm = 9,
    /// <summary>Yanan zemin.</summary>
    Fire = 10,
    /// <summary>Hasar veren zemin (dondurucu su, bataklık kumu).</summary>
    Ground = 11,
    /// <summary>Kaktüs.</summary>
    Cactus = 12,
    /// <summary>Kırmızı ışıkta kıpırdama / yarışta sonuncu kalma.</summary>
    RedLight = 13,
    /// <summary>Kan kaybı: can çok azken (iki kol kopmuş) her saniye can azalır.</summary>
    Bleed = 14,
}
