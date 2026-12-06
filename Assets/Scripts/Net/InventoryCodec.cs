using System.Globalization;
using System.Text;

/// <summary>
/// Silah envanterini ağda tek kısa yazıya çevirir (host yazar, sahibi göstergede okur):
/// "etkin|doldurma|id:şarjör:yedek:k;...;..." — doldurma 0..<see cref="ReloadSteps"/> arası basamak, "k" kutu silahı demek, boş yuva boş kalır.
/// Örnek: "0|0|tabanca:8:24:;kilic:0:0:;" Düz C# sınıfı, test edilebilir.
/// </summary>
public static class InventoryCodec
{
    /// <summary>Doldurma ilerleyişinin basamak sayısı (her basamak bir ağ güncellemesi).</summary>
    public const int ReloadSteps = 10;

    public static string Encode(WeaponInventory inventory)
    {
        if (inventory == null) return string.Empty;

        var text = new StringBuilder();
        text.Append(inventory.ActiveIndex.ToString(CultureInfo.InvariantCulture)).Append('|');
        int reload = inventory.IsReloading ? 1 + (int)(inventory.ReloadProgress * (ReloadSteps - 1)) : 0;
        text.Append(reload.ToString(CultureInfo.InvariantCulture)).Append('|');
        for (int i = 0; i < WeaponInventory.SlotCount; i++)
        {
            WeaponSlot slot = inventory[i];
            if (slot != null && slot.Word != null)
            {
                text.Append(slot.Word.id).Append(':')
                    .Append(slot.Magazine.ToString(CultureInfo.InvariantCulture)).Append(':')
                    .Append(slot.Reserve.ToString(CultureInfo.InvariantCulture)).Append(':')
                    .Append(slot.IsCrate ? "k" : string.Empty);
            }
            if (i < WeaponInventory.SlotCount - 1) text.Append(';');
        }
        return text.ToString();
    }

    /// <summary>Yazıyı göstergenin okuyacağı görünüme çevirir; kelimeleri <paramref name="findWord"/> bulur. Bozuksa boş görünüm.</summary>
    public static WeaponInventoryView Decode(string text, System.Func<string, WordEntry> findWord)
    {
        var view = new WeaponInventoryView();
        if (string.IsNullOrEmpty(text)) return view;

        string[] parts = text.Split('|');
        if (parts.Length != 3) return view;
        int.TryParse(parts[0], NumberStyles.Integer, CultureInfo.InvariantCulture, out int active);
        int.TryParse(parts[1], NumberStyles.Integer, CultureInfo.InvariantCulture, out int reload);
        view.ActiveIndex = active;
        view.IsReloading = reload > 0;
        view.ReloadProgress = reload > 0 ? (reload - 1) / (float)(ReloadSteps - 1) : 0f;

        string[] slots = parts[2].Split(';');
        for (int i = 0; i < slots.Length && i < WeaponInventory.SlotCount; i++)
        {
            string[] fields = slots[i].Split(':');
            if (fields.Length < 4 || fields[0].Length == 0) continue;
            WordEntry word = findWord != null ? findWord(fields[0]) : null;
            if (word == null) continue;
            int.TryParse(fields[1], NumberStyles.Integer, CultureInfo.InvariantCulture, out int magazine);
            int.TryParse(fields[2], NumberStyles.Integer, CultureInfo.InvariantCulture, out int reserve);
            view.Slots[i] = new WeaponSlot { Word = word, Magazine = magazine, Reserve = reserve, MagazineSize = magazine,
                                             Crate = fields[3] == "k" ? (object)CrateMark : null };
        }
        return view;
    }

    /// <summary>İstemcide kutu silahını işaretlemek için (asıl tehdit nesnesi istemcide yok).</summary>
    static readonly object CrateMark = new object();
}
