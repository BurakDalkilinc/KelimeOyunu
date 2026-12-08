using NUnit.Framework;
using UnityEngine;

/// <summary>Grafik kalitesi: seviyeye göre ışık sınırı, post-processing, bloom, gölge, parçacık; ilk açılışta otomatik seçim; ayar kaydı.</summary>
public class GraphicsQualityTests
{
    GameConfig config;

    [SetUp]
    public void SetUp() => config = ScriptableObject.CreateInstance<GameConfig>();

    [TearDown]
    public void TearDown() => Object.DestroyImmediate(config);

    [Test]
    public void Low_IsTheOldFlatLook()
    {
        Assert.AreEqual(0, GraphicsQualityRules.MaxLights(GraphicsQuality.Low, config));
        Assert.IsFalse(GraphicsQualityRules.Lighting(GraphicsQuality.Low));
        Assert.IsFalse(GraphicsQualityRules.PostProcessing(GraphicsQuality.Low));
        Assert.IsFalse(GraphicsQualityRules.Bloom(GraphicsQuality.Low, true));
        Assert.IsFalse(GraphicsQualityRules.SoftShadows(GraphicsQuality.Low));
        Assert.AreEqual(0f, GraphicsQualityRules.ParticleScale(GraphicsQuality.Low, config), 0.0001f);
    }

    [Test]
    public void Medium_LimitedLightsNoBloom()
    {
        int medium = GraphicsQualityRules.MaxLights(GraphicsQuality.Medium, config);
        int high = GraphicsQualityRules.MaxLights(GraphicsQuality.High, config);

        Assert.Greater(medium, 0);
        Assert.Less(medium, high);
        Assert.IsTrue(GraphicsQualityRules.PostProcessing(GraphicsQuality.Medium));
        Assert.IsFalse(GraphicsQualityRules.Bloom(GraphicsQuality.Medium, true), "Orta'da bloom yok");
    }

    [Test]
    public void High_EverythingButBloomFollowsTheSetting()
    {
        Assert.AreEqual(config.maxDynamicLights, GraphicsQualityRules.MaxLights(GraphicsQuality.High, config));
        Assert.IsTrue(GraphicsQualityRules.Bloom(GraphicsQuality.High, true));
        Assert.IsFalse(GraphicsQualityRules.Bloom(GraphicsQuality.High, false), "Oyuncu parlamayı kapatabilir");
        Assert.AreEqual(1f, GraphicsQualityRules.ParticleScale(GraphicsQuality.High, config), 0.0001f);
    }

    [Test]
    public void MediumLightLimit_NeverAboveHigh()
    {
        config.maxDynamicLights = 4;
        config.maxDynamicLightsMedium = 10;

        Assert.AreEqual(4, GraphicsQualityRules.MaxLights(GraphicsQuality.Medium, config));
    }

    [Test]
    public void Next_CyclesLowMediumHigh()
    {
        Assert.AreEqual(GraphicsQuality.Medium, GraphicsQualityRules.Next(GraphicsQuality.Low));
        Assert.AreEqual(GraphicsQuality.High, GraphicsQualityRules.Next(GraphicsQuality.Medium));
        Assert.AreEqual(GraphicsQuality.Low, GraphicsQualityRules.Next(GraphicsQuality.High));
    }

    [Test]
    public void FromInt_UnknownIsMedium()
    {
        Assert.AreEqual(GraphicsQuality.Low, GraphicsQualityRules.FromInt(0));
        Assert.AreEqual(GraphicsQuality.Medium, GraphicsQualityRules.FromInt(1));
        Assert.AreEqual(GraphicsQuality.High, GraphicsQualityRules.FromInt(2));
        Assert.AreEqual(GraphicsQuality.Medium, GraphicsQualityRules.FromInt(GraphicsQualityRules.Unset));
        Assert.AreEqual(GraphicsQuality.Medium, GraphicsQualityRules.FromInt(9));
    }

    [Test]
    public void AutoPick_ByGraphicsCard()
    {
        Assert.AreEqual(GraphicsQuality.Low, GraphicsQualityRules.AutoPick(1024, 50, config), "Az bellek → Düşük");
        Assert.AreEqual(GraphicsQuality.Medium, GraphicsQualityRules.AutoPick(2048, 50, config));
        Assert.AreEqual(GraphicsQuality.High, GraphicsQualityRules.AutoPick(8192, 50, config), "Güçlü kart → Yüksek");
        Assert.AreEqual(GraphicsQuality.Low, GraphicsQualityRules.AutoPick(8192, 35, config), "Eski shader düzeyi → Düşük");
        Assert.AreEqual(GraphicsQuality.Medium, GraphicsQualityRules.AutoPick(0, 0, config), "Bilinmiyorsa Orta");
    }

    [Test]
    public void Settings_DefaultIsUnsetAndBloomOn_RoundTrips()
    {
        var settings = new GameSettings();
        Assert.AreEqual(GraphicsQualityRules.Unset, settings.graphicsQuality, "İlk açılışta otomatik seçilsin");
        Assert.IsTrue(settings.bloom);

        settings.graphicsQuality = (int)GraphicsQuality.High;
        settings.bloom = false;
        GameSettings back = SettingsStorage.FromJson(SettingsStorage.ToJson(settings));

        Assert.AreEqual((int)GraphicsQuality.High, back.graphicsQuality);
        Assert.IsFalse(back.bloom);
    }

    [Test]
    public void Settings_InvalidQualityBecomesUnset()
    {
        var settings = new GameSettings { graphicsQuality = 7 };
        settings.Clamp();
        Assert.AreEqual(GraphicsQualityRules.Unset, settings.graphicsQuality);

        settings.graphicsQuality = -5;
        settings.Clamp();
        Assert.AreEqual(GraphicsQualityRules.Unset, settings.graphicsQuality);
    }
}
