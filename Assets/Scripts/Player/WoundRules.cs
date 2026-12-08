using UnityEngine;

/// <summary>
/// Yaraların düz hesapları (yalnızca görüntü; canın kendisi ekranda yazmaz): can → yara seviyesi (75/50/25 eşikleri),
/// seviye + kan ayarı → görünüş (yara resmi, kan damlası, kan izi, sinek, sarkan kol, topallama, ağır nefes, kararma),
/// eşik geçişleri (yırtılma, iyileşince sargı) ve oyuncu kimliğinden tohumlanan yara yeri. Unity sahnesine bağlı değildir,
/// EditMode testleriyle denenir.
/// </summary>
public static class WoundRules
{
    /// <summary>Yara katmanlarının adı (Resources/Stacks/char_wound_N.png; çizgi film için sonuna "c").</summary>
    public const string OverlayPrefix = "char_wound_";
    public const string CartoonSuffix = "c";

    /// <summary>İyileşince kısa süre görünen sargı katmanı.</summary>
    public const string BandageOverlay = "char_wound_bandage";

    /// <summary>
    /// Yara yerinin dönebileceği açılar (derece): her karakter kimliğine göre birini alır, hep aynısını. Küçük tutulur ki yanaktaki
    /// bant ve gözün altındaki morluk yüzden kopmasın; asıl çeşit aynalamadan (<see cref="SeedFlip"/>: açık yara sağda ya da solda) gelir.
    /// </summary>
    static readonly float[] SeedAngles = { -16f, -8f, 0f, 8f, 16f, -24f, 24f };

    /// <summary>Can → yara seviyesi. Can 0 (hayalet) ya da altı temizdir; en yüksek candan fazlası da temizdir.</summary>
    public static WoundLevel Level(int health, int lightAt, int badAt, int brutalAt)
    {
        if (health <= 0) return WoundLevel.None;
        if (health <= brutalAt) return WoundLevel.Brutal;
        if (health <= badAt) return WoundLevel.Bad;
        if (health <= lightAt) return WoundLevel.Light;
        return WoundLevel.None;
    }

    /// <summary>Can → yara seviyesi, eşikler ayar dosyasından.</summary>
    public static WoundLevel Level(int health, GameConfig config)
    {
        return Level(health, config.woundLightHealth, config.woundBadHealth, config.woundBrutalHealth);
    }

    /// <summary>Ayar dosyasındaki sayıyı kan ayarına çevirir; tanınmayan değer "Tam" olur.</summary>
    public static BloodMode ModeFrom(int value)
    {
        return value >= (int)BloodMode.Full && value <= (int)BloodMode.Off ? (BloodMode)value : BloodMode.Full;
    }

    /// <summary>Ayarlardaki düğmeye basınca sıradaki kan ayarı: Tam → Çizgi film → Kapalı → Tam.</summary>
    public static BloodMode Next(BloodMode mode) => (BloodMode)(((int)ModeFrom((int)mode) + 1) % 3);

    /// <summary>Seviyenin yara resmi; Kapalı'da ya da temizken null.</summary>
    public static string OverlayName(WoundLevel level, BloodMode mode)
    {
        if (level == WoundLevel.None || mode == BloodMode.Off) return null;
        string name = OverlayPrefix + (int)level;
        return mode == BloodMode.Cartoon ? name + CartoonSuffix : name;
    }

    /// <summary>Seviyenin ve kan ayarının bütün görünüşü.</summary>
    public static WoundLook Look(WoundLevel level, BloodMode mode, GameConfig config)
    {
        bool bad = level >= WoundLevel.Bad;
        bool brutal = level == WoundLevel.Brutal;
        bool full = mode == BloodMode.Full;
        bool shown = mode != BloodMode.Off;
        return new WoundLook
        {
            Overlay = OverlayName(level, mode),
            TearBurst = shown && level != WoundLevel.None,
            Drips = full && level == WoundLevel.Bad,
            Trail = full && brutal,
            Flies = shown && brutal,
            HangingArm = shown && level == WoundLevel.Bad,
            SeveredArms = 0, // Cana bağlı: Look(health, ...) doldurur
            Spurts = false,
            LimpDegrees = brutal ? config.woundLimpDegreesBrutal : bad ? config.woundLimpDegreesBad : 0f,
            BreathScale = shown && brutal ? config.woundHeavyBreath : 1f,
            Darken = mode == BloodMode.Off ? Mathf.Clamp01((int)level * config.woundDarkenPerLevel) : 0f,
        };
    }

    /// <summary>Can + kan ayarı → bütün görünüş, kopan kollar dahil.</summary>
    public static WoundLook Look(int health, BloodMode mode, GameConfig config)
    {
        WoundLook look = Look(Level(health, config), mode, config);
        look.SeveredArms = SeveredArms(health, mode, config);
        look.Spurts = mode == BloodMode.Full && look.SeveredArms > 0;
        return look;
    }

    /// <summary>
    /// Kaç kol kopmuş: can <see cref="GameConfig.woundAmputateHealth"/> ve altında sol kol, <see cref="GameConfig.woundDoubleAmputateHealth"/>
    /// ve altında iki kol. Hayalet (can 0) ve "Kapalı" ayarı 0. İyileşince kol geri gelir (çizgi film mantığı, sargıyla).
    /// </summary>
    public static int SeveredArms(int health, BloodMode mode, GameConfig config)
    {
        if (health <= 0 || mode == BloodMode.Off) return 0;
        if (health <= config.woundDoubleAmputateHealth) return 2;
        if (health <= config.woundAmputateHealth) return 1;
        return 0;
    }

    /// <summary>Kol (0 sol, 1 sağ) kopmuş mu? Önce sol kopar, sonra sağ (silah tutan el en son gider).</summary>
    public static bool IsArmSevered(int hand, int severedArms)
    {
        return hand == PunchAnimation.LeftHand ? severedArms >= 1 : severedArms >= 2;
    }

    /// <summary>
    /// Yumruğu hangi el atar: kopmamış olan (sol koptuysa hep sağ). null = sırayla; iki kol da koptuysa da null: el görünmez,
    /// "pat" yıldızı güdükten çıkar.
    /// </summary>
    public static int? PunchHand(int severedArms, bool holdingWeapon)
    {
        if (severedArms >= 2) return null;
        if (severedArms == 1) return PunchAnimation.RightHand;
        return holdingWeapon ? PunchAnimation.LeftHand : (int?)null;
    }

    /// <summary>Yara kötüleşti mi (yırtılma efekti ve sesi)?</summary>
    public static bool Worsened(WoundLevel before, WoundLevel after) => after > before && after != WoundLevel.None;

    /// <summary>İyileşerek yara azaldı mı (sargı görünür, sonra kaybolur)? Ölüm (hayalete dönüş) iyileşme sayılmaz.</summary>
    public static bool Healed(WoundLevel before, WoundLevel after, int health) => health > 0 && after < before;

    /// <summary>Yara katmanının ek dönüşü (derece): oyuncu kimliğinden; her karakterde başka yerde ama hep aynı yerde.</summary>
    public static float SeedAngle(int playerId)
    {
        int index = (int)((uint)(playerId * 7919 + 13) % (uint)SeedAngles.Length);
        return SeedAngles[index];
    }

    /// <summary>Yara katmanı aynalansın mı (sol/sağ yan): oyuncu kimliğinden.</summary>
    public static bool SeedFlip(int playerId) => ((uint)(playerId * 104729 + 7) / 3u) % 2u == 1u;

    /// <summary>
    /// Topallama açısı: yürüme evresinin <paramref name="speed"/> katı hızında, bir yana daha çok yatan aksak salınım.
    /// <paramref name="moving"/> 0-1 yürüme payı; dururken 0.
    /// </summary>
    public static float LimpTilt(float walkPhase, float speed, float degrees, float moving)
    {
        if (degrees <= 0f || moving <= 0f) return 0f;
        float s = Mathf.Sin(walkPhase * speed);
        float lopsided = s > 0f ? s : s * 0.35f; // Sakat bacağa basınca çok, sağlama basınca az yatar
        return lopsided * degrees * Mathf.Clamp01(moving);
    }
}
