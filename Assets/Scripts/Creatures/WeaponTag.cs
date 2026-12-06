/// <summary>
/// "weapon": yazana bir silah verir. Silahı tutan oyuncu sol tıkla fareye doğru ateş eder (Boşluk itiş olarak kalır; "Fareyle nişan"
/// kapalıysa Boşluk baktığı yöne ateş eder). Mermi nişan yönünden silahın sapması ("stats.spread") kadar sapıp düz uçar ve değdiği ilk rakibe kelimenin "stats.damage" kadar hasar verir (kalkan engeller, tahta duvar durdurur).
/// Atış sayısı "stats.count" (yazmıyorsa 1), silahın elde kalma süresi "stats.duration" (yazmıyorsa GameConfig'teki varsayılan).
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
    /// Oyuncunun eline <paramref name="weapon"/> kelimesinin silahını verir (atış sayısı ve süre kelimeden).
    /// Yazana verilen silah ve yerden kapılan silah (<see cref="WeaponDropField"/>) aynı hesabı kullanır.
    /// </summary>
    public static void Arm(PlayerState player, WordEntry weapon, GameConfig config)
    {
        if (player == null || weapon == null) return;

        WordStats stats = weapon.stats;
        int shots = stats != null && stats.count > 0 ? stats.count : 1;
        float seconds = stats != null && stats.duration > 0f ? stats.duration
                      : config != null ? config.weaponDefaultSeconds : 15f;

        player.Status.ArmWeapon(weapon, shots, seconds);
    }
}
