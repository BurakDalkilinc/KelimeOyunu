using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Silah kutusu kuralları ("counter.crates": sığınaksız büyük tehditler). Tehdit başlayınca haritaya oyuncuların üçte biri kadar
/// kutu paraşütle iner; üstüne yürüyen açar ve içinden rastgele bir menzilli silah çıkar (havuz etiketten: "weapon", yakın dövüş değil).
/// Kutu silahı "tehdit silahıdır": tehdide tam hasar verir, oyuncuya can götürmez, yalnızca iter; sınırlı mermisi vardır ve
/// tehdit bitince elden kaybolur. Kutular <see cref="WeaponDropField"/>'ın içinde yerdeki silahlar gibi yaşar.
/// Hesaplar host'ta yapılır. Düz C# sınıfı, test edilebilir.
/// </summary>
public static class WeaponCrateRules
{
    /// <summary>
    /// Kutudan çıkabilecek silahlar: "weapon" etiketli, küresel olmayan, menzilli (yakın dövüş değil) kelimeler.
    /// Kelimeye özel liste yok; yeni silah kelimesi JSON'a eklenince havuza kendiliğinden girer.
    /// </summary>
    public static List<WordEntry> BuildPool(IEnumerable<WordEntry> words)
    {
        var pool = new List<WordEntry>();
        if (words == null) return pool;

        foreach (WordEntry word in words)
        {
            if (word == null || !word.HasTag("weapon") || word.scope == WordEntry.ScopeGlobal) continue;
            if (MeleeRules.IsMelee(word)) continue; // Nişan çizgisi ve mermi itişi menzilli silah içindir
            pool.Add(word);
        }
        return pool;
    }

    /// <summary>Kaç kutu iner: hayattaki oyuncuların <see cref="GameConfig.weaponCrateRatio"/> oranı (aşağı), en az <see cref="GameConfig.weaponCrateMin"/>.</summary>
    public static int GetCount(int alivePlayers, GameConfig config)
    {
        return Mathf.Max(config.weaponCrateMin, Mathf.FloorToInt(Mathf.Max(0, alivePlayers) * config.weaponCrateRatio));
    }

    /// <summary>
    /// Kutuları <paramref name="field"/>'a yerleştirir: yerleri ve içlerindeki silah <paramref name="random"/>'dan seçilir.
    /// <paramref name="crate"/> kutuları düşüren tehdittir (silah onunla işaretlenir). Havuz boşsa kutu inmez. Yerleşen kutu sayısını döner.
    /// </summary>
    public static int Place(WeaponDropField field, IReadOnlyList<WordEntry> pool, object crate, int alivePlayers, ArenaBounds arena,
                            GameConfig config, System.Random random, System.Func<Vector2, bool> isBlockedPoint)
    {
        if (field == null || pool == null || pool.Count == 0 || crate == null) return 0;

        int count = GetCount(alivePlayers, config);
        List<Vector2> positions = ZonePlacement.Pick(arena, count, config.safeZoneEdgeMargin, config.weaponCrateSeparation, random, isBlockedPoint);
        foreach (Vector2 position in positions)
        {
            WordEntry weapon = pool[random.Next(pool.Count)];
            field.Add(new WeaponDrop(weapon, position, config.weaponCrateOpenRadius, config.weaponCrateFallSeconds, crate));
        }
        return positions.Count;
    }

    /// <summary>
    /// Kutudan çıkan silahı oyuncunun envanterine koyar: <see cref="GameConfig.crateWeaponAmmo"/> atış (yedeksiz), tehdit bitene dek.
    /// Yuvalar doluysa kutu açılmaz (bkz. <see cref="WeaponDropField.CanPickUp(PlayerState, WordEntry, object)"/>).
    /// </summary>
    public static void Arm(PlayerState player, WordEntry weapon, GameConfig config, object crate)
    {
        if (player == null || weapon == null || config == null) return;
        player.Status.ArmWeapon(weapon, config.crateWeaponAmmo, config.crateWeaponMaxSeconds, crate);
    }

    /// <summary>Tehdit bitti: <paramref name="crate"/>'in kutularından çıkan silahları herkesin elinden alır. Alınan silah sayısını döner.</summary>
    public static int DisarmAll(IPlayerLocator world, object crate)
    {
        if (world == null || crate == null) return 0;

        int count = 0;
        foreach (PlayerState player in world.Players)
            if (player != null && player.Status.DropCrateWeapon(crate)) count++;
        return count;
    }

    /// <summary>Kutu silahının mermisi vurduğu oyuncuyu merminin yönünde itişin <see cref="GameConfig.crateWeaponPushFactor"/> oranı kadar iter.</summary>
    public static Vector2 Push(Vector2 velocity, GameConfig config)
    {
        if (config == null || velocity.sqrMagnitude < 0.000001f) return Vector2.zero;
        return velocity.normalized * (config.shoveDistance * config.crateWeaponPushFactor);
    }
}
