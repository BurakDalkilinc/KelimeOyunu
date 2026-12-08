using NUnit.Framework;
using UnityEngine;

/// <summary>
/// 100 can ve yaralar (Docs/CAN_VE_YARA_PLAN.md): eşik seviyeleri, kan ayarına göre görünüş, iyileşince seviyenin düşmesi,
/// canın 100'ü geçmemesi ve hasar ölçeği (bir vuruş en çok 15 can; anında ölüm hariç).
/// </summary>
public class WoundTests
{
    GameConfig config;

    [SetUp]
    public void SetUp() => config = ScriptableObject.CreateInstance<GameConfig>();

    [TearDown]
    public void TearDown() => Object.DestroyImmediate(config);

    // ---- Seviyeler ----

    [TestCase(100, WoundLevel.None)]
    [TestCase(76, WoundLevel.None)]
    [TestCase(75, WoundLevel.Light)]
    [TestCase(51, WoundLevel.Light)]
    [TestCase(50, WoundLevel.Bad)]
    [TestCase(26, WoundLevel.Bad)]
    [TestCase(25, WoundLevel.Brutal)]
    [TestCase(1, WoundLevel.Brutal)]
    [TestCase(0, WoundLevel.None)]
    [TestCase(-5, WoundLevel.None)]
    public void Level_FollowsThresholds_GhostIsClean(int health, WoundLevel expected)
    {
        Assert.AreEqual(expected, WoundRules.Level(health, config));
    }

    [Test]
    public void Healing_LowersTheLevel_AndShowsBandage()
    {
        var health = new Health(config.startingHealth);
        health.TakeDamage(90);
        WoundLevel before = WoundRules.Level(health.Current, config);
        health.Heal(config.defaultHealAmount);
        WoundLevel after = WoundRules.Level(health.Current, config);

        Assert.AreEqual(WoundLevel.Brutal, before);
        Assert.AreEqual(WoundLevel.Bad, after);
        Assert.IsTrue(WoundRules.Healed(before, after, health.Current));
        Assert.IsFalse(WoundRules.Worsened(before, after));
    }

    [Test]
    public void Dying_IsNotHealing_AndNotATear()
    {
        Assert.IsFalse(WoundRules.Healed(WoundLevel.Brutal, WoundLevel.None, 0), "Hayalete dönüş sargı göstermez");
        Assert.IsFalse(WoundRules.Worsened(WoundLevel.Brutal, WoundLevel.None));
        Assert.IsTrue(WoundRules.Worsened(WoundLevel.None, WoundLevel.Bad));
    }

    [Test]
    public void Health_NeverExceedsStartingHealth()
    {
        var health = new Health(config.startingHealth);
        health.TakeDamage(10);
        health.Heal(config.defaultHealAmount);
        Assert.AreEqual(100, health.Current);
        Assert.AreEqual(100, config.startingHealth);
    }

    // ---- Kan ayarı ----

    [Test]
    public void Full_ShowsBloodAndOrgans()
    {
        WoundLook brutal = WoundRules.Look(WoundLevel.Brutal, BloodMode.Full, config);
        Assert.AreEqual("char_wound_3", brutal.Overlay);
        Assert.IsTrue(brutal.Trail && brutal.Flies && brutal.TearBurst);
        Assert.IsFalse(brutal.HangingArm, "Parçalanınca kol sarkmaz, kopar");
        Assert.IsTrue(WoundRules.Look(WoundLevel.Bad, BloodMode.Full, config).HangingArm, "Kötü yaralıyken kol sarkar");
        Assert.Greater(brutal.LimpDegrees, WoundRules.Look(WoundLevel.Bad, BloodMode.Full, config).LimpDegrees);
        Assert.Greater(brutal.BreathScale, 1f);
        Assert.AreEqual(0f, brutal.Darken);

        WoundLook bad = WoundRules.Look(WoundLevel.Bad, BloodMode.Full, config);
        Assert.IsTrue(bad.Drips);
        Assert.IsFalse(bad.Trail);
        Assert.AreEqual(0f, WoundRules.Look(WoundLevel.Light, BloodMode.Full, config).LimpDegrees, "Hafif yaralı topallamaz");
    }

    [Test]
    public void Cartoon_HasNoBlood_UsesCartoonOverlay()
    {
        WoundLook look = WoundRules.Look(WoundLevel.Brutal, BloodMode.Cartoon, config);
        Assert.AreEqual("char_wound_3c", look.Overlay);
        Assert.IsFalse(look.Drips);
        Assert.IsFalse(look.Trail);
        Assert.IsTrue(look.TearBurst, "Kan yerine yıldız saçılır");
    }

    [Test]
    public void Off_OnlyLimpAndDarken()
    {
        WoundLook look = WoundRules.Look(WoundLevel.Brutal, BloodMode.Off, config);
        Assert.IsNull(look.Overlay);
        Assert.IsFalse(look.Drips || look.Trail || look.Flies || look.HangingArm || look.TearBurst);
        Assert.Greater(look.LimpDegrees, 0f);
        Assert.Greater(look.Darken, WoundRules.Look(WoundLevel.Light, BloodMode.Off, config).Darken);
        Assert.AreEqual(0f, WoundRules.Look(WoundLevel.None, BloodMode.Off, config).Darken);
    }

    [Test]
    public void Clean_HasNoOverlayInAnyMode()
    {
        foreach (BloodMode mode in new[] { BloodMode.Full, BloodMode.Cartoon, BloodMode.Off })
            Assert.IsNull(WoundRules.Look(WoundLevel.None, mode, config).Overlay);
    }

    [Test]
    public void ModeSetting_ClampsAndCycles()
    {
        Assert.AreEqual(BloodMode.Full, WoundRules.ModeFrom(7));
        Assert.AreEqual(BloodMode.Full, WoundRules.ModeFrom(-1));
        Assert.AreEqual(BloodMode.Cartoon, WoundRules.Next(BloodMode.Full));
        Assert.AreEqual(BloodMode.Off, WoundRules.Next(BloodMode.Cartoon));
        Assert.AreEqual(BloodMode.Full, WoundRules.Next(BloodMode.Off));

        var settings = new GameSettings { bloodMode = 9 };
        settings.Clamp();
        Assert.AreEqual((int)BloodMode.Full, settings.bloodMode);
        Assert.AreEqual((int)BloodMode.Full, new GameSettings().bloodMode, "Varsayılan: Tam");
    }

    // ---- Kopan kollar ----

    [TestCase(26, 0)]
    [TestCase(25, 1)]
    [TestCase(11, 1)]
    [TestCase(10, 2)]
    [TestCase(1, 2)]
    [TestCase(0, 0)]
    public void Arms_SeverAtThresholds_GhostIsWhole(int health, int expected)
    {
        Assert.AreEqual(expected, WoundRules.SeveredArms(health, BloodMode.Full, config));
        Assert.AreEqual(expected, WoundRules.SeveredArms(health, BloodMode.Cartoon, config), "Çizgi filmde de kopar (kansız)");
        Assert.AreEqual(0, WoundRules.SeveredArms(health, BloodMode.Off, config), "Kapalı'da kopmaz");
    }

    [Test]
    public void LeftArmGoesFirst_WeaponHandLast()
    {
        Assert.IsFalse(WoundRules.IsArmSevered(PunchAnimation.LeftHand, 0));
        Assert.IsTrue(WoundRules.IsArmSevered(PunchAnimation.LeftHand, 1));
        Assert.IsFalse(WoundRules.IsArmSevered(PunchAnimation.RightHand, 1), "Silah tutan sağ el ikinci sırada");
        Assert.IsTrue(WoundRules.IsArmSevered(PunchAnimation.RightHand, 2));
    }

    [Test]
    public void Punch_UsesTheRemainingHand()
    {
        Assert.AreEqual(PunchAnimation.RightHand, WoundRules.PunchHand(1, false));
        Assert.AreEqual(PunchAnimation.RightHand, WoundRules.PunchHand(1, true), "Sol kol yoksa silahlı el vurur");
        Assert.AreEqual(PunchAnimation.LeftHand, WoundRules.PunchHand(0, true));
        Assert.IsNull(WoundRules.PunchHand(0, false), "Sağlamken sırayla");
    }

    [Test]
    public void Spurts_OnlyWithBlood_AndOnlyWhenSevered()
    {
        Assert.IsTrue(WoundRules.Look(20, BloodMode.Full, config).Spurts);
        Assert.AreEqual(1, WoundRules.Look(20, BloodMode.Full, config).SeveredArms);
        Assert.IsFalse(WoundRules.Look(20, BloodMode.Cartoon, config).Spurts, "Çizgi filmde kan fışkırmaz");
        Assert.IsFalse(WoundRules.Look(40, BloodMode.Full, config).Spurts, "Kol yerindeyken fışkırmaz");
        Assert.AreEqual(2, WoundRules.Look(5, BloodMode.Full, config).SeveredArms);
    }

    [Test]
    public void SeveredArmAndStumpSprites_Exist()
    {
        foreach (string name in new[] { "gib_arm", "gib_arm_c", "wound_stump", "wound_stump_c" })
            Assert.IsNotNull(SpriteLibrary.Get(name), name);
        Assert.Greater(config.woundAmputateHealth, config.woundDoubleAmputateHealth);
    }

    // ---- Yara yeri ve topallama ----

    [Test]
    public void Seed_IsStablePerPlayer()
    {
        Assert.AreEqual(WoundRules.SeedAngle(5), WoundRules.SeedAngle(5));
        Assert.AreEqual(WoundRules.SeedFlip(5), WoundRules.SeedFlip(5));
        bool anyDifferent = false;
        for (int id = 1; id < 20; id++)
            anyDifferent |= WoundRules.SeedAngle(id) != WoundRules.SeedAngle(0) || WoundRules.SeedFlip(id) != WoundRules.SeedFlip(0);
        Assert.IsTrue(anyDifferent, "Karakterlerin yarası farklı yerde");
    }

    [Test]
    public void Limp_OnlyWhileMoving_AndLopsided()
    {
        Assert.AreEqual(0f, WoundRules.LimpTilt(1f, 1f, 10f, 0f));
        Assert.AreEqual(0f, WoundRules.LimpTilt(1f, 1f, 0f, 1f));
        float up = WoundRules.LimpTilt(Mathf.PI * 0.5f, 1f, 10f, 1f);
        float down = WoundRules.LimpTilt(Mathf.PI * 1.5f, 1f, 10f, 1f);
        Assert.AreEqual(10f, up, 1e-4f);
        Assert.Less(Mathf.Abs(down), Mathf.Abs(up), "Sakat bacağa basınca daha çok yatar");
    }

    [Test]
    public void OverlaySprites_Exist()
    {
        foreach (string name in new[] { "char_wound_1", "char_wound_2", "char_wound_3", "char_wound_1c", "char_wound_2c",
                                        "char_wound_3c", WoundRules.BandageOverlay })
        {
            Sprite[] slices = StackLibrary.Get(name);
            Assert.IsNotNull(slices, name);
            Assert.AreEqual(StackLibrary.Get("char").Length, slices.Length, name + ": gövdeyle aynı dilim sayısı");
        }
    }

    // ---- Denge dönüşümü ----

    [Test]
    public void Hits_AreSmall_ManyNeededToKill()
    {
        var health = new Health(config.startingHealth);
        for (int i = 0; i < 6; i++) health.TakeDamage(15);
        Assert.IsFalse(health.IsDead, "6 ağır vuruş (90) öldürmez");
        health.TakeDamage(15);
        Assert.IsTrue(health.IsDead, "7. ağır vuruş öldürür");

        var light = new Health(config.startingHealth);
        for (int i = 0; i < 9; i++) light.TakeDamage(10);
        Assert.IsFalse(light.IsDead, "9 hafif vuruş öldürmez");
        light.TakeDamage(10);
        Assert.IsTrue(light.IsDead, "10. hafif vuruş öldürür");
    }

    [Test]
    public void Words_UseHundredHealthScale()
    {
        var asset = Resources.Load<TextAsset>("Data/words");
        Assert.IsNotNull(asset);
        var file = JsonUtility.FromJson<WordFile>(asset.text);
        foreach (WordEntry word in file.words)
        {
            if (word.stats == null) continue;
            int damage = Mathf.RoundToInt(word.stats.damage);
            Assert.IsTrue(damage == 0 || damage == 10 || damage == 15 || damage >= config.startingHealth,
                          word.id + ": hasar 0, 10, 15 ya da anında ölüm olmalı (" + damage + ")");
            int heal = Mathf.RoundToInt(word.stats.heal);
            Assert.IsTrue(heal == 0 || heal == config.defaultHealAmount, word.id + ": iyileşme 34 olmalı (" + heal + ")");
        }
    }

    [Test]
    public void Config_LowHealthAndRewardsOnNewScale()
    {
        foreach (int damage in new[] { config.terrainFireDamage, config.lavaDamage, config.chasmFallDamage, config.freezingWaterDamage,
                                       config.quicksandDamage, config.cactusDamage, config.bossHitDamage, config.vehicleCrashDamage })
            Assert.LessOrEqual(damage, 15, "Bir vuruş en çok 15 can götürür");
        Assert.AreEqual(25, config.lowHealthThreshold);
        Assert.AreEqual(34, config.reviveHealth);
        Assert.AreEqual(34, config.bossKillReward);
        Assert.IsTrue(HitFeelMath.IsLowHealth(25, 100, config.lowHealthThreshold));
        Assert.IsFalse(HitFeelMath.IsLowHealth(26, 100, config.lowHealthThreshold));
    }
}
