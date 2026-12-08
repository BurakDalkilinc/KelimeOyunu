using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Boss'a vurma kuralı: Boşluk'a basan oyuncunun önünde (itiş menzili + boss'un yarıçapı, itiş açısı içinde) duran
/// bosslar <see cref="GameConfig.bossHitDamage"/> hasar alır (mermi de yarım hasarla işler); öldürülebilir sürü üyeleri ("killable": anahtar) tek vuruşta ölür. Boss'un içine girmiş oyuncu hangi yöne bakarsa baksın vurur. Boss'u bitiren ödül alır:
/// canı eksikse <see cref="GameConfig.bossKillReward"/> can, canı tamsa bir vuruşluk kalkan. Boss zamanla da erir (ödülsüz). Tek kişilik sahne ve ağ maçı aynı kuralı kullanır.
/// Düz C# sınıfı, test edilebilir.
/// </summary>
public static class BossRules
{
    /// <summary>
    /// Vurulabilecek boss ve öldürülebilir yaratık sayısı. <paramref name="apply"/> true ise vurur (boss'un canını düşürür,
    /// bitirene ödül verir; öldürülebilir yaratığı öldürür, ödülsüz).
    /// </summary>
    public static int HitBosses(IEnumerable<CreatureModel> creatures, PlayerState hitter, Vector2 from, Vector2 facing,
                                GameConfig config, bool apply)
    {
        if (creatures == null || hitter == null || config == null) return 0;

        Vector2 forward = facing.sqrMagnitude > 0.0001f ? facing.normalized : Vector2.up;
        float cosLimit = Mathf.Cos(Mathf.Clamp(config.shoveHalfAngleDegrees, 0f, 180f) * Mathf.Deg2Rad);

        int count = 0;
        foreach (CreatureModel boss in creatures)
        {
            if (boss == null || boss.IsFinished || !(boss.IsBoss || boss.IsKillable)) continue;

            Vector2 delta = boss.Position - from;
            float distance = delta.magnitude;
            if (distance > config.shoveRange + boss.Radius) continue;

            bool inside = distance <= boss.Radius;
            if (!inside && Vector2.Dot(forward, delta / distance) < cosLimit) continue;

            count++;
            if (!apply) continue;
            if (boss.IsBoss) { if (boss.TakeBossHit(hitter, config.bossHitDamage)) Reward(hitter, config); }
            else boss.Kill(hitter);
        }
        return count;
    }

    /// <summary>
    /// Botun saldıracağı boss: menzildeki en yakın canlı boss. Botun canı azsa, uçuyorsa, düşüyorsa ya da elinde yakın dövüş
    /// silahı varsa null döner ve bot her zamanki gibi kaçar. Ateşli silahı olan bot da saldırır: uzakta durup ateş eder
    /// (mermi boss'a yarım hasar verir, bkz. <see cref="ShootStandoff"/>).
    /// </summary>
    public static CreatureModel PickBossToAttack(IEnumerable<CreatureModel> creatures, PlayerState bot, Vector2 position, GameConfig config)
    {
        if (creatures == null || bot == null || config == null || !bot.IsAlive) return null;
        if (bot.Health.Current < config.botBossAttackMinHealth) return null;
        if (bot.Status.IsFlying || bot.Falling != FallKind.None) return null;
        if (bot.Status.HasWeapon && MeleeRules.IsMelee(bot.Status.Weapon)) return null;

        CreatureModel best = null;
        float bestDistance = config.botBossAggroRange;
        foreach (CreatureModel boss in creatures)
        {
            if (boss == null || !boss.IsBoss || boss.IsFinished) continue;
            float distance = (boss.Position - position).magnitude - boss.Radius;
            if (distance > bestDistance) continue;
            best = boss;
            bestDistance = distance;
        }
        return best;
    }

    /// <summary>
    /// Boss doğarken canını kalabalığa göre ayarlar: kelimenin canı + her ek canlı oyuncu için
    /// <see cref="GameConfig.bossHealthPerExtraPlayer"/>, en çok kelimenin canının <see cref="GameConfig.bossHealthMaxMultiplier"/>
    /// katı. Boss değilse bir şey yapmaz.
    /// </summary>
    public static void ScaleForPlayers(CreatureModel boss, int alivePlayers, GameConfig config)
    {
        if (boss == null || !boss.IsBoss || config == null) return;
        boss.MakeBoss(ScaledHealth(boss.BossMaxHealth, alivePlayers, config));
    }

    /// <summary>Kalabalığa göre boss canı: taban + ek oyuncu başına ek, tabanın en çok <see cref="GameConfig.bossHealthMaxMultiplier"/> katı.</summary>
    public static int ScaledHealth(int baseHealth, int alivePlayers, GameConfig config)
    {
        int extra = Mathf.Max(0, alivePlayers - 1) * config.bossHealthPerExtraPlayer;
        int cap = Mathf.Max(baseHealth, Mathf.RoundToInt(baseHealth * config.bossHealthMaxMultiplier));
        return Mathf.Min(baseHealth + extra, cap);
    }

    /// <summary>
    /// Saldıran botun boss'un gövdesinden durduğu ek mesafe: ateşli silahı varsa <see cref="GameConfig.botBossShootStandoff"/>
    /// (uzaktan ateş eder), yoksa 0 (yanına gidip yumruklar).
    /// </summary>
    public static float ShootStandoff(PlayerState bot, GameConfig config)
        => bot != null && config != null && bot.Status.HasWeapon && !MeleeRules.IsMelee(bot.Status.Weapon) ? config.botBossShootStandoff : 0f;

    /// <summary>Boss'a vuruş sonrası bekleme: botlar daha seyrek vurur.</summary>
    public static float HitCooldown(PlayerState hitter, GameConfig config)
        => hitter != null && hitter.IsBot ? config.botBossHitCooldownSeconds : config.bossHitCooldownSeconds;

    /// <summary>Boss'u bitirenin ödülü: canı eksikse can, tamsa kalkan.</summary>
    public static void Reward(PlayerState killer, GameConfig config)
    {
        if (killer == null || !killer.IsAlive) return;

        if (killer.Health.Current < killer.Health.Max) killer.Health.Heal(config.bossKillReward);
        else killer.Status.ApplyShield(1, config.shieldDefaultSeconds);
    }

    /// <summary>Boss'un üstündeki yazı (seçili dilde): "Godzilla 7/10".</summary>
    public static string Label(CreatureModel boss)
    {
        if (boss == null || !boss.HasHealthBar) return string.Empty;
        return Label(boss, boss.Word != null ? boss.Word.LocalizedDisplay : Loc.T("boss.default_name"));
    }

    /// <summary>Boss yazısı verilen adla; ağda host adın yerine <see cref="CreatureLabel.NameToken"/> koyar, istemci kendi dilinde doldurur.</summary>
    public static string Label(CreatureModel boss, string name)
    {
        if (boss == null || !boss.HasHealthBar) return string.Empty;
        return $"{name} {boss.BossHealth}/{boss.BossMaxHealth}";
    }
}
