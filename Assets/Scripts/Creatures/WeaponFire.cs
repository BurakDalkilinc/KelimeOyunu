using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Silahla ateş etme: botun nişan alacağı rakibi bulur ve mermiyi (düz uçan bir <see cref="CreatureModel"/>) kurar.
/// Tek kişilik sahne (<see cref="MatchBootstrap"/>) ve ağ maçı (<see cref="NetMatchSim"/>) aynı hesabı kullanır.
/// Düz C# sınıfı, test edilebilir.
/// </summary>
public static class WeaponFire
{
    /// <summary>Merminin namludan ne kadar önde doğacağı (birim): atanın kendisine değmesin.</summary>
    public const float MuzzleOffset = 0.55f;

    /// <summary>"automatic": sol tık basılı tutulunca silahın atış hızında seri atar (yoksa her tık bir atış).</summary>
    public const string AutomaticTag = "automatic";

    /// <summary>"arrow": ok menzil sonunda yere saplanır (yalnızca görüntü).</summary>
    public const string ArrowTag = "arrow";

    /// <summary>Basılı tutunca seri atar mı? (Yakın dövüş silahı hiçbir zaman.)</summary>
    public static bool IsAutomatic(WordEntry weapon) => weapon != null && weapon.HasTag(AutomaticTag) && !MeleeRules.IsMelee(weapon);

    /// <summary>İki atış arası en kısa süre: kelimenin "fireInterval"i, yazmıyorsa <see cref="GameConfig.weaponShotIntervalSeconds"/>.</summary>
    public static float FireInterval(WordEntry weapon, GameConfig config)
    {
        WordStats stats = weapon?.stats;
        return stats != null && stats.fireInterval > 0f ? stats.fireInterval : config.weaponShotIntervalSeconds;
    }

    /// <summary>Atış sesi: kelimenin "shotSound"u, yazmıyorsa <see cref="GameConfig.weaponShotSound"/> (ateşli silah).</summary>
    public static string ShotSound(WordEntry weapon, GameConfig config)
    {
        return weapon != null && !string.IsNullOrEmpty(weapon.shotSound) ? weapon.shotSound : config.weaponShotSound;
    }

    /// <summary>Ateşli silah mı (kendi sesi yok: namlu alevi ve kovan çıkar)? Fırlatılan/yay/lazer değil.</summary>
    public static bool IsFirearm(WordEntry weapon) => weapon != null && string.IsNullOrEmpty(weapon.shotSound) && !MeleeRules.IsMelee(weapon);

    /// <summary>
    /// Botlar için nişan: <paramref name="range"/> içindeki en yakın hayattaki, uçmayan rakibe doğru birim yön.
    /// Kimse yoksa false.
    /// </summary>
    public static bool TryAimAtNearest(PlayerState shooter, Vector2 from, IPlayerLocator world, float range, out Vector2 direction)
    {
        return TryAimAtNearest(shooter, from, world, range, out direction, out _);
    }

    /// <summary>Botlar için nişan; nişan alınan rakibi de verir (tepki süresi hedef değişince yeniden başlar).</summary>
    public static bool TryAimAtNearest(PlayerState shooter, Vector2 from, IPlayerLocator world, float range, out Vector2 direction,
                                       out PlayerState target)
    {
        direction = Vector2.zero;
        target = null;
        if (shooter == null || world == null) return false;

        float best = range * range;
        bool found = false;
        foreach (PlayerState other in world.Players)
        {
            if (other == null || other == shooter || !other.IsAlive || other.Status.IsFlying) continue;
            if (!world.TryGetPosition(other.Id, out Vector2 at)) continue;

            Vector2 delta = at - from;
            float distance = delta.sqrMagnitude;
            if (distance < 0.0001f || distance > best) continue;

            best = distance;
            direction = delta.normalized;
            target = other;
            found = true;
        }
        return found;
    }

    /// <summary>
    /// Botlar için nişan: <paramref name="range"/> içindeki en yakın öldürülebilir ("killable": anahtar), vurulabilen
    /// ("shootable": ejderha) ya da boss yaratığa doğru birim yön. Bot önce tehdidi vurur. Kimse yoksa false.
    /// </summary>
    public static bool TryAimAtNearestKillable(IEnumerable<CreatureModel> creatures, Vector2 from, float range, out Vector2 direction)
    {
        return TryAimAtNearestKillable(creatures, from, range, out direction, out _);
    }

    /// <summary>Öldürülebilir/vurulabilen yaratığa nişan; nişan alınan yaratığı da verir.</summary>
    public static bool TryAimAtNearestKillable(IEnumerable<CreatureModel> creatures, Vector2 from, float range, out Vector2 direction,
                                               out CreatureModel target)
    {
        direction = Vector2.zero;
        target = null;
        if (creatures == null) return false;

        float best = range * range;
        bool found = false;
        foreach (CreatureModel creature in creatures)
        {
            if (creature == null || !(creature.IsKillable || creature.HasHealthBar) || creature.IsFinished) continue;

            Vector2 delta = creature.Position - from;
            float distance = delta.sqrMagnitude;
            if (distance < 0.0001f || distance > best) continue;

            best = distance;
            direction = delta.normalized;
            target = creature;
            found = true;
        }
        return found;
    }

    /// <summary>Bot nişanı: önce menzildeki öldürülebilir yaratık, yoksa en yakın rakip.</summary>
    public static bool TryAimForBot(PlayerState shooter, Vector2 from, IPlayerLocator world, IEnumerable<CreatureModel> creatures,
                                    float range, out Vector2 direction)
    {
        return TryAimForBot(shooter, from, world, creatures, range, out direction, out _);
    }

    /// <summary>Bot nişanı; nişan alınan hedefi (yaratık ya da oyuncu) de verir.</summary>
    public static bool TryAimForBot(PlayerState shooter, Vector2 from, IPlayerLocator world, IEnumerable<CreatureModel> creatures,
                                    float range, out Vector2 direction, out object target)
    {
        target = null;
        if (TryAimAtNearestKillable(creatures, from, range, out direction, out CreatureModel creature)) { target = creature; return true; }
        if (TryAimAtNearest(shooter, from, world, range, out direction, out PlayerState player)) { target = player; return true; }
        return false;
    }

    /// <summary>
    /// Mermiyi kurar: <paramref name="from"/> noktasından <paramref name="direction"/> yönünde uçar,
    /// <see cref="GameConfig.weaponRange"/> kadar gidince kaybolur. <paramref name="fromCrate"/> ise (kutu silahı) mermi
    /// oyuncuya can götürmez, onu itişin yarısı kadar iter; tehdide yine tam hasar verir.
    /// </summary>
    public static CreatureModel Build(PlayerState shooter, WordEntry weapon, Vector2 from, Vector2 direction,
                                      GameConfig config, ArenaBounds arena, bool fromCrate = false)
    {
        WordStats stats = weapon?.stats;
        Vector2 dir = direction.sqrMagnitude > 0.0001f ? direction.normalized : Vector2.up;
        float speed = stats != null && stats.speed > 0f ? stats.speed : config.projectileDefaultSpeed;
        int damage = stats != null && stats.damage > 0f ? Mathf.Max(1, Mathf.RoundToInt(stats.damage)) : 1;
        float radius = stats != null && stats.radius > 0f ? stats.radius : 0.25f;
        float life = config.weaponRange / Mathf.Max(0.1f, speed);

        var model = new CreatureModel(weapon, null, from + dir * MuzzleOffset, speed, damage, radius, life, arena);
        model.MakeProjectile(shooter, dir * speed);
        model.BossBulletDamageFactor = config.bossBulletDamageFactor; // Boss'a yarım hasar
        if (fromCrate) model.PlayerPushDistance = WeaponCrateRules.Push(dir, config).magnitude;
        return model;
    }
}
