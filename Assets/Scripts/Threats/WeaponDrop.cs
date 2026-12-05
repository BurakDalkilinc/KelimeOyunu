using UnityEngine;

/// <summary>
/// Global tehdidin çözümü olarak yere düşen tek bir silah ("weapons" counter'ı: anahtar istilası).
/// Üstüne yürüyen ilk uygun oyuncu kapar (bkz. <see cref="WeaponDropField"/>). Düz C# sınıfı.
/// </summary>
public class WeaponDrop
{
    /// <summary>Kapanın eline geçecek silahın kelimesi (words.json'daki "weapon" etiketli kelime).</summary>
    public WordEntry Weapon { get; }

    public Vector2 Position { get; }

    /// <summary>Kapma yarıçapı (birim): oyuncunun merkezi bu daireye girince kapar.</summary>
    public float Radius { get; }

    /// <summary>Biri kaptı mı?</summary>
    public bool IsTaken { get; private set; }

    /// <summary>Kapan oyuncu; kapılmadıysa null.</summary>
    public PlayerState TakenBy { get; private set; }

    /// <summary>
    /// Martının düşürdüğü eşya (silah, kalkan ya da araç; kalan atış/süreyle). Tehdit silahında null:
    /// o zaman <see cref="Weapon"/> kelimesinin tam silahı verilir.
    /// </summary>
    public CarriedItem Item { get; }

    public WeaponDrop(WordEntry weapon, Vector2 position, float radius)
    {
        Weapon = weapon;
        Position = position;
        Radius = Mathf.Max(0.1f, radius);
    }

    /// <summary>Yere düşen kapılmış eşya (vurulan martının bıraktığı).</summary>
    public WeaponDrop(CarriedItem item, Vector2 position, float radius) : this(item?.Word, position, radius)
    {
        Item = item;
    }

    /// <summary>Ağdaki fotoğrafın türü: tehdit silahında "weapons", düşen eşyada "item:&lt;kimlik&gt;".</summary>
    public string SnapshotType => Item != null ? ItemTypePrefix + Item.Id : ThreatSpec.WeaponsType;

    /// <summary>Yerdeki kapılmış eşyanın fotoğraf türü öneki.</summary>
    public const string ItemTypePrefix = "item:";

    /// <summary>Fotoğraf türü yerdeki kapılmış eşya mı ("item:..." ile başlar)?</summary>
    public static bool IsItemType(string type)
    {
        return type != null && type.StartsWith(ItemTypePrefix, System.StringComparison.Ordinal);
    }

    /// <summary>"item:tabanca" → "tabanca" (eşya değilse boş).</summary>
    public static string ItemIdOf(string type)
    {
        return IsItemType(type) ? type.Substring(ItemTypePrefix.Length) : string.Empty;
    }

    /// <summary>Bu oyuncu bunu kapabilir mi?</summary>
    public bool CanBeTakenBy(PlayerState player)
    {
        return Item != null ? Item.CanGiveTo(player) : WeaponDropField.CanPickUp(player);
    }

    /// <summary>Kapanın eline verir.</summary>
    public void GiveTo(PlayerState player, GameConfig config)
    {
        if (Item != null) Item.GiveTo(player);
        else WeaponTag.Arm(player, Weapon, config);
    }

    /// <summary>Silahı <paramref name="player"/> kaptı olarak işaretler.</summary>
    public void Take(PlayerState player)
    {
        IsTaken = true;
        TakenBy = player;
    }
}
