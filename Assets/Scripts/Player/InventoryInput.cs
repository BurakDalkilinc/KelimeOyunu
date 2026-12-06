using UnityEngine;
using UnityEngine.InputSystem;

/// <summary>
/// Envanter tuşları: 1-2-3 yuva seçer, fare tekerleği sıradakine/öncekine geçer, R doldurur. Yazı kutusu açıkken ya da bir menü
/// girdiyi tutarken sahibi hiç sormaz. Kuralı <see cref="Apply"/> işler (tek kişilikte doğrudan, ağda host'ta).
/// </summary>
public static class InventoryInput
{
    /// <summary>Bu karede basılan envanter tuşu (yoksa <see cref="InventoryAction.None"/>).</summary>
    public static InventoryAction Read()
    {
        if (UiInputBlock.IsBlocked) return InventoryAction.None;

        Keyboard keyboard = Keyboard.current;
        if (keyboard != null)
        {
            if (keyboard.digit1Key.wasPressedThisFrame || keyboard.numpad1Key.wasPressedThisFrame) return InventoryAction.Slot1;
            if (keyboard.digit2Key.wasPressedThisFrame || keyboard.numpad2Key.wasPressedThisFrame) return InventoryAction.Slot2;
            if (keyboard.digit3Key.wasPressedThisFrame || keyboard.numpad3Key.wasPressedThisFrame) return InventoryAction.Slot3;
            if (keyboard.rKey.wasPressedThisFrame) return InventoryAction.Reload;
        }

        Mouse mouse = Mouse.current;
        if (mouse != null)
        {
            float wheel = mouse.scroll.ReadValue().y;
            if (wheel < 0f) return InventoryAction.Next;
            if (wheel > 0f) return InventoryAction.Previous;
        }
        return InventoryAction.None;
    }

    /// <summary>İsteği oyuncunun envanterine uygular (silah değişince kılıç hazırlığı iptal olur). Bir şey değiştiyse true.</summary>
    public static bool Apply(PlayerState player, InventoryAction action)
    {
        if (player == null || !player.IsAlive || action == InventoryAction.None) return false;

        WeaponInventory inventory = player.Status.Inventory;
        bool changed;
        switch (action)
        {
            case InventoryAction.Slot1: changed = inventory.Select(0); break;
            case InventoryAction.Slot2: changed = inventory.Select(1); break;
            case InventoryAction.Slot3: changed = inventory.Select(2); break;
            case InventoryAction.Next: changed = inventory.Cycle(1); break;
            case InventoryAction.Previous: changed = inventory.Cycle(-1); break;
            case InventoryAction.Reload: return inventory.StartReload();
            default: return false;
        }
        if (changed) player.Status.Swing.Cancel();
        return changed;
    }
}
