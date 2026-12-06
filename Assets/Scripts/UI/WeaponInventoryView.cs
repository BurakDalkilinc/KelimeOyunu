/// <summary>
/// Göstergenin çizdiği envanter: 3 yuva, eldeki, doldurma ilerleyişi. Tek kişilikte envanterden (<see cref="From"/>), ağda
/// <see cref="InventoryCodec.Decode"/> ile dolar. Düz veri.
/// </summary>
public class WeaponInventoryView
{
    public readonly WeaponSlot[] Slots = new WeaponSlot[WeaponInventory.SlotCount];
    public int ActiveIndex;
    public bool IsReloading;
    public float ReloadProgress;

    /// <summary>Eldeki yuva (boşsa null).</summary>
    public WeaponSlot Active => ActiveIndex >= 0 && ActiveIndex < Slots.Length ? Slots[ActiveIndex] : null;

    /// <summary>Hiç silah yok mu?</summary>
    public bool IsEmpty
    {
        get
        {
            foreach (WeaponSlot slot in Slots) if (slot != null) return false;
            return true;
        }
    }

    public static WeaponInventoryView From(WeaponInventory inventory)
    {
        var view = new WeaponInventoryView();
        if (inventory == null) return view;
        for (int i = 0; i < WeaponInventory.SlotCount; i++) view.Slots[i] = inventory[i];
        view.ActiveIndex = inventory.ActiveIndex;
        view.IsReloading = inventory.IsReloading;
        view.ReloadProgress = inventory.ReloadProgress;
        return view;
    }
}
