using UnityEngine;

/// <summary>
/// Global tehdidin çözümü olarak yere düşen tek bir silah ("weapons" counter'ı: anahtar istilası).
/// Üstüne yürüyen ilk uygun oyuncu kapar (bkz. <see cref="WeaponDropField"/>). Aynı sınıf martının düşürdüğü eşyayı ve
/// paraşütle inen silah kutusunu ("counter.crates") da taşır. Düz C# sınıfı.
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

    /// <summary>
    /// Paraşütle inen silah kutusu ("counter.crates"). İçindeki silah (<paramref name="weapon"/>) host'ta önceden seçilir,
    /// kutu <paramref name="fallSeconds"/> sonra yere iner; inmeden açılamaz. <paramref name="crate"/> kutuyu düşüren tehdittir:
    /// silah onunla işaretlenir, tehdit bitince elden kaybolur.
    /// </summary>
    public WeaponDrop(WordEntry weapon, Vector2 position, float radius, float fallSeconds, object crate) : this(weapon, position, radius)
    {
        Crate = crate;
        FallSeconds = Mathf.Max(0f, fallSeconds);
        LandLeft = FallSeconds;
    }

    /// <summary>Kutuyu düşüren tehdit (silah kutusu değilse null).</summary>
    public object Crate { get; }

    /// <summary>Paraşütle inen silah kutusu mu?</summary>
    public bool IsCrate => Crate != null;

    /// <summary>Kutunun toplam iniş süresi (sn); kutu değilse 0.</summary>
    public float FallSeconds { get; }

    /// <summary>Kutunun yere inmesine kalan süre (sn); 0 ise yerde.</summary>
    public float LandLeft { get; private set; }

    /// <summary>Yerde mi (kutu indi mi)? Normal silah ve eşya hep yerdedir.</summary>
    public bool IsLanded => LandLeft <= 0f;

    /// <summary>Zamanı ilerletir (kutu iner).</summary>
    public void Tick(float deltaSeconds)
    {
        if (LandLeft > 0f) LandLeft = Mathf.Max(0f, LandLeft - Mathf.Max(0f, deltaSeconds));
    }

    /// <summary>Yere düşen kapılmış eşya (vurulan martının bıraktığı).</summary>
    public WeaponDrop(CarriedItem item, Vector2 position, float radius) : this(item?.Word, position, radius)
    {
        Item = item;
    }

    /// <summary>Ağdaki fotoğrafın türü: tehdit silahında "weapons", düşen eşyada "item:&lt;kimlik&gt;".</summary>
    public string SnapshotType => Item != null ? ItemTypePrefix + Item.Id : IsCrate ? ThreatSpec.CratesType : ThreatSpec.WeaponsType;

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
        if (!IsLanded) return false; // Paraşütle inen kutu yere inmeden açılmaz
        return Item != null ? Item.CanGiveTo(player) : WeaponDropField.CanPickUp(player, Weapon, Crate);
    }

    /// <summary>Kapanın eline verir.</summary>
    public void GiveTo(PlayerState player, GameConfig config)
    {
        if (Item != null) Item.GiveTo(player);
        else if (IsCrate) WeaponCrateRules.Arm(player, Weapon, config, Crate);
        else WeaponTag.Arm(player, Weapon, config);
    }

    /// <summary>Silahı <paramref name="player"/> kaptı olarak işaretler.</summary>
    public void Take(PlayerState player)
    {
        IsTaken = true;
        TakenBy = player;
    }
}
