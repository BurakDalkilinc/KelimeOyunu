using UnityEngine;

/// <summary>
/// Hırsız yaratığın (simitçi martı) kuralları: elinde eşya olan en yakın oyuncuya yönelir, değince eşyayı kapıp kaçar;
/// vurulursa kaptığı eşya yere düşer. Tek kişilik sahne ve ağ simülasyonu aynı kuralı kullanır. Düz C# sınıfı.
/// </summary>
public static class ThiefRules
{
    /// <summary>
    /// Bir kare: kaçmıyorsa hedefini elinde eşya olan en yakın oyuncuya çevirir; hedefe değiyorsa eşyasını kapar
    /// ve <see cref="GameConfig.thiefEscapeSeconds"/> içinde kaçıp kaybolur. Eşya kaptıysa true.
    /// </summary>
    public static bool Tick(CreatureModel thief, IPlayerLocator world, GameConfig config)
    {
        if (thief == null || !thief.IsThief || thief.IsFinished || thief.Carried != null || world == null) return false;

        PlayerState holder = NearestHolder(thief.Position, world);
        if (holder != null && holder != thief.Target) thief.Retarget(holder);

        PlayerState target = thief.Target;
        if (target == null || !CarriedItem.HasAny(target)) return false;
        if (!world.TryGetPosition(target.Id, out Vector2 at)) return false;
        if ((at - thief.Position).magnitude > thief.Radius + config.playerRadius) return false;

        thief.Carried = CarriedItem.TakeFrom(target);
        if (thief.Carried == null) return false;

        thief.BeginEscape(config.thiefEscapeSeconds);
        return true;
    }

    /// <summary>
    /// Vurulup ölen hırsızın kaptığı eşyayı yere bırakır (kim kaparsa onun). Bıraktıysa true. Süresi bitip kaçan
    /// hırsızın eşyası kaybolur.
    /// </summary>
    public static bool DropLoot(CreatureModel thief, WeaponDropField field, GameConfig config, ArenaBounds arena)
    {
        if (thief == null || field == null || thief.Carried == null || !thief.WasKilled) return false;

        Vector2 at = arena != null ? arena.Clamp(thief.Position, 0.5f) : thief.Position;
        field.Add(new WeaponDrop(thief.Carried, at, config.weaponDropPickupRadius));
        thief.Carried = null;
        return true;
    }

    /// <summary>Elinde eşya olan, konumu bilinen en yakın hayattaki oyuncu; yoksa null.</summary>
    static PlayerState NearestHolder(Vector2 from, IPlayerLocator world)
    {
        PlayerState best = null;
        float bestDistance = float.MaxValue;
        foreach (PlayerState player in world.Players)
        {
            if (!CarriedItem.HasAny(player) || !world.TryGetPosition(player.Id, out Vector2 at)) continue;
            float distance = (at - from).sqrMagnitude;
            if (distance < bestDistance)
            {
                bestDistance = distance;
                best = player;
            }
        }
        return best;
    }
}
