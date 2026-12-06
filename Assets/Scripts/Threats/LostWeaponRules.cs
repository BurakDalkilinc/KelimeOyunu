using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Elden çıkan silahları yere bırakır: elenen oyuncunun envanteri ve yuvalar doluyken yenisi gelince yerini kaptıran eldeki silah
/// (<see cref="WeaponInventory.TakeLost"/>). Silahlar oyuncunun olduğu yere, birbirine binmesin diye küçük bir halkayla düşer ve
/// mermisiyle birlikte kim kaparsa onun olur. Kutu silahları düşmez (kaybolur). Host'ta işler. Düz C# sınıfı.
/// </summary>
public static class LostWeaponRules
{
    /// <summary>Herkesin elden çıkan silahlarını <paramref name="field"/>'a bırakır. Bırakılan silah sayısını döner.</summary>
    public static int DropAll(IPlayerLocator world, WeaponDropField field, GameConfig config, ArenaBounds arena)
    {
        if (world == null || field == null || config == null) return 0;

        int dropped = 0;
        foreach (PlayerState player in world.Players)
        {
            if (player == null || !player.Status.Inventory.HasLost) continue;
            List<WeaponSlot> lost = player.Status.Inventory.TakeLost();
            if (lost == null || !world.TryGetPosition(player.Id, out Vector2 at)) continue; // Yeri bilinmiyorsa silah kaybolur
            dropped += Drop(lost, at, field, config, arena);
        }
        return dropped;
    }

    /// <summary><paramref name="weapons"/>'ı <paramref name="at"/> çevresine bırakır.</summary>
    public static int Drop(IReadOnlyList<WeaponSlot> weapons, Vector2 at, WeaponDropField field, GameConfig config, ArenaBounds arena)
    {
        if (weapons == null || field == null || config == null) return 0;

        int count = 0;
        float ring = weapons.Count > 1 ? config.weaponDropPickupRadius : 0f; // Tek silah tam yerine düşer
        for (int i = 0; i < weapons.Count; i++)
        {
            WeaponSlot slot = weapons[i];
            if (slot == null || slot.Word == null || slot.IsCrate) continue;
            float angle = i * Mathf.PI * 2f / weapons.Count;
            Vector2 position = at + new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * ring;
            if (arena != null) position = arena.Clamp(position, config.playerRadius);
            field.Add(new WeaponDrop(new CarriedItem(slot), position, config.weaponDropPickupRadius));
            count++;
        }
        return count;
    }
}
