using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;

/// <summary>
/// Bilinmeyen kelime önerisi testleri: yazım mesafesi (Damerau-Levenshtein), uzunluğa göre izin verilen hata,
/// kullanılmış/yasaklı kelimenin önerilmemesi, eşitlikte sıra, Türkçe soru eki ve gerçek words.json ile örnekler.
/// </summary>
public class WordSuggesterTests
{
    const string WordsJson = @"{
  ""blocked"": [""yasakli""],
  ""words"": [
    { ""id"": ""ejderha"", ""display"": ""Ejderha"", ""displayEn"": ""Dragon"", ""aliases"": [""dragon""] },
    { ""id"": ""kurt"", ""display"": ""Kurt"", ""displayEn"": ""Wolf"", ""aliases"": [""wolf""] },
    { ""id"": ""kart"", ""display"": ""Kart"", ""aliases"": [] },
    { ""id"": ""ari"", ""display"": ""Arı"", ""displayEn"": ""Bee"", ""aliases"": [] },
    { ""id"": ""bomba"", ""display"": ""Bomba"", ""aliases"": [""yasakli""] },
    { ""id"": ""kaplumbaga"", ""display"": ""Kaplumbağa"", ""displayEn"": ""Turtle"", ""aliases"": [] }
  ] }";

    GameConfig config;
    WordDatabase database;
    WordSuggester suggester;

    [SetUp]
    public void SetUp()
    {
        config = ScriptableObject.CreateInstance<GameConfig>();
        database = new WordDatabase(JsonUtility.FromJson<WordFile>(WordsJson), config.maxWordLength);
        suggester = new WordSuggester(database, config);
    }

    [TearDown]
    public void TearDown()
    {
        if (config != null) Object.DestroyImmediate(config);
    }

    // ---- StringDistance ----

    [TestCase("ejderha", "ejderha", 0)]
    [TestCase("ejdreha", "ejderha", 1)] // Yan yana iki harf yer değiştirmiş
    [TestCase("ejderh", "ejderha", 1)]
    [TestCase("ejderhaa", "ejderha", 1)]
    [TestCase("ejdarha", "ejderha", 1)]
    [TestCase("kurt", "kart", 1)]
    [TestCase("", "abc", 3)]
    [TestCase("abc", "", 3)]
    [TestCase("kitten", "sitting", 3)]
    [TestCase("ca", "abc", 3)] // OSA: "ca" → "abc" 3 adımdır
    public void Damerau_CountsEdits(string a, string b, int expected)
    {
        Assert.AreEqual(expected, StringDistance.Damerau(a, b));
        Assert.AreEqual(expected, StringDistance.Damerau(b, a), "simetrik");
    }

    [Test]
    public void Damerau_StopsEarly_ReturningMaxPlusOne()
    {
        Assert.AreEqual(2, StringDistance.Damerau("aaaaaa", "bbbbbb", 1));
        Assert.AreEqual(3, StringDistance.Damerau("a", "abcdefgh", 2));
        Assert.AreEqual(1, StringDistance.Damerau("ejdreha", "ejderha", 1));
    }

    // ---- WordSuggester ----

    [TestCase(2, -1)]
    [TestCase(3, 1)]
    [TestCase(4, 1)]
    [TestCase(5, 2)]
    [TestCase(8, 2)]
    [TestCase(9, 3)]
    [TestCase(20, 3)]
    public void MaxErrors_DependOnLength(int length, int expected)
    {
        Assert.AreEqual(expected, suggester.MaxErrorsFor(length));
    }

    [TestCase("ejdreha", "ejderha")]
    [TestCase("EJDERAH", "ejderha")]
    [TestCase("ejdrha", "ejderha")]
    [TestCase("dragn", "ejderha")] // İngilizce ad da karşılaştırılır
    [TestCase("kaplumbaa", "kaplumbaga")]
    [TestCase("kaplmbğa", "kaplumbaga")] // Aksansız karşılaştırma: ğ → g
    [TestCase("turtel", "kaplumbaga")]
    [TestCase("wolff", "kurt")]
    public void Suggest_FindsClosestWord(string input, string expectedId)
    {
        WordEntry entry = suggester.Suggest(input, null);
        Assert.IsNotNull(entry, input);
        Assert.AreEqual(expectedId, entry.id);
    }

    [TestCase("blablabla")]
    [TestCase("xyz")]
    [TestCase("ab")] // 3 harften kısa: öneri yok
    [TestCase("")]
    [TestCase("ejxyzha")] // 7 harf, 3 hata: izin verilen 2
    public void Suggest_NoLookalike_ReturnsNull(string input)
    {
        Assert.IsNull(suggester.Suggest(input, null));
    }

    [Test]
    public void Suggest_SkipsWordsUsedThisMatch()
    {
        // "kurd": kurt 1 hata, kart 2 hata. Kurt kullanıldıysa 4 harfte izin 1 olduğu için öneri yok.
        Assert.AreEqual("kurt", suggester.Suggest("kurd", null).id);
        Assert.IsNull(suggester.Suggest("kurd", id => id == "kurt"));

        // "kort": kurt ve kart ikisi de 1 hata; dosyada önce gelen kazanır, o kullanıldıysa diğeri.
        Assert.AreEqual("kurt", suggester.Suggest("kort", null).id);
        Assert.AreEqual("kart", suggester.Suggest("kort", id => id == "kurt").id);
    }

    [Test]
    public void Suggest_PrefersFewerErrors_OverFileOrder()
    {
        // "karta": kart 1 hata (sonda fazla harf), kurt 2 hata → kart, kurt'tan sonra gelse de.
        Assert.AreEqual("kart", suggester.Suggest("karta", null).id);
    }

    [Test]
    public void Suggest_NeverMatchesThroughABlockedName()
    {
        // "yasakli" hem yasaklı hem Bomba'nın eş anlamlısı: "yasakla" ona 1 hata ama yasaklı adla öneri yapılmaz.
        Assert.IsTrue(database.IsBlockedKey("yasakli"));
        Assert.IsNull(suggester.Suggest("yasakla", null));
    }

    [Test]
    public void TurnManager_SuggestionsSkipUsedWords()
    {
        var players = new List<PlayerState> { new PlayerState(1, "A", 3), new PlayerState(2, "B", 3) };
        var tracker = new MatchWordTracker(database);
        tracker.Use("kurt");
        var turns = new TurnManager(config, new MatchState(players), new Dice(new System.Random(1), 0f), tracker);
        turns.DebugForcedWriter = players[0];
        turns.Start();
        turns.Tick(config.diceSeconds);

        Assert.AreEqual(SubmitStatus.Suggested, turns.SubmitWord(1, "kort"));
        Assert.AreEqual("kart", turns.LastSuggestion.id);
    }

    // ---- Gerçek kelime dosyası ----

    [Test]
    public void RealWords_CommonTypos_GetSuggestions()
    {
        WordDatabase real = WordDatabase.LoadFromResources(config.maxWordLength);
        var realSuggester = new WordSuggester(real, config);

        // Gerçek dosyada var olan bir kelimeyi alıp iki harfini yer değiştirince kendisi önerilmeli.
        int checkedCount = 0;
        foreach (WordEntry entry in real.Words)
        {
            string key = WordNormalizer.ToMatchKey(entry.display);
            if (key.Length < 6 || key.Contains(" ")) continue;
            string typo = key.Substring(0, 2) + key[3] + key[2] + key.Substring(4);
            if (real.Lookup(typo).Status != WordLookupStatus.Unknown) continue;

            WordEntry suggested = realSuggester.Suggest(typo, null);
            Assert.IsNotNull(suggested, typo);
            Assert.AreEqual(1, Closest(typo, suggested), typo + " → " + suggested.id);
            if (++checkedCount >= 40) break;
        }
        Assert.Greater(checkedCount, 0);
    }

    static int Closest(string typo, WordEntry entry)
    {
        int best = int.MaxValue;
        var names = new List<string> { entry.id, entry.display, entry.displayEn };
        if (entry.aliases != null) names.AddRange(entry.aliases);
        foreach (string name in names)
        {
            string key = WordNormalizer.ToMatchKey(name);
            if (key.Length > 0) best = System.Math.Min(best, StringDistance.Damerau(typo, key));
        }
        return best;
    }

    // ---- Türkçe soru eki ----

    [TestCase("Ejderha", "mı")]
    [TestCase("Zombi", "mi")]
    [TestCase("Kurt", "mu")]
    [TestCase("Üzüm", "mü")]
    [TestCase("Köpekbalığı", "mı")]
    [TestCase("Göl", "mü")]
    [TestCase("TIR", "mı")]
    [TestCase("İnek", "mi")]
    [TestCase("", "mi")]
    public void QuestionParticle_FollowsVowelHarmony(string word, string expected)
    {
        Assert.AreEqual(expected, TurkishSuffix.QuestionParticle(word));
    }
}
