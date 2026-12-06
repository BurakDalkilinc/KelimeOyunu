using UnityEngine;

/// <summary>
/// "weapon": yazana bir silah verir. Silahı tutan oyuncu sol tıkla fareye doğru ateş eder (Boşluk itiş olarak kalır; "Fareyle nişan"
/// kapalıysa Boşluk baktığı yöne ateş eder). Mermi nişan yönünden silahın sapması ("stats.spread") kadar sapıp düz uçar ve değdiği ilk rakibe kelimenin "stats.damage" kadar hasar verir (kalkan engeller, tahta duvar durdurur).
/// Silah süreyle yok olmaz, envanterde (3 yuva) kalır: şarjör "stats.magazine", yedek "stats.reserve", R ile doldurulur, yedek de bitince
/// silah boş kalır ve yerdeki mermi kutusuyla dolar (bkz. <see cref="WeaponInventory"/>, <see cref="AmmoBoxRules"/>).
/// Mermi hızı "stats.speed", mermi büyüklüğü "stats.radius" (bkz. <see cref="WeaponFire"/>).
/// </summary>
public class WeaponTag : ITagBehaviour, ISelfEffectTag
{
    public string Tag => "weapon";

    public void Configure(CreatureModel creature, SpawnContext context) { }

    public void ApplySelf(SelfEffectContext context)
    {
        Arm(context.Writer, context.Word, context.Config);
    }

    /// <summary>
    /// Oyuncunun envanterine <paramref name="weapon"/> kelimesinin silahını koyar (şarjör, yedek ve doldurma süresi kelimeden).
    /// Yazana verilen silah ve yerden kapılan silah (<see cref="WeaponDropField"/>) aynı hesabı kullanır.
    /// </summary>
    public static void Arm(PlayerState player, WordEntry weapon, GameConfig config)
    {
        if (player == null || weapon == null) return;
        player.Status.ArmWeapon(CreateSlot(weapon, config));
    }

    /// <summary>
    /// Kelimenin tam dolu silahı: şarjör "stats.magazine" (yazmıyorsa "stats.count", o da yoksa 1), yedek "stats.reserve", yedek sınırı
    /// yedeğin <see cref="GameConfig.ammoReserveCapFactor"/> katı, doldurma "stats.reloadSeconds" (yazmıyorsa
    /// <see cref="GameConfig.weaponDefaultReloadSeconds"/>). Yakın dövüş silahının mermisi yoktur.
    /// </summary>
    public static WeaponSlot CreateSlot(WordEntry weapon, GameConfig config)
    {
        WordStats stats = weapon.stats;
        int magazine = stats != null && stats.magazine > 0 ? stats.magazine : stats != null && stats.count > 0 ? stats.count : 1;
        int reserve = stats != null ? Mathf.Max(0, stats.reserve) : 0;
        float reload = stats != null && stats.reloadSeconds > 0f ? stats.reloadSeconds : config != null ? config.weaponDefaultReloadSeconds : 1.5f;
        float capFactor = config != null ? config.ammoReserveCapFactor : 1f;
        return new WeaponSlot
        {
            Word = weapon,
            Magazine = magazine,
            MagazineSize = magazine,
            Reserve = reserve,
            ReserveCap = Mathf.Max(reserve, Mathf.CeilToInt(reserve * capFactor)),
            ReloadSeconds = reload,
        };
    }
}
