/// <summary>Oyuncunun elinden kapılabilen eşyanın türü.</summary>
public enum CarriedItemKind
{
    Weapon,
    Shield,
    Vehicle,
}

/// <summary>
/// Bir oyuncunun elinden kapılan eşya (simitçi martı: silah, kalkan ya da araç). Kalan atışı/hakkı/süresi saklanır;
/// martı vurulunca yere düşer ve kim kaparsa aynı hâliyle onun olur. Düz C# sınıfı, test edilebilir.
/// </summary>
public class CarriedItem
{
    /// <summary>Ağda kalkanın kelime kimliği yerine giden ad (kalkanın kelimesi saklanmaz).</summary>
    public const string ShieldId = "shield";

    public CarriedItemKind Kind { get; }

    /// <summary>Silahın ya da aracın kelimesi; kalkanda null.</summary>
    public WordEntry Word { get; }

    public int Shots { get; }
    public int Charges { get; }
    public float Seconds { get; }

    /// <summary>Kutudan çıkan silahın kaynağı (tehdit); normal eşyada null. Yere düşüp başkasına geçse de kutu silahı kalır.</summary>
    public object Crate { get; }

    public CarriedItem(CarriedItemKind kind, WordEntry word, int shots, int charges, float seconds, object crate = null)
    {
        Kind = kind;
        Word = word;
        Shots = shots;
        Charges = charges;
        Seconds = seconds;
        Crate = crate;
    }

    /// <summary>Kimlik: silah/araçta kelime kimliği, kalkanda <see cref="ShieldId"/>. Ağdaki yer fotoğrafı bunu taşır.</summary>
    public string Id => Kind == CarriedItemKind.Shield || Word == null ? ShieldId : Word.id;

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

        if (s.TakeWeapon(out WordEntry weapon, out int shots, out float weaponSeconds, out object crate))
            return new CarriedItem(CarriedItemKind.Weapon, weapon, shots, 0, weaponSeconds, crate);

        if (s.TakeShield(out int charges, out float shieldSeconds))
            return new CarriedItem(CarriedItemKind.Shield, null, 0, charges, shieldSeconds);

        return null;
    }

    /// <summary>Bu oyuncu yerdeki bu eşyayı kapabilir mi? (Hayatta, uçmuyor ve aynı türden eşyası yok.)</summary>
    public bool CanGiveTo(PlayerState player)
    {
        if (player == null || !player.IsAlive || player.Status.IsFlying) return false;
        StatusEffects s = player.Status;
        switch (Kind)
        {
            case CarriedItemKind.Weapon: return !s.HasWeapon && !s.IsDriving;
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
            case CarriedItemKind.Weapon: player.Status.ArmWeapon(Word, Shots, Seconds, Crate); break;
            case CarriedItemKind.Vehicle: player.Status.Mount(Word, Seconds); break;
            default: player.Status.ApplyShield(Charges, Seconds); break;
        }
    }
}
