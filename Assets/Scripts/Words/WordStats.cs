using System;

/// <summary>
/// Bir kelimenin sayısal değerleri (words.json içindeki "stats").
/// Her kelime hepsini kullanmaz; yazılmayan alanlar 0 kalır.
/// </summary>
[Serializable]
public class WordStats
{
    public float damage;
    public float speed;
    public float duration;
    public float radius;

    /// <summary>Kaç birim doğar (arı sayısı, meteor sayısı...).</summary>
    public int count;
    /// <summary>Yavaşlatma süresi (sn).</summary>
    public float slowSeconds;
    /// <summary>Etki başlamadan önce uyarı süresi (sn).</summary>
    public float warningSeconds;
    public float pullForce;
    /// <summary>Kalkanın engelleyeceği hasar sayısı.</summary>
    public int blocks;
    /// <summary>İyileştirilen can.</summary>
    public int heal;
    /// <summary>Duvar uzunluğu (birim).</summary>
    public float length;
    /// <summary>Boss'un canı (kaç vuruşta ölür).</summary>
    public int hp;
    /// <summary>Silah: her merminin nişan yönünden en çok kaç derece saptığı (0 ise GameConfig varsayılanı).</summary>
    public float spread;
    /// <summary>Silah: atanı atış yönünün tersine ne kadar ittiği (birim; 0 ise GameConfig varsayılanı).</summary>
    public float recoil;
    /// <summary>Silah: iki atış arası en kısa süre (sn; 0 ise GameConfig varsayılanı).</summary>
    public float fireInterval;
    /// <summary>Menzilli silah: şarjör büyüklüğü (0 ise "count").</summary>
    public int magazine;
    /// <summary>Menzilli silah: ilk verilişteki yedek mermi; mermi kutusu yedeği en çok bunun <see cref="GameConfig.ammoReserveCapFactor"/> katına çıkarır.</summary>
    public int reserve;
    /// <summary>Menzilli silah: doldurma süresi (sn; 0 ise GameConfig varsayılanı).</summary>
    public float reloadSeconds;
}
