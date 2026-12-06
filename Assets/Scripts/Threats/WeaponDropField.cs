using System;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Bir tehdidin yere düşürdüğü silahlar. Her karede üstüne basan oyuncuya silahı verir ve silahı yerden kaldırır.
/// Yalnızca hayattaki, uçmayan, araç sürmeyen ve envanterinde yer olan oyuncu kapar; aynı anda iki kişi basarsa
/// merkeze en yakın olan alır. Sonuç host'ta hesaplanır. Düz C# sınıfı, test edilebilir.
/// </summary>
public class WeaponDropField
{
    readonly List<WeaponDrop> drops = new List<WeaponDrop>();

    /// <summary>Yerde duran (henüz kapılmamış) silahlar.</summary>
    public IReadOnlyList<WeaponDrop> Drops => drops;

    /// <summary>Yeni silah yere düşünce (ekranda çizmek için).</summary>
    public event Action<WeaponDrop> Added;

    /// <summary>Silah yerden kalkınca (kapıldı ya da tehdit bitti).</summary>
    public event Action<WeaponDrop> Removed;

    /// <summary>Biri silahı kapınca (ses, başarım için).</summary>
    public event Action<WeaponDrop, PlayerState> PickedUp;

    public WeaponDrop Add(WeaponDrop drop)
    {
        if (drop == null) throw new ArgumentNullException(nameof(drop));

        drops.Add(drop);
        Added?.Invoke(drop);
        return drop;
    }

    /// <summary>
    /// Kutuları <paramref name="deltaSeconds"/> kadar indirir ve üstüne basanlara silahı verir. Kapılan silah sayısını döndürür.
    /// </summary>
    public int Update(IPlayerLocator world, GameConfig config, float deltaSeconds = 0f)
    {
        foreach (WeaponDrop drop in drops) drop.Tick(deltaSeconds);
        if (world == null || drops.Count == 0) return 0;

        int picked = 0;
        for (int i = drops.Count - 1; i >= 0; i--)
        {
            WeaponDrop drop = drops[i];
            PlayerState taker = FindTaker(drop, world);
            if (taker == null) continue;

            drop.Take(taker);
            drop.GiveTo(taker, config);
            drops.RemoveAt(i);
            Removed?.Invoke(drop);
            PickedUp?.Invoke(drop, taker);
            picked++;
        }
        return picked;
    }

    /// <summary>Yerdeki bütün silahları hemen kaldırır (tehdit bitti).</summary>
    public void Clear()
    {
        for (int i = drops.Count - 1; i >= 0; i--)
        {
            WeaponDrop drop = drops[i];
            drops.RemoveAt(i);
            Removed?.Invoke(drop);
        }
    }

    /// <summary>Verilen oyuncu için en yakın yerdeki silah; yoksa false.</summary>
    public bool TryGetNearest(Vector2 from, out WeaponDrop nearest)
    {
        nearest = null;
        float best = float.MaxValue;
        foreach (WeaponDrop drop in drops)
        {
            float distance = (drop.Position - from).sqrMagnitude;
            if (distance >= best) continue;
            best = distance;
            nearest = drop;
        }
        return nearest != null;
    }

    /// <summary>
    /// <paramref name="player"/>'ın kapabileceği, <paramref name="maxDistance"/> içindeki en yakın yerdeki şey (botlar için).
    /// </summary>
    public bool TryGetNearestFor(PlayerState player, Vector2 from, float maxDistance, out WeaponDrop nearest)
    {
        nearest = null;
        float best = maxDistance * maxDistance;
        foreach (WeaponDrop drop in drops)
        {
            if (!drop.CanBeTakenBy(player)) continue;
            float distance = (drop.Position - from).sqrMagnitude;
            if (distance > best) continue;
            best = distance;
            nearest = drop;
        }
        return nearest != null;
    }

    /// <summary>Bu oyuncu yerden silah istiyor mu? (Elinde kullanılabilir silah yok; botlar silaha bunu sorarak koşar.)</summary>
    public static bool CanPickUp(PlayerState player)
    {
        return CanReach(player) && !player.Status.HasWeapon && player.Status.Inventory.Count < WeaponInventory.SlotCount;
    }

    /// <summary>Bu oyuncu <paramref name="weapon"/> silahını yerden kapabilir mi? (Envanterde boş yuva ya da aynı silah var.)</summary>
    public static bool CanPickUp(PlayerState player, WordEntry weapon, object crate)
    {
        return CanReach(player) && player.Status.Inventory.CanAccept(weapon, crate);
    }

    static bool CanReach(PlayerState player)
    {
        return player != null && player.IsAlive && !player.Status.IsFlying && !player.Status.IsDriving;
    }

    static PlayerState FindTaker(WeaponDrop drop, IPlayerLocator world)
    {
        PlayerState best = null;
        float bestDistance = float.MaxValue;
        foreach (PlayerState player in world.Players)
        {
            if (!drop.CanBeTakenBy(player)) continue;
            if (!world.TryGetPosition(player.Id, out Vector2 at)) continue;

            float distance = (at - drop.Position).magnitude;
            if (distance <= drop.Radius && distance < bestDistance)
            {
                best = player;
                bestDistance = distance;
            }
        }
        return best;
    }
}
