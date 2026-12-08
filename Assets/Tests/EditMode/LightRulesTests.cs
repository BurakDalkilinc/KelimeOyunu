using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;

/// <summary>
/// Işık ve atmosfer kuralları: etiket → ışık eşlemesi, olay ışıkları, harita/tehdit → ortam havası (gece okunur kalır),
/// parlaklık (flaş, karanlık), ışık bütçesi seçimi ve lights.json verisinin oyunla tutarlılığı.
/// </summary>
public class LightRulesTests
{
    const string Json = @"{
      ""version"": 1,
      ""tags"": [
        { ""id"": ""fire"", ""color"": ""#FF8000"", ""radius"": 3, ""intensity"": 1.2 },
        { ""id"": ""heal"", ""color"": ""#00FF00"", ""radius"": 2, ""intensity"": 0.8 }
      ],
      ""events"": [
        { ""id"": ""explosion"", ""color"": ""#FFFFFF"", ""radius"": 4, ""intensity"": 3, ""seconds"": 0.5 },
        { ""id"": ""player_night"", ""radius"": 2, ""intensity"": 1, ""onlyInDark"": true }
      ],
      ""maps"": [ { ""id"": ""kar"", ""color"": ""#C0E0FF"", ""intensity"": 1.0, ""vignette"": 0.2 } ],
      ""threats"": [ { ""id"": ""night"", ""color"": ""#3040A0"", ""intensity"": 0.2, ""vignette"": 0.5, ""flashIntensity"": 1 } ]
    }";

    static LightRules Rules() => LightRules.FromJson(Json);

    [Test]
    public void ForTags_FirstRuleInFileOrderWins()
    {
        LightDefinition light = Rules().ForTags(new[] { "heal", "fire" });

        Assert.IsNotNull(light);
        Assert.AreEqual("fire", light.id, "Dosyadaki sıra önceliklidir, kelimenin etiket sırası değil");
    }

    [Test]
    public void ForTags_NoMatchingTag_GivesNoLight()
    {
        Assert.IsNull(Rules().ForTags(new[] { "fast", "swarm" }));
        Assert.IsNull(Rules().ForTags(null));
        Assert.IsNull(Rules().ForWord(null), "Bilinmeyen kelime ışık yaymaz");
    }

    [Test]
    public void ForWord_UsesTheWordsTags()
    {
        var word = new WordEntry { id = "deneme", tags = new[] { "slow", "heal" } };

        Assert.AreEqual("heal", Rules().ForWord(word).id);
    }

    [Test]
    public void Event_KnownAndUnknown()
    {
        Assert.AreEqual(4f, Rules().Event("explosion").radius, 0.0001f);
        Assert.IsNull(Rules().Event("yok"));
        Assert.IsNull(Rules().Event(null));
    }

    [Test]
    public void BrokenJson_GivesEmptyRules_NoCrash()
    {
        LightRules rules = LightRules.FromJson("{bozuk");

        Assert.AreEqual(0, rules.TagRuleCount);
        Assert.IsNull(rules.ForTags(new[] { "fire" }));
        AmbientState state = rules.Ambient("koy", "night", 1f, 0f);
        Assert.AreEqual(1f, state.Intensity, 0.0001f, "Tanım yoksa hava değişmez (gündüz)");
    }

    [Test]
    public void Ambient_UnknownMap_IsNeutral()
    {
        AmbientState state = Rules().Ambient("bilinmeyen", null, 0f, 0f);

        Assert.AreEqual(1f, state.Intensity, 0.0001f);
        Assert.AreEqual(Color.white, state.LightColor);
        Assert.AreEqual(0f, state.Vignette, 0.0001f);
    }

    [Test]
    public void Ambient_ThreatWeightBlendsFromMapToThreat()
    {
        LightRules rules = Rules();
        AmbientState none = rules.Ambient("kar", "night", 0f, 0f);
        AmbientState half = rules.Ambient("kar", "night", 0.5f, 0f);
        AmbientState full = rules.Ambient("kar", "night", 1f, 0f);

        Assert.AreEqual(1f, none.Intensity, 0.0001f);
        Assert.AreEqual(0.6f, half.Intensity, 0.0001f);
        Assert.AreEqual(0.2f, full.Intensity, 0.0001f);
        Assert.AreEqual(0.35f, half.Vignette, 0.0001f);
    }

    [Test]
    public void Ambient_NightNeverDarkerThanReadableMinimum()
    {
        AmbientState state = Rules().Ambient("kar", "night", 1f, 0.4f);

        Assert.AreEqual(0.4f, state.Intensity, 0.0001f, "Gece bile global ışık okunur sınırın altına inmez");
    }

    [Test]
    public void Darkness_RisesAsGlobalLightDims()
    {
        Assert.AreEqual(0f, LightRules.Darkness(1f, 0.85f, 0.5f), 0.0001f);
        Assert.AreEqual(0.5f, LightRules.Darkness(0.675f, 0.85f, 0.5f), 0.0001f);
        Assert.AreEqual(1f, LightRules.Darkness(0.3f, 0.85f, 0.5f), 0.0001f);
    }

    [Test]
    public void Brightness_OnlyInDarkLightIsOffInDaylight()
    {
        LightDefinition night = Rules().Event("player_night");

        Assert.AreEqual(0f, LightRules.Brightness(night, 1f, 0f, 0f, 0f), 0.0001f);
        Assert.AreEqual(1f, LightRules.Brightness(night, 1f, 0f, 0f, 1f), 0.0001f);
    }

    [Test]
    public void Brightness_FlashFadesAndExpires()
    {
        LightDefinition flash = Rules().Event("explosion");

        float start = LightRules.Brightness(flash, 0f, 0f, 0f, 0f);
        float middle = LightRules.Brightness(flash, 0f, 0.25f, 0f, 0f);
        float end = LightRules.Brightness(flash, 0f, 0.5f, 0f, 0f);

        Assert.AreEqual(3f, start, 0.0001f);
        Assert.Less(middle, start);
        Assert.AreEqual(0f, end, 0.0001f);
        Assert.IsFalse(LightRules.Expired(flash, 0.4f));
        Assert.IsTrue(LightRules.Expired(flash, 0.5f));
        Assert.IsFalse(LightRules.Expired(Rules().ForTags(new[] { "fire" }), 999f), "Sürekli ışık hiç dolmaz");
    }

    [Test]
    public void Select_RespectsBudgetAndPrefersNearAndBright()
    {
        var positions = new List<Vector2> { new Vector2(10f, 0f), new Vector2(1f, 0f), new Vector2(3f, 0f), new Vector2(2f, 0f) };
        var brightness = new List<float> { 1f, 1f, 0f, 1f }; // 2. kaynak sönük
        var result = new List<int>();

        LightRules.Select(positions, brightness, Vector2.zero, 100f, 2, result);

        CollectionAssert.AreEqual(new[] { 1, 3 }, result, "En yakın iki yanan kaynak; sönük olan atlanır");
    }

    [Test]
    public void Select_SkipsFarLightsAndZeroBudget()
    {
        var positions = new List<Vector2> { new Vector2(50f, 0f), new Vector2(1f, 0f) };
        var brightness = new List<float> { 1f, 1f };
        var result = new List<int>();

        LightRules.Select(positions, brightness, Vector2.zero, 10f, 5, result);
        CollectionAssert.AreEqual(new[] { 1 }, result);

        LightRules.Select(positions, brightness, Vector2.zero, 100f, 0, result);
        Assert.AreEqual(0, result.Count, "Düşük ayarda (bütçe 0) hiçbir ışık yanmaz");
    }

    [Test]
    public void Select_BrighterLightWinsAtSameDistance()
    {
        var positions = new List<Vector2> { new Vector2(2f, 0f), new Vector2(-2f, 0f) };
        var brightness = new List<float> { 0.5f, 3f };
        var result = new List<int>();

        LightRules.Select(positions, brightness, Vector2.zero, 100f, 1, result);

        CollectionAssert.AreEqual(new[] { 1 }, result);
    }

    [Test]
    public void ParseColor_HexAndFallback()
    {
        Assert.AreEqual(new Color(1f, 0f, 0f, 1f), LightRules.ParseColor("#FF0000", Color.white));
        Assert.AreEqual(new Color(0f, 1f, 0f, 1f), LightRules.ParseColor("00FF00", Color.white));
        Assert.AreEqual(Color.blue, LightRules.ParseColor("renk değil", Color.blue));
        Assert.AreEqual(Color.blue, LightRules.ParseColor(null, Color.blue));
    }

    // ---- Gerçek veri (Resources/Data/lights.json) ----

    [Test]
    public void LightsJson_LoadsAndEveryTagExistsInWords()
    {
        LightRules rules = LightRules.LoadFromResources("Data/lights");
        Assert.Greater(rules.TagRuleCount, 0, "lights.json okunamadı");

        var tags = new HashSet<string>();
        foreach (WordEntry word in WordDatabase.LoadFromResources(50).Words)
            if (word.tags != null) foreach (string tag in word.tags) tags.Add(tag);

        TextAsset asset = Resources.Load<TextAsset>("Data/lights");
        LightFile file = JsonUtility.FromJson<LightFile>(asset.text);
        foreach (LightDefinition rule in file.tags)
            Assert.IsTrue(tags.Contains(rule.id), $"lights.json etiketi '{rule.id}' hiçbir kelimede yok (yazım hatası?)");
    }

    [Test]
    public void LightsJson_EveryThreatThemeAndMapIsKnown()
    {
        TextAsset asset = Resources.Load<TextAsset>("Data/lights");
        LightFile file = JsonUtility.FromJson<LightFile>(asset.text);

        foreach (AmbientDefinition threat in file.threats)
            Assert.IsNotNull(ThreatFxPreset.For(threat.id), $"Tehdit teması '{threat.id}' ThreatFxPreset'te yok");
        foreach (AmbientDefinition map in file.maps)
            Assert.IsTrue(MapTheme.TryFind(map.id, out _), $"Harita '{map.id}' MapTheme'de yok");
        foreach (MapTheme theme in MapTheme.All)
            Assert.IsNotNull(LightRules.LoadFromResources("Data/lights").MapAmbient(theme.Id), $"Haritanın ({theme.Id}) havası tanımlı değil");
    }

    [Test]
    public void LightsJson_EveryWordFxHasAnAmbient()
    {
        LightRules rules = LightRules.LoadFromResources("Data/lights");
        foreach (WordEntry word in WordDatabase.LoadFromResources(50).Words)
            if (!string.IsNullOrEmpty(word.fx))
                Assert.IsNotNull(rules.ThreatAmbient(word.fx), $"'{word.id}' kelimesinin teması '{word.fx}' için ortam havası yok");
    }

    [Test]
    public void LightsJson_GameplayEventsExist()
    {
        LightRules rules = LightRules.LoadFromResources("Data/lights");
        foreach (string id in new[] { "explosion", "muzzle", "spell", "lava_tile", "fire_tile", "red_light", "player_night" })
            Assert.IsNotNull(rules.Event(id), $"Olay ışığı '{id}' tanımlı değil");
        Assert.IsTrue(rules.Event("player_night").onlyInDark, "Oyuncu ışığı yalnızca karanlıkta yanmalı");
        Assert.Greater(rules.Event("explosion").seconds, 0f, "Patlama ışığı anlık flaş olmalı");
    }

    [Test]
    public void LightsJson_NightStaysReadable()
    {
        GameConfig config = ScriptableObject.CreateInstance<GameConfig>();
        try
        {
            LightRules rules = LightRules.LoadFromResources("Data/lights");
            foreach (MapTheme theme in MapTheme.All)
            {
                AmbientState night = rules.Ambient(theme.Id, "night", 1f, config.nightMinGlobalIntensity);
                Assert.GreaterOrEqual(night.Intensity, config.nightMinGlobalIntensity);
                Assert.Greater(LightRules.Darkness(night.Intensity, config.darkLightsFrom, config.darkLightsFull), 0.5f,
                               "Gece olayında karanlık oyuncu ışıklarını yakacak kadar olmalı");
                AmbientState day = rules.Ambient(theme.Id, null, 0f, config.nightMinGlobalIntensity);
                Assert.AreEqual(0f, LightRules.Darkness(day.Intensity, config.darkLightsFrom, config.darkLightsFull), 0.0001f,
                                "Gündüz oyuncu ışıkları yanmaz");
            }
        }
        finally { Object.DestroyImmediate(config); }
    }
}
