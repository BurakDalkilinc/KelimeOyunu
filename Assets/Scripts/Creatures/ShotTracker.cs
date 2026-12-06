using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Maçtaki atıcıların isabet durumu: her oyuncunun nişan açılması (<see cref="ShotSpread"/>) ve her botun tepki süresi
/// (<see cref="BotAim"/>). Menzilli atışın kuralı tek yerdedir (<see cref="TryShoot"/>): hakkı harcar, sapmayı host'un rastgelesiyle
/// uygular, mermiyi kurar ve geri tepmeyi hesaplar. Tek kişilik sahne (<see cref="MatchBootstrap"/>) ve ağ maçı (<see cref="NetMatchSim"/>)
/// aynı sınıfı kullanır. Düz C# sınıfı, test edilebilir.
/// </summary>
public class ShotTracker
{
    readonly GameConfig config;
    readonly System.Random random;
    readonly Dictionary<int, ShotSpread> spreads = new Dictionary<int, ShotSpread>();
    readonly Dictionary<int, BotAim> botAims = new Dictionary<int, BotAim>();

    public ShotTracker(GameConfig config, System.Random random)
    {
        this.config = config;
        this.random = random ?? new System.Random(0);
    }

    /// <summary>Oyuncunun isabet durumu (yoksa kurulur).</summary>
    public ShotSpread SpreadOf(int playerId)
    {
        if (!spreads.TryGetValue(playerId, out ShotSpread spread))
        {
            spread = new ShotSpread();
            spreads[playerId] = spread;
        }
        return spread;
    }

    /// <summary>Botun nişan durumu (yoksa kurulur).</summary>
    public BotAim BotAimOf(int playerId)
    {
        if (!botAims.TryGetValue(playerId, out BotAim aim))
        {
            aim = new BotAim(new System.Random(random.Next()));
            botAims[playerId] = aim;
        }
        return aim;
    }

    /// <summary>Açılmalar toparlanır, botların tepki süreleri dolar.</summary>
    public void Tick(float dt)
    {
        foreach (ShotSpread spread in spreads.Values) spread.Tick(dt, config);
        foreach (BotAim aim in botAims.Values) aim.Tick(dt);
    }

    /// <summary>
    /// Tetik: yeni basışta her silah ateş eder; basılı tutulurken yalnızca otomatik ("automatic") silah seri atar.
    /// </summary>
    public static bool TriggerAllows(WordEntry weapon, bool newPress) => newPress || WeaponFire.IsAutomatic(weapon);

    /// <summary>Bot hedefini (yaratık ya da oyuncu) yeterince süredir görüyor mu? Hedef yoksa ya da değiştiyse bekleme yeniden başlar.</summary>
    public bool BotReady(int botId, object target) => BotAimOf(botId).Ready(target, config);

    /// <summary>
    /// Menzilli atış: silahın atış hızı dolmadıysa false. Dolduysa bir atış harcar, nişan yönünü silahın sapması + açılma + (koşuyorsa)
    /// koşu cezası + (bot ise) bot hatası kadar rastgele saptırır, açılmayı büyütür, mermiyi ve geri tepmeyi kurar.
    /// Yakın dövüş silahı için çağrılmaz (bkz. <see cref="MeleeRules"/>).
    /// </summary>
    public bool TryShoot(PlayerState shooter, Vector2 from, Vector2 aim, bool moving, bool bot, ArenaBounds arena, out ShotResult result)
    {
        result = default;
        if (shooter == null || !shooter.Status.HasWeapon) return false;

        bool fromCrate = shooter.Status.IsCrateWeapon; // Son atışta silah düşer: önce sor
        WordEntry held = shooter.Status.Weapon;
        if (!shooter.Status.TryUseWeaponShot(WeaponFire.FireInterval(held, config), out WordEntry weapon)) return false;

        ShotSpread spread = SpreadOf(shooter.Id);
        spread.Moving = moving;
        float maxDegrees = spread.Current(weapon, moving, config) + (bot ? BotAim.ErrorDegrees(config) : 0f);
        Vector2 direction = ShotSpread.Deviate(aim, maxDegrees, random);
        spread.OnShot(config);

        result = new ShotResult
        {
            Direction = direction,
            Weapon = weapon,
            Recoil = Recoil.Push(direction, weapon, config),
            Projectile = WeaponFire.Build(shooter, weapon, from, direction, config, arena, fromCrate),
        };
        return true;
    }
}
