using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Bir yaratığı bir kare ilerletir: türüne göre doğru <see cref="CreatureModel"/> adımını seçer
/// (yumruk uyarır, mıknatıs çeker, kapibara korur, tuzak bekler, bulut alanı takip eder, diğerleri kovalar) ve vurulanları fırlatır.
/// Tek kişilik sahnede <see cref="CreatureView"/>, ağ maçında host'taki simülasyon bunu çağırır; kural tek yerde kalır.
/// Düz C# sınıfı, test edilebilir.
/// </summary>
public static class CreatureDriver
{
    static readonly IReadOnlyList<DangerZone> NoDangers = new List<DangerZone>();

    /// <summary>
    /// <paramref name="hits"/> yeniden kullanılan geçici listedir (her çağrıda temizlenir).
    /// <paramref name="wanderBrain"/> yalnızca hedefsiz ("???") yaratık için gerekir.
    /// <paramref name="creatures"/> sahnedeki bütün yaratıklardır: mermi değdiği öldürülebilir yaratığı ("killable") öldürür,
    /// karıştırıcı (ohio) onları dönüştürür. Yalnızca bu ikisi için gerekir (<see cref="NeedsCreatureList"/>).
    /// </summary>
    /// <summary>Bu yaratığın ilerlemesi sahnedeki yaratık listesini istiyor mu? (Mermi ve karıştırıcı.)</summary>
    public static bool NeedsCreatureList(CreatureModel model) => model != null && (model.IsProjectile || model.IsShuffler);

    public static void Advance(CreatureModel model, float dt, ICreatureWorld world, GameConfig config,
                               List<CreatureHit> hits, BotBrain wanderBrain, IEnumerable<CreatureModel> creatures = null)
    {
        // Mermi düz uçar, değdiği ilk rakibe (ya da öldürülebilir yaratığa) vurur.
        if (model.IsProjectile)
        {
            bool flying = !model.IsFinished;
            PlayerState shot = model.TickProjectile(dt, world, config.playerRadius, creatures);
            if (shot != null) shot.Status.MarkPushed(model.Cause, config.pushCreditSeconds); // Vurulup lava düşen: ölüm atana
            if (shot != null && model.PlayerPushDistance > 0f) world.TryApplyKnockback(shot.Id, model.LastHit.Knockback); // Kutu silahı iter
            else if (shot != null && config.bulletHitPush > 0f && model.Velocity.sqrMagnitude > 0.0001f)
                world.TryApplyKnockback(shot.Id, model.Velocity.normalized * config.bulletHitPush); // Vurulan atış yönünde biraz itilir
            if (flying && (shot != null || model.StruckCreature) && model.Owner != null) ShotEvents.RaiseHit(model.Owner.Id); // Atanın nişangâhında X
            if (model.KilledCreature != null && model.KilledCreature.HasHealthBar) BossRules.Reward(model.Owner, config); // Tehdidi/boss'u bitiren ödül alır
            return;
        }

        // Boss zamanla erir: kimse vurmasa da sonsuza dek sürmez (eriyerek biterse ödül yok).
        if (model.IsBoss && model.DecayBoss(dt, config.bossDecayPercentPerSecond)) return;

        // Casus kuş yaşadıkça herkesi açığa çıkarır (kendisi kovalamaya/gezinmeye devam eder).
        if (model.Reveals) model.RevealPlayers(world, config.revealLingerSeconds);

        // Karıştırıcı (ohio) yerinde durur; aralıklarla haritadaki yaratıkları başka yaratıklara dönüştürür.
        if (model.IsShuffler)
        {
            ShuffleRules.Tick(model, dt, creatures, config);
            return;
        }

        // Martı elinde eşya olana yönelir, değince kapıp kaçar; bober hedefinin önüne kütük duvar diker.
        if (model.IsThief) ThiefRules.Tick(model, world, config);
        if (model.IsBuilder) BuilderRules.Tick(model, dt, world, config);

        // Sığınak (kapibara) yerinde oturur; yanındakilere hasar işlemez. Hedefi olmasa da süresi dolana kadar kalır.
        if (model.IsSanctuary)
        {
            model.TickSanctuary(dt, world, config.sanctuaryLingerSeconds);
            return;
        }

        if (model.Target == null)
        {
            if (wanderBrain == null) return;
            Vector2 direction = wanderBrain.Think(dt, model.Position, NoDangers);
            model.Wander(direction, dt);
            return;
        }

        // Anında vuran yaratık (yumruk) koşmaz: uyarı verir, süre dolunca alanındaki herkese vurur.
        if (model.IsStrike)
        {
            hits.Clear();
            model.TickStrike(dt, world, config.playerRadius, hits);
            Knock(world, hits, model.Cause, config);
            return;
        }

        // Mıknatıs arenanın merkezinde durur ve hedefi çeker.
        if (model.IsPull)
        {
            model.TickPull(dt);
            return;
        }

        // Tuzak (muz kabuğu) yerinde bekler; yarıçapına giren herkesi etkiler ve kaybolur.
        if (model.IsTrap)
        {
            hits.Clear();
            model.TickTrap(dt, world, config.playerRadius, hits);
            Knock(world, hits, model.Cause, config);
            return;
        }

        // Sürekli alan yaratığı (bulut): hedefi yavaşça takip eder, içindeki herkesi etkiler.
        if (model.IsArea)
        {
            model.TickArea(dt, world, config.playerRadius);
            return;
        }

        bool hasTarget = world.TryGetPosition(model.Target.Id, out Vector2 targetPosition);
        bool hitSomeone = model.Tick(dt, hasTarget ? targetPosition : model.Position, config.playerRadius, config.creatureHitCooldownSeconds);

        if (hitSomeone && model.LastHit.Knockback != Vector2.zero)
        {
            world.TryApplyKnockback(model.LastHit.Player.Id, model.LastHit.Knockback);
            model.LastHit.Player.Status.MarkPushed(model.Cause, config.pushCreditSeconds); // Fırlatılıp lava düşen: ölüm yazana
        }
    }

    static void Knock(ICreatureWorld world, List<CreatureHit> hits, DamageCause cause, GameConfig config)
    {
        foreach (CreatureHit hit in hits)
        {
            world.TryApplyKnockback(hit.Player.Id, hit.Knockback);
            if (hit.Knockback != Vector2.zero) hit.Player.Status.MarkPushed(cause, config.pushCreditSeconds); // Fırlatılıp lava düşen: ölüm yazana
        }
    }
}
