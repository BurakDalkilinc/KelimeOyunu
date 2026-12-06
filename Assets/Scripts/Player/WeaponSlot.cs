/// <summary>
/// Envanterdeki bir silah: kelimesi, şarjördeki ve yedekteki mermi. Yakın dövüş silahının mermisi yoktur (sınırsız savurur).
/// Kutudan çıkan silah (<see cref="Crate"/>) yedeksizdir ve tehdit bitince ya da mermisi bitince kaybolur. Düz veri.
/// </summary>
public class WeaponSlot
{
    public WordEntry Word;

    /// <summary>Şarjördeki mermi.</summary>
    public int Magazine;

    /// <summary>Yedekteki mermi (doldurunca şarjöre geçer).</summary>
    public int Reserve;

    /// <summary>Şarjörün alabileceği en çok mermi.</summary>
    public int MagazineSize;

    /// <summary>Yedeğin alabileceği en çok mermi (mermi kutusu bunun üstüne çıkarmaz).</summary>
    public int ReserveCap;

    /// <summary>Doldurma süresi (sn).</summary>
    public float ReloadSeconds;

    /// <summary>Kutudan çıktıysa kutuyu düşüren tehdit; normal silahta null.</summary>
    public object Crate;

    /// <summary>Kutu silahının elde kalacağı en uzun süre (sn); normal silahta kullanılmaz (silah süreyle yok olmaz).</summary>
    public float CrateTimeLeft;

    /// <summary>Yakın dövüş silahı mı (mermisiz, sınırsız)?</summary>
    public bool IsMelee => MeleeRules.IsMelee(Word);

    public bool IsCrate => Crate != null;

    /// <summary>Toplam mermi (şarjör + yedek).</summary>
    public int TotalAmmo => Magazine + Reserve;

    /// <summary>Kullanılabilir mi? (Yakın dövüş hep; menzilli silahta mermi kaldıysa.)</summary>
    public bool IsUsable => Word != null && (IsMelee || TotalAmmo > 0);

    /// <summary>Doldurulabilir mi? (Şarjör dolu değil ve yedek var.)</summary>
    public bool CanReload => !IsMelee && Magazine < MagazineSize && Reserve > 0;

    /// <summary>Mermi kutusundan mermi alabilir mi? (Menzilli, kutu silahı değil, yedeği dolu değil.)</summary>
    public bool CanTakeAmmo => Word != null && !IsMelee && !IsCrate && Reserve < ReserveCap;
}
