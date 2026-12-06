using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Yerdeki mermi kutuları: hayattaki birinin envanterinde menzilli (kutu silahı olmayan) silah varken haritaya
/// <see cref="GameConfig.ammoBoxIntervalSeconds"/>'de bir mermi kutusu düşer (en çok <see cref="GameConfig.ammoBoxMaxOnMap"/>).
/// Kutu <see cref="WeaponDropField"/>'da yerdeki eşya olarak yaşar (<see cref="CarriedItemKind.Ammo"/>): üstüne yürüyen, mermi alacak
/// silahı olan oyuncu alır. Yer arena kenarından, oyunculardan ve tehlikeli zeminden uzak seçilir. Host'ta işler. Düz C# sınıfı.
/// </summary>
public class AmmoBoxSpawner
{
    readonly GameConfig config;
    readonly System.Random random;
    float wait;
    bool started;

    public AmmoBoxSpawner(GameConfig config, System.Random random)
    {
        this.config = config;
        this.random = random ?? new System.Random();
    }

    /// <summary>Sıradaki kutuya kalan süre (sn); sayaç henüz başlamadıysa 0.</summary>
    public float TimeLeft => started ? wait : 0f;

    /// <summary>
    /// Zamanı ilerletir; sırası gelince <paramref name="field"/>'a bir mermi kutusu koyar. Kutu koyduysa true.
    /// <paramref name="isBlockedPoint"/> tehlikeli zemini (lav, uçurum...) söyler; null olabilir.
    /// </summary>
    public bool Tick(float deltaSeconds, IPlayerLocator world, WeaponDropField field, ArenaBounds arena,
                     System.Func<Vector2, bool> isBlockedPoint = null)
    {
        if (config == null || world == null || field == null || arena == null) return false;
        if (!AnyoneNeedsAmmo(world.Players)) return false; // Kimsenin menzilli silahı yoksa sayaç durur

        if (!started)
        {
            started = true;
            wait = config.ammoBoxFirstDelaySeconds;
        }

        wait -= Mathf.Max(0f, deltaSeconds);
        if (wait > 0f) return false;
        wait = config.ammoBoxIntervalSeconds;

        if (CountBoxes(field) >= config.ammoBoxMaxOnMap) return false;
        if (!TryPickSpot(world, arena, isBlockedPoint, out Vector2 at)) return false;

        field.Add(new WeaponDrop(CarriedItem.AmmoBox(config.ammoBoxMagazines), at, config.ammoBoxPickupRadius));
        return true;
    }

    /// <summary>Yerdeki mermi kutusu sayısı.</summary>
    public static int CountBoxes(WeaponDropField field)
    {
        int count = 0;
        if (field == null) return 0;
        foreach (WeaponDrop drop in field.Drops)
            if (drop.Item != null && drop.Item.Kind == CarriedItemKind.Ammo) count++;
        return count;
    }

    /// <summary>Hayattaki birinin envanterinde mermi kutusuyla dolabilecek (menzilli, kutu silahı olmayan) silah var mı?</summary>
    public static bool AnyoneNeedsAmmo(IEnumerable<PlayerState> players)
    {
        if (players == null) return false;
        foreach (PlayerState player in players)
        {
            if (player == null || !player.IsAlive) continue;
            WeaponInventory inventory = player.Status.Inventory;
            for (int i = 0; i < WeaponInventory.SlotCount; i++)
            {
                WeaponSlot slot = inventory[i];
                if (slot != null && !slot.IsMelee && !slot.IsCrate) return true;
            }
        }
        return false;
    }

    bool TryPickSpot(IPlayerLocator world, ArenaBounds arena, System.Func<Vector2, bool> isBlockedPoint, out Vector2 spot)
    {
        float margin = config.ammoBoxSpawnMargin;
        const int attempts = 24;
        for (int i = 0; i < attempts; i++)
        {
            List<Vector2> picked = ZonePlacement.Pick(arena, 1, margin, 0f, random, isBlockedPoint);
            if (picked.Count == 0) continue;
            spot = picked[0];
            if (IsAwayFromPlayers(world, spot, margin)) return true;
        }
        spot = Vector2.zero;
        return false;
    }

    static bool IsAwayFromPlayers(IPlayerLocator world, Vector2 spot, float margin)
    {
        foreach (PlayerState player in world.Players)
        {
            if (player == null || !player.IsAlive || !world.TryGetPosition(player.Id, out Vector2 at)) continue;
            if ((at - spot).sqrMagnitude < margin * margin) return false;
        }
        return true;
    }
}
