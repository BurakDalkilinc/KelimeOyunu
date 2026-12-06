/// <summary>Oyuncunun elinden kapılabilen eşyanın türü.</summary>
public enum CarriedItemKind
{
    Weapon,
    Shield,
    Vehicle,
    /// <summary>Yerdeki mermi kutusu: eldeki (olmazsa ilk uygun) menzilli silahın yedeğine mermi ekler.</summary>
    Ammo,
}

/// <summary>
/// Bir oyuncunun elinden kapılan eşya (simitçi martı: silah, kalkan ya da araç). Kalan atışı/hakkı/süresi saklanır;
/// martı vurulunca yere düşer ve kim kaparsa aynı hâliyle onun olur. Elenen oyuncunun silahları ve yerdeki mermi kutusu da bu sınıfla taşınır. Düz C# sınıfı, test edilebilir.
/// </summary>
public class CarriedItem
{
    /// <summary>Ağda kalkanın kelime kimliği yerine giden ad (kalkanın kelimesi saklanmaz).</summary>
    public const string ShieldId = "shield";

    /// <summary>Ağda mermi kutusunun kimliği.</summary>
    public const string AmmoId = "ammo";

    public CarriedItemKind Kind { get; }

    /// <summary>Silahın ya da aracın kelimesi; kalkanda null.</summary>
    public WordEntry Word { get; }

    public int Shots { get; }
    public int Charges { get; }
    public float Seconds { get; }

    /// <summary>Kutudan çıkan silahın kaynağı (tehdit); normal eşyada null. Yere düşüp başkasına geçse de kutu silahı kalır.</summary>
    public object Crate { get; }

    /// <summary>Silahta envanter yuvası (şarjör, yedek, doldurma süresiyle); başka eşyada null.</summary>
    public WeaponSlot Slot { get; }

    /// <summary>Silah eşyası: yuvayı olduğu gibi taşır (kim kaparsa mermisiyle onun olur).</summary>
    public CarriedItem(WeaponSlot slot) : this(CarriedItemKind.Weapon, slot?.Word, slot != null ? slot.Magazine : 0, slot != null ? slot.Reserve : 0,
        slot != null ? slot.CrateTimeLeft : 0f, slot?.Crate)
    {
        Slot = slot;
    }

    /// <summary>Mermi kutusu: <paramref name="magazines"/> şarjörlük mermi verir.</summary>
    public static CarriedItem AmmoBox(int magazines) => new CarriedItem(CarriedItemKind.Ammo, null, 0, magazines, 0f);

    public CarriedItem(CarriedItemKind kind, WordEntry word, int shots, int charges, float seconds, object crate = null)
    {
        Kind = kind;
        Word = word;
        Shots = shots;
        Charges = charges;
        Seconds = seconds;
        Crate = crate;
    }

    /// <summary>Kimlik: silah/araçta kelime kimliği, kalkanda <see cref="ShieldId"/>, mermi kutusunda <see cref="AmmoId"/>. Ağdaki yer fotoğrafı bunu taşır.</summary>
    public string Id => Kind == CarriedItemKind.Ammo ? AmmoId : Kind == CarriedItemKind.Shield || Word == null ? ShieldId : Word.id;

    /// <summary>Oyuncunun elinde kapılacak bir şey var mı (silah, kalkan ya da araç)?</summary>
    public static bool HasAny(PlayerState player)
    {
        if (player == null || !player.IsAlive) return false;
        StatusEffects s = player.Status;
        return s.IsDriving || s.HasWeapon || s.HasShield;
    }

    /// <summary>
    /// Oyuncunun elinden bir eşya kapar: önce araç, sonra silah, sonra kalkan. Kapacak bir şey yoksa null.
    /// </summary>
    public static CarriedItem TakeFrom(PlayerState player)
    {
        if (!HasAny(player)) return null;
        StatusEffects s = player.Status;

        if (s.IsDriving)
        {
            var vehicle = new CarriedItem(CarriedItemKind.Vehicle, s.Vehicle, 0, 0, s.VehicleTimeLeft);
            s.Dismount();
            return vehicle;
        }

        if (s.TakeWeapon(out WeaponSlot weapon))
            return new CarriedItem(weapon);

        if (s.TakeShield(out int charges, out float shieldSeconds))
            return new CarriedItem(CarriedItemKind.Shield, null, 0, charges, shieldSeconds);

        return null;
    }

    /// <summary>
    /// Bu oyuncu yerdeki bu eşyayı kapabilir mi? (Hayatta, uçmuyor; silahta envanterde yer var ya da aynı silah var, mermi kutusunda
    /// mermi alacak silahı var, diğerlerinde aynı türden eşyası yok.)
    /// </summary>
    public bool CanGiveTo(PlayerState player)
    {
        if (player == null || !player.IsAlive || player.Status.IsFlying) return false;
        StatusEffects s = player.Status;
        switch (Kind)
        {
            case CarriedItemKind.Weapon: return !s.IsDriving && s.Inventory.CanAccept(Word, Crate);
            case CarriedItemKind.Ammo: return !s.IsDriving && s.Inventory.CanTakeAmmo;
            case CarriedItemKind.Vehicle: return !s.IsDriving && !s.HasWeapon;
            default: return !s.HasShield;
        }
    }

    /// <summary>Eşyayı oyuncuya verir (kalan atış/hak/süreyle).</summary>
    public void GiveTo(PlayerState player)
    {
        if (player == null) return;
        switch (Kind)
        {
            case CarriedItemKind.Weapon:
                if (Slot != null) player.Status.ArmWeapon(Slot, replaceIfFull: false);
                else player.Status.ArmWeapon(Word, Shots, Seconds, Crate);
                break;
            case CarriedItemKind.Ammo: player.Status.Inventory.AddAmmo(Charges); break;
            case CarriedItemKind.Vehicle: player.Status.Mount(Word, Seconds); break;
            default: player.Status.ApplyShield(Charges, Seconds); break;
        }
    }
}
