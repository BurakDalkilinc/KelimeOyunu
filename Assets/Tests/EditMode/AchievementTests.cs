using System;
using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;

public class AchievementTests
{
    // ---- Yardımcılar ----

    static AchievementDefinition Def(string id, string kind, int target = 1) =>
        new AchievementDefinition { id = id, name = id, kind = kind, target = target };

    static WordEntry Word(string id, string scope = WordEntry.ScopeTarget, params string[] tags) =>
        new WordEntry { id = id, display = id, scope = scope, tags = tags, stats = new WordStats() };

    static WordEntry Threat(float warning, float duration) =>
        new WordEntry { id = "tehdit", display = "Tehdit", scope = WordEntry.ScopeGlobal, tags = new string[0],
            stats = new WordStats { warningSeconds = warning, duration = duration } };

    static AchievementBook Book(params AchievementDefinition[] defs) =>
        new AchievementBook(defs, null, () => new DateTime(2026, 12, 3, 12, 0, 0, DateTimeKind.Utc));

    class MemoryStore : ICollectionStore
    {
        public string Text;
        public string Read() => Text;
        public bool Write(string text) { Text = text; return true; }
    }

    // ---- Defter: kelime ----

    [Test]
    public void FirstWord_UnlocksOnce_AndRaisesEventOnce()
    {
        AchievementBook book = Book(Def("ilk", AchievementKind.WordsWritten));
        int events = 0;
        book.Unlocked += _ => events++;

        List<AchievementDefinition> first = book.RecordWord(Word("kedi"), 3f);
        book.RecordWord(Word("kopek"), 3f);

        Assert.AreEqual(1, first.Count);
        Assert.IsTrue(book.IsUnlocked("ilk"));
        Assert.AreEqual(1, events);
        Assert.AreEqual("2026-12-03T12:00:00.0000000Z", book.UnlockedUtc("ilk"));
    }

    [Test]
    public void Counter_GrowsToTarget_AndStopsThere()
    {
        AchievementBook book = Book(Def("uc", AchievementKind.WordsWritten, 3));
        book.RecordWord(Word("a"), 1f);
        book.RecordWord(Word("b"), 1f);
        Assert.AreEqual(2, book.Progress("uc"));
        Assert.IsFalse(book.IsUnlocked("uc"));

        book.RecordWord(Word("c"), 1f);
        book.RecordWord(Word("d"), 1f);
        Assert.IsTrue(book.IsUnlocked("uc"));
        Assert.AreEqual(3, book.Progress("uc"));
    }

    [Test]
    public void TaggedAchievement_NeedsAllTags()
    {
        AchievementDefinition dragon = Def("ejder", AchievementKind.WordsWritten);
        dragon.tags = new[] { "fire", "flying" };
        AchievementBook book = Book(dragon);

        book.RecordWord(Word("ates", WordEntry.ScopeTarget, "fire"), 1f);
        Assert.IsFalse(book.IsUnlocked("ejder"));

        book.RecordWord(Word("ejderha", WordEntry.ScopeGlobal, "flying", "fire", "area"), 1f);
        Assert.IsTrue(book.IsUnlocked("ejder"));
    }

    [Test]
    public void SpeedAchievement_CountsOnlyFastKnownTimes()
    {
        AchievementDefinition fast = Def("hiz", AchievementKind.WordsWritten);
        fast.maxSeconds = 2f;
        AchievementBook book = Book(fast);

        book.RecordWord(Word("a"), 2.5f);
        book.RecordWord(Word("b"), -1f); // süre bilinmiyor
        Assert.IsFalse(book.IsUnlocked("hiz"));

        book.RecordWord(Word("c"), 1.9f);
        Assert.IsTrue(book.IsUnlocked("hiz"));
    }

    [Test]
    public void NullWord_IsIgnored()
    {
        AchievementBook book = Book(Def("ilk", AchievementKind.WordsWritten));
        Assert.AreEqual(0, book.RecordWord(null, 1f).Count);
        Assert.IsFalse(book.IsUnlocked("ilk"));
    }

    // ---- Defter: maç ----

    [Test]
    public void Wins_CountOnlyWonMatches_MatchesCountAll()
    {
        AchievementBook book = Book(Def("zafer", AchievementKind.Wins), Def("mac", AchievementKind.MatchesPlayed, 2));
        book.RecordMatchEnd(new MatchOutcome { Won = false, FinalHealth = 0, PlayerCount = 4 });
        Assert.IsFalse(book.IsUnlocked("zafer"));
        Assert.AreEqual(1, book.Progress("mac"));

        book.RecordMatchEnd(new MatchOutcome { Won = true, FinalHealth = 2, PlayerCount = 4 });
        Assert.IsTrue(book.IsUnlocked("zafer"));
        Assert.IsTrue(book.IsUnlocked("mac"));
    }

    [Test]
    public void LastLifeWin_NeedsLowHealth()
    {
        AchievementDefinition thread = Def("ip", AchievementKind.Wins);
        thread.maxHealth = 1;
        AchievementBook book = Book(thread);

        book.RecordMatchEnd(new MatchOutcome { Won = true, FinalHealth = 2 });
        Assert.IsFalse(book.IsUnlocked("ip"));
        book.RecordMatchEnd(new MatchOutcome { Won = true, FinalHealth = 1 });
        Assert.IsTrue(book.IsUnlocked("ip"));
    }

    [Test]
    public void FlawlessWin_FailsIfLifeWasLost()
    {
        AchievementDefinition flawless = Def("temiz", AchievementKind.Wins);
        flawless.flawless = true;
        AchievementBook book = Book(flawless);

        book.RecordMatchEnd(new MatchOutcome { Won = true, FinalHealth = 3, LostLife = true });
        Assert.IsFalse(book.IsUnlocked("temiz"));
        book.RecordMatchEnd(new MatchOutcome { Won = true, FinalHealth = 3, LostLife = false });
        Assert.IsTrue(book.IsUnlocked("temiz"));
    }

    [Test]
    public void MinPlayers_LimitsMatches()
    {
        AchievementDefinition crowd = Def("kalabalik", AchievementKind.MatchesPlayed);
        crowd.minPlayers = 20;
        AchievementBook book = Book(crowd);

        book.RecordMatchEnd(new MatchOutcome { PlayerCount = 19 });
        Assert.IsFalse(book.IsUnlocked("kalabalik"));
        book.RecordMatchEnd(new MatchOutcome { PlayerCount = 20 });
        Assert.IsTrue(book.IsUnlocked("kalabalik"));
    }

    // ---- Defter: tehdit, canlanma, koleksiyon ----

    [Test]
    public void Threats_TotalAndPerMatch()
    {
        AchievementDefinition total = Def("toplam", AchievementKind.ThreatsSurvived, 2);
        AchievementDefinition perMatch = Def("tekmac", AchievementKind.ThreatsSurvived, 3);
        perMatch.perMatch = true;
        AchievementBook book = Book(total, perMatch);

        book.RecordThreatSurvived(1);
        book.RecordThreatSurvived(2);
        Assert.IsTrue(book.IsUnlocked("toplam"));
        Assert.AreEqual(2, book.Progress("tekmac"));

        book.RecordThreatSurvived(1); // yeni maç: en yüksek değer geri düşmez ama artmaz da
        Assert.AreEqual(2, book.Progress("tekmac"));
        book.RecordThreatSurvived(3);
        Assert.IsTrue(book.IsUnlocked("tekmac"));
    }

    [Test]
    public void Collection_UsesHighestCount()
    {
        AchievementBook book = Book(Def("koleksiyon", AchievementKind.CollectionDiscovered, 50));
        book.RecordCollection(30);
        book.RecordCollection(10);
        Assert.AreEqual(30, book.Progress("koleksiyon"));
        book.RecordCollection(55);
        Assert.IsTrue(book.IsUnlocked("koleksiyon"));
        Assert.AreEqual(50, book.Progress("koleksiyon"));
    }

    [Test]
    public void Revive_Unlocks()
    {
        AchievementBook book = Book(Def("donus", AchievementKind.Revived));
        book.RecordRevive();
        Assert.IsTrue(book.IsUnlocked("donus"));
    }

    // ---- Kayıt ----

    [Test]
    public void SaveAndLoad_KeepsProgressAndUnlocks()
    {
        AchievementDefinition[] defs = { Def("ilk", AchievementKind.WordsWritten), Def("yuz", AchievementKind.WordsWritten, 100) };
        AchievementBook book = Book(defs);
        book.RecordWord(Word("a"), 1f);
        book.RecordWord(Word("b"), 1f);

        var store = new MemoryStore();
        Assert.IsTrue(AchievementStorage.Save(store, book));
        AchievementBook loaded = AchievementStorage.Load(store, defs);

        Assert.IsTrue(loaded.IsUnlocked("ilk"));
        Assert.AreEqual(2, loaded.Progress("yuz"));
        Assert.AreEqual(1, loaded.UnlockedCount);
    }

    [Test]
    public void BrokenOrForeignSave_StartsEmpty()
    {
        AchievementDefinition[] defs = { Def("ilk", AchievementKind.WordsWritten) };
        Assert.AreEqual(0, AchievementStorage.Load(new MemoryStore { Text = "bozuk {{" }, defs).UnlockedCount);
        Assert.AreEqual(0, AchievementStorage.Load(new MemoryStore { Text = "{}" }, defs).UnlockedCount);
        Assert.AreEqual(0, AchievementStorage.Load(new MemoryStore(), defs).UnlockedCount);
    }

    [Test]
    public void LoweredTarget_UnlocksSilentlyOnLoad_UnknownRecordsDropped()
    {
        var saved = new AchievementSaveData { version = 1 };
        saved.records.Add(new AchievementRecord { id = "yuz", progress = 60 });
        saved.records.Add(new AchievementRecord { id = "silinmis", progress = 5, unlocked = true });

        AchievementBook book = new AchievementBook(new[] { Def("yuz", AchievementKind.WordsWritten, 50) }, saved);
        Assert.IsTrue(book.IsUnlocked("yuz"));
        Assert.AreEqual(1, book.TotalCount);
        Assert.AreEqual(1, book.ToSaveData().records.Count);
    }

    // ---- Katalog ----

    [Test]
    public void Catalog_SkipsBadRows()
    {
        string json = "{\"version\":1,\"achievements\":[" +
                      "{\"id\":\"a\",\"kind\":\"wins\",\"target\":1}," +
                      "{\"id\":\"a\",\"kind\":\"wins\",\"target\":1}," +
                      "{\"id\":\"b\",\"kind\":\"uydurma\",\"target\":1}," +
                      "{\"kind\":\"wins\"}]}";
        AchievementCatalog catalog = AchievementCatalog.FromJson(json);
        Assert.AreEqual(1, catalog.Achievements.Count);
        Assert.AreEqual(3, catalog.Problems.Count);
        Assert.AreEqual(0, AchievementCatalog.FromJson("çöp").Achievements.Count);
    }

    [Test]
    public void RealFile_IsValid_AndIconsAndTagsExist()
    {
        TextAsset asset = Resources.Load<TextAsset>("Data/achievements");
        Assert.IsNotNull(asset, "Resources/Data/achievements.json yok");
        AchievementCatalog catalog = AchievementCatalog.FromJson(asset.text);
        CollectionAssert.IsEmpty(catalog.Problems, string.Join("\n", catalog.Problems));
        Assert.GreaterOrEqual(catalog.Achievements.Count, 15);

        WordDatabase words = WordDatabase.LoadFromResources(50);
        foreach (AchievementDefinition each in catalog.Achievements)
        {
            Assert.IsFalse(string.IsNullOrWhiteSpace(each.name), each.id + ": Türkçe ad yok");
            Assert.IsFalse(string.IsNullOrWhiteSpace(each.nameEn), each.id + ": İngilizce ad yok");
            Assert.IsFalse(string.IsNullOrWhiteSpace(each.descriptionEn), each.id + ": İngilizce açıklama yok");
            Assert.IsNotNull(Resources.Load<Sprite>("Sprites/" + each.icon), each.id + ": simge yok: " + each.icon);

            // Emote başarımının etiketleri emote kimlikleridir: listede olmalı.
            if (each.kind == AchievementKind.EmotesUsed)
            {
                if (each.tags != null) foreach (string emote in each.tags)
                    Assert.GreaterOrEqual(EmoteCatalog.Default.IndexOf(emote), 0, each.id + ": böyle bir emote yok: " + emote);
            }
            // Etiketli başarım açılabilir olmalı: en az bir kelime bütün etiketleri taşısın.
            else if (each.tags != null && each.tags.Length > 0)
            {
                bool any = false;
                foreach (WordEntry word in words.Words) if (each.MatchesTags(word)) { any = true; break; }
                Assert.IsTrue(any, each.id + ": bu etiketlerin hepsini taşıyan kelime yok");
            }

            if (each.kind == AchievementKind.CollectionDiscovered)
                Assert.LessOrEqual(each.target, words.Words.Count, each.id + ": defterde bu kadar kelime yok");
        }
    }

    // ---- Maç izleyici ----

    [Test]
    public void Tracker_TypingTime_StartsAtTypingPhase()
    {
        AchievementDefinition fast = Def("hiz", AchievementKind.WordsWritten);
        fast.maxSeconds = 2f;
        AchievementBook book = Book(fast);
        var tracker = new AchievementMatchTracker(book, 1f);
        tracker.BeginMatch();

        tracker.WriterSelected(true);   // zar animasyonu süresi sayılmaz
        tracker.TypingStarted(10f);
        tracker.WordPlayed(true, Word("kedi"), 11.5f, true);
        Assert.IsTrue(book.IsUnlocked("hiz"));
    }

    [Test]
    public void Tracker_OtherPlayersWord_DoesNotCount()
    {
        AchievementBook book = Book(Def("ilk", AchievementKind.WordsWritten));
        var tracker = new AchievementMatchTracker(book, 1f);
        tracker.BeginMatch();
        tracker.WriterSelected(false);
        tracker.TypingStarted(0f);
        tracker.WordPlayed(false, Word("kedi"), 1f, true);
        Assert.IsFalse(book.IsUnlocked("ilk"));
    }

    [Test]
    public void Tracker_ThreatSurvived_AfterWarningDurationAndGrace()
    {
        AchievementBook book = Book(Def("siginak", AchievementKind.ThreatsSurvived));
        var tracker = new AchievementMatchTracker(book, 1f);
        tracker.BeginMatch();
        tracker.WordPlayed(false, Threat(8f, 1f), 0f, true);

        tracker.Tick(9.5f, true, true, 3);
        Assert.IsFalse(book.IsUnlocked("siginak"));
        tracker.Tick(10f, true, true, 3);
        Assert.IsTrue(book.IsUnlocked("siginak"));
        Assert.AreEqual(1, tracker.ThreatsSurvived);
    }

    [Test]
    public void Tracker_DyingDuringThreat_DoesNotCount_EvenAfterRevive()
    {
        AchievementBook book = Book(Def("siginak", AchievementKind.ThreatsSurvived), Def("donus", AchievementKind.Revived));
        var tracker = new AchievementMatchTracker(book, 1f);
        tracker.BeginMatch();
        tracker.WordPlayed(false, Threat(5f, 10f), 0f, true);

        tracker.Tick(6f, true, false, 0);  // elendi
        tracker.Tick(7f, true, true, 1);   // yeniden canlandı
        tracker.Tick(20f, true, true, 1);

        Assert.IsFalse(book.IsUnlocked("siginak"));
        Assert.IsTrue(book.IsUnlocked("donus"));
    }

    [Test]
    public void Tracker_MatchEndDuringThreat_CountsIfAlive()
    {
        AchievementBook book = Book(Def("siginak", AchievementKind.ThreatsSurvived));
        var tracker = new AchievementMatchTracker(book, 1f);
        tracker.BeginMatch();
        tracker.WordPlayed(false, Threat(5f, 10f), 0f, true);
        tracker.MatchEnded(true, true, 3, 4);
        Assert.IsTrue(book.IsUnlocked("siginak"));
    }

    [Test]
    public void Tracker_LostLife_BlocksFlawless_HealingDoesNotUndo()
    {
        AchievementDefinition flawless = Def("temiz", AchievementKind.Wins);
        flawless.flawless = true;
        AchievementBook book = Book(flawless);
        var tracker = new AchievementMatchTracker(book, 1f);
        tracker.BeginMatch();

        tracker.Tick(0f, true, true, 3);
        tracker.Tick(1f, true, true, 2);
        tracker.Tick(2f, true, true, 3); // iyileşti
        tracker.MatchEnded(true, true, 3, 4);
        Assert.IsTrue(tracker.LostLife);
        Assert.IsFalse(book.IsUnlocked("temiz"));

        tracker.BeginMatch();
        tracker.Tick(0f, true, true, 3);
        tracker.MatchEnded(true, true, 3, 4);
        Assert.IsTrue(book.IsUnlocked("temiz"));
    }

    [Test]
    public void Tracker_EndedMatch_IgnoresEventsUntilNewMatch()
    {
        AchievementBook book = Book(Def("mac", AchievementKind.MatchesPlayed, 5), Def("ilk", AchievementKind.WordsWritten));
        var tracker = new AchievementMatchTracker(book, 1f);
        tracker.BeginMatch();
        tracker.MatchEnded(false, false, 0, 4);
        tracker.MatchEnded(false, false, 0, 4);
        tracker.WriterSelected(true);
        tracker.WordPlayed(true, Word("kedi"), 1f, true);

        Assert.AreEqual(1, book.Progress("mac"));
        Assert.IsFalse(book.IsUnlocked("ilk"));
    }

    // ---- Yazılar ve bildirim ----

    [Test]
    public void Text_HiddenLockedShowsQuestionMarks()
    {
        var hidden = new AchievementDefinition { id = "gizli", name = "Gizli Ad", nameEn = "Secret", description = "x", hidden = true };
        Assert.AreEqual("???", AchievementText.Name(hidden, false, "tr"));
        Assert.AreEqual("Gizli Ad", AchievementText.Name(hidden, true, "tr"));
        Assert.AreEqual("Secret", AchievementText.Name(hidden, true, "en"));
        Assert.AreNotEqual("x", AchievementText.Description(hidden, false, "tr"));
    }

    [Test]
    public void Text_ProgressAndPercent()
    {
        Assert.AreEqual("", AchievementText.ProgressLabel(0, 1));
        Assert.AreEqual("47 / 100", AchievementText.ProgressLabel(47, 100));
        Assert.AreEqual("100 / 100", AchievementText.ProgressLabel(150, 100));
        Assert.AreEqual(0, AchievementText.Percent(0, 0));
        Assert.AreEqual(95, AchievementText.Percent(19, 20));
        Assert.AreEqual(99, AchievementText.Percent(199, 200)); // hepsi açılmadan 100 görünmez
        Assert.AreEqual(100, AchievementText.Percent(20, 20));
    }

    [Test]
    public void Toast_SlidesInHoldsAndSlidesOut()
    {
        Assert.AreEqual(0f, AchievementToast.SlideAmount(0f, 3f, 0.5f));
        Assert.AreEqual(1f, AchievementToast.SlideAmount(0.5f, 3f, 0.5f), 1e-4f);
        Assert.AreEqual(1f, AchievementToast.SlideAmount(1.5f, 3f, 0.5f));
        Assert.Less(AchievementToast.SlideAmount(2.9f, 3f, 0.5f), 1f);
        Assert.AreEqual(0f, AchievementToast.SlideAmount(3f, 3f, 0.5f));
    }

    // ---- Meme paketi başarımları: tehdide özel, yara almadan sağ çıkma ----

    static WordEntry TaggedThreat(float warning, float duration, params string[] tags) =>
        new WordEntry { id = "tehdit_" + string.Join("_", tags), display = "Tehdit", scope = WordEntry.ScopeGlobal, tags = tags,
            stats = new WordStats { warningSeconds = warning, duration = duration } };

    static AchievementDefinition Unharmed(string id, params string[] tags) =>
        new AchievementDefinition { id = id, name = id, kind = AchievementKind.ThreatsSurvived, tags = tags, unharmed = true, target = 1 };

    [Test]
    public void ThreatSurvived_WithTags_CountsOnlyThatThreat()
    {
        AchievementBook book = Book(Unharmed("cikis", "maze"), Def("siginak", AchievementKind.ThreatsSurvived));
        book.RecordThreatSurvived(1, TaggedThreat(5f, 15f, "map_wide"), true);
        Assert.IsFalse(book.IsUnlocked("cikis"), "Başka tehdit sayılmaz");
        Assert.IsTrue(book.IsUnlocked("siginak"), "Etiketsiz başarım her tehdidi sayar");

        book.RecordThreatSurvived(2, TaggedThreat(5f, 15f, "maze"), false);
        Assert.IsFalse(book.IsUnlocked("cikis"), "Can kaybedildiyse sayılmaz");
        book.RecordThreatSurvived(3, TaggedThreat(5f, 15f, "maze"), true);
        Assert.IsTrue(book.IsUnlocked("cikis"));
    }

    [Test]
    public void Tracker_LosingALifeDuringThreat_BreaksUnharmed_ButStillSurvives()
    {
        AchievementBook book = Book(Unharmed("lav", "fire", "map_wide"), Def("siginak", AchievementKind.ThreatsSurvived));
        var tracker = new AchievementMatchTracker(book, 1f);
        tracker.BeginMatch();
        tracker.WordPlayed(false, TaggedThreat(5f, 10f, "fire", "map_wide"), 0f, true);

        tracker.Tick(1f, true, true, 3);
        tracker.Tick(8f, true, true, 2); // Lavda yandı
        tracker.Tick(17f, true, true, 2);
        Assert.IsTrue(book.IsUnlocked("siginak"));
        Assert.IsFalse(book.IsUnlocked("lav"));

        tracker.WordPlayed(false, TaggedThreat(5f, 10f, "fire", "map_wide"), 20f, true);
        tracker.Tick(21f, true, true, 2);
        tracker.Tick(37f, true, true, 2); // Bu kez eşyanın üstünde kaldı
        Assert.IsTrue(book.IsUnlocked("lav"));
    }

    [Test]
    public void Tracker_ThreatsStillRunningAtMatchEnd_KeepTheirWord()
    {
        AchievementBook book = Book(Unharmed("cikis", "maze"));
        var tracker = new AchievementMatchTracker(book, 1f);
        tracker.BeginMatch();
        tracker.WordPlayed(false, TaggedThreat(5f, 15f, "maze"), 0f, true);
        tracker.Tick(1f, true, true, 3);
        tracker.MatchEnded(true, true, 3, 4);
        Assert.IsTrue(book.IsUnlocked("cikis"));
    }

    [Test]
    public void MemePack_AchievementsExist_InRealFile()
    {
        AchievementCatalog catalog = AchievementCatalog.FromJson(Resources.Load<TextAsset>("Data/achievements").text);
        var ids = new List<string>();
        foreach (AchievementDefinition each in catalog.Achievements) ids.Add(each.id);
        CollectionAssert.IsSubsetOf(new[] { "lav_ustasi", "ohiodan_selamlar", "cikisi_buldum" }, ids);

        WordDatabase words = WordDatabase.LoadFromResources(50);
        AchievementBook book = Book(catalog.Achievements.ToArray());
        book.RecordWord(words.FindById("ohio"), 3f);
        Assert.IsTrue(book.IsUnlocked("ohiodan_selamlar"));
        book.RecordThreatSurvived(1, words.FindById("yer_lav"), true);
        Assert.IsTrue(book.IsUnlocked("lav_ustasi"));
        Assert.IsFalse(book.IsUnlocked("cikisi_buldum"));
        book.RecordThreatSurvived(2, words.FindById("backrooms"), true);
        Assert.IsTrue(book.IsUnlocked("cikisi_buldum"));
    }
}
