/// <summary>
/// Silah tutan oyuncunun ekrandaki silah satırı ("Tabanca: 8/24 mermi (sol tık ile ateş) · R doldur"). Tek kişilikte envanterden,
/// ağda host'un yolladığı envanter yazısından (<see cref="InventoryCodec"/>) gelir. Düz hesap, test edilebilir.
/// </summary>
public static class WeaponText
{
    public static string Describe(StatusEffects status)
    {
        if (status == null) return string.Empty;
        return Describe(WeaponInventoryView.From(status.Inventory), AimInput.Enabled);
    }

    /// <summary>
    /// Eldeki silahın satırı; silah yoksa boş. <paramref name="mouseAim"/> açıksa ateş tuşu sol tık, kapalıysa Boşluk.
    /// </summary>
    public static string Describe(WeaponInventoryView view, bool mouseAim)
    {
        WeaponSlot slot = view != null ? view.Active : null;
        if (slot == null || slot.Word == null) return string.Empty;

        string name = slot.Word.LocalizedDisplay;
        if (string.IsNullOrEmpty(name)) name = Loc.T("weapon.default_name");
        string key = Loc.T(mouseAim ? "weapon.key_mouse" : "weapon.key_space");

        if (slot.IsMelee) return Loc.F("weapon.melee", name, key);
        if (view.IsReloading) return Loc.F("weapon.reloading", name);
        if (!slot.IsUsable) return Loc.F("weapon.empty", name);
        if (slot.IsCrate) return Loc.F("weapon.crate", name, slot.Magazine, key); // Süre yok: tehditle biter
        return Loc.F("weapon.ranged", name, slot.Magazine, slot.Reserve, key);
    }
}
