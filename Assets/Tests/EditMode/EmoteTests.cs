using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;

/// <summary>Emote (dans, alay...) ve bekleme animasyonu kuralları: veri, bekleme, iptal, bekleme hareketleri, ortak dans, ağ, botlar.</summary>
public class EmoteTests
{
    const string Json = @"{""version"":1,""emotes"":[
        {""id"":""dance"",""style"":""dance"",""seconds"":3,""keepsWhileWalking"":true,""scratchOnHit"":true,""groupDance"":true},
        {""id"":""wave"",""style"":""wave"",""seconds"":1.5},
        {""id"":""play_dead"",""style"":""play_dead"",""seconds"":0,""keepsWhileWalking"":true,""untilCancelled"":true},
        {""id"":""wave"",""style"":""wave""},
        {""id"":"""",""style"":""wave""}
    ]}";

    static EmoteCatalog Catalog => EmoteCatalog.FromJson(Json);

    // ---- Veri ----

    [Test]
    public void Catalog_SkipsDuplicateAndEmptyIds()
    {
        EmoteCatalog catalog = Catalog;
        Assert.AreEqual(3, catalog.Count);
        Assert.AreEqual(1, catalog.IndexOf("wave"));
        Assert.IsNull(catalog.At(7));
        Assert.AreEqual(-1, catalog.IndexOf("yok"));
    }

    [Test]
    public void GameData_EmotesAreComplete()
    {
        EmoteCatalog catalog = EmoteCatalog.Default;
        Assert.AreEqual(8, catalog.Count, "Çarkta 8 emote olmalı");
        LocTable tr = LocTable.LoadFromResources(Language.Turkish);
        LocTable en = LocTable.LoadFromResources(Language.English);
        foreach (EmoteDefinition each in catalog.All)
        {
            CollectionAssert.Contains(CharacterPoses.AllStyles, each.style, each.id + ": bilinmeyen biçim");
            Assert.IsNotNull(Resources.Load<Sprite>("Sprites/" + each.icon), each.id + ": simge yok: " + each.icon);
            Assert.IsNotNull(Resources.Load<AudioClip>("Audio/" + each.sound), each.id + ": ses yok: " + each.sound);
            Assert.IsTrue(tr.TryGet(each.nameKey, out _) && en.TryGet(each.nameKey, out _), each.id + ": adı çeviride yok");
            if (!string.IsNullOrEmpty(each.prop)) Assert.IsNotNull(Resources.Load<Sprite>("Sprites/" + each.prop), each.id + ": resim yok");
            if (!string.IsNullOrEmpty(each.bubbleKey)) Assert.IsTrue(tr.TryGet(each.bubbleKey, out _), each.id + ": balon yazısı yok");
        }
        // Botların istediği emote'lar listede olmalı.
        foreach (string id in new[] { BotEmotes.TauntId, BotEmotes.DanceId, BotEmotes.WaveId })
            Assert.GreaterOrEqual(catalog.IndexOf(id), 0, id + " listede yok");
        foreach (string sprite in new[] { "emote_note", "emote_zzz", "emote_sweat", "emote_tear", "emote_disco" })
            Assert.IsNotNull(Resources.Load<Sprite>("Sprites/" + sprite), sprite + " çizimi yok");
    }

    // ---- Emote kuralları ----

    [Test]
    public void Request_StartsThenCooldownRejects()
    {
        var state = new EmoteState();
        Assert.AreEqual(EmoteRequestResult.Started, state.Request(1, Catalog, 1f));
        Assert.IsTrue(state.IsPlayingId("wave"));
        Assert.AreEqual(EmoteRequestResult.Rejected, state.Request(0, Catalog, 1f), "1 sn dolmadan yeni emote yok");
        state.Tick(1.01f);
        Assert.AreEqual(EmoteRequestResult.Started, state.Request(0, Catalog, 1f));
        Assert.IsTrue(state.IsPlayingId("dance"));
    }

    [Test]
    public void Request_UnknownIndexIsRejected()
    {
        var state = new EmoteState();
        Assert.AreEqual(EmoteRequestResult.Rejected, state.Request(9, Catalog, 1f));
        Assert.AreEqual(EmoteRequestResult.Rejected, state.Request(-1, Catalog, 1f));
        Assert.IsFalse(state.IsPlaying);
    }

    [Test]
    public void TimedEmote_EndsWhenTimeIsUp()
    {
        var state = new EmoteState();
        state.Request(1, Catalog, 0f);
        state.Tick(1.4f);
        Assert.IsTrue(state.IsPlaying);
        state.Tick(0.2f);
        Assert.IsFalse(state.IsPlaying);
    }

    [Test]
    public void PlayDead_LastsUntilPressedAgain()
    {
        var state = new EmoteState();
        state.Request(2, Catalog, 1f);
        state.Tick(60f);
        state.OnMoved();
        Assert.IsTrue(state.IsPlayingId("play_dead"), "Ölü taklidi kendiliğinden ve yürüyünce bitmez");
        Assert.AreEqual(EmoteRequestResult.Stopped, state.Request(2, Catalog, 1f), "Tekrar basınca kalkar (beklemeye bakmaz)");
        Assert.IsFalse(state.IsPlaying);
    }

    [Test]
    public void Walking_EndsWaveButNotDance()
    {
        var state = new EmoteState();
        state.Request(1, Catalog, 0f);
        state.OnMoved();
        Assert.IsFalse(state.IsPlaying, "El sallarken yürüyünce biter");

        state.Request(0, Catalog, 0f);
        state.OnMoved();
        Assert.IsTrue(state.IsPlayingId("dance"), "Dans yürürken de sürer");
    }

    [Test]
    public void Attacking_EndsAnyEmote()
    {
        var state = new EmoteState();
        state.Request(2, Catalog, 0f);
        state.OnAction();
        Assert.IsFalse(state.IsPlaying);
    }

    [Test]
    public void PunchedDancer_StopsWithRecordScratch()
    {
        var state = new EmoteState();
        state.Request(0, Catalog, 0f);
        int before = state.Sequence;
        Assert.IsTrue(state.OnHit());
        Assert.IsFalse(state.IsPlaying);
        Assert.IsTrue(state.LastStopScratched);
        Assert.Greater(state.Sequence, before);

        state.Request(1, Catalog, 0f);
        Assert.IsFalse(state.OnHit(), "El sallarken yumruk yiyen cızırtı çıkarmaz");
        Assert.IsFalse(state.LastStopScratched);
    }

    [Test]
    public void Sequence_ChangesOnStartAndStop()
    {
        var state = new EmoteState();
        int a = state.Sequence;
        state.Request(1, Catalog, 0f);
        int b = state.Sequence;
        state.Stop();
        Assert.Greater(b, a);
        Assert.Greater(state.Sequence, b);
        state.Stop();
        Assert.AreEqual(b + 1, state.Sequence, "Oynamıyorken durdurmak değişiklik sayılmaz");
    }

    // ---- Bekleme animasyonu ----

    static IdleAnimator Idle(int seed = 3)
    {
        var idle = new IdleAnimator(seed);
        idle.Configure(3f, 10f, 1.5f, 1f, 2f, 0.5f);
        return idle;
    }

    static void Run(IdleAnimator idle, float seconds, IdleInput input = default, float step = 0.05f)
    {
        for (float t = 0f; t < seconds; t += step) idle.Tick(step, input);
    }

    [Test]
    public void Idle_BreathesThenFidgetsThenSleeps()
    {
        IdleAnimator idle = Idle();
        Run(idle, 2.9f);
        Assert.AreEqual(IdleMove.Breathe, idle.Current, "3 sn dolmadan yalnızca nefes");

        var seen = new HashSet<IdleMove>();
        for (float t = 0f; t < 6.9f; t += 0.05f) seen.Add(idle.Tick(0.05f, default));
        Assert.IsTrue(seen.Overlaps(new[] { IdleMove.LookAround, IdleMove.Yawn, IdleMove.TapFoot, IdleMove.ScratchHead, IdleMove.Whistle }),
                      "Sıkılınca bir sıkılma hareketi yapar");
        CollectionAssert.DoesNotContain(seen, IdleMove.Sleep);

        Run(idle, 0.3f);
        Assert.AreEqual(IdleMove.Sleep, idle.Current, "10 sn sonra uyuklar");
    }

    [Test]
    public void Idle_MovingWhileAsleep_Startles()
    {
        IdleAnimator idle = Idle();
        Run(idle, 10.5f);
        Assert.AreEqual(IdleMove.Sleep, idle.Current);
        Assert.AreEqual(IdleMove.Startle, idle.Tick(0.05f, new IdleInput { Moving = true }));
        Run(idle, 0.6f, new IdleInput { Moving = true });
        Assert.AreEqual(IdleMove.None, idle.Current, "İrkildikten sonra yürür");
        Assert.Less(idle.StillSeconds, 0.01f);
    }

    [Test]
    public void Idle_HurtWhileAsleep_Startles()
    {
        IdleAnimator idle = Idle();
        Run(idle, 10.5f);
        idle.Hurt();
        Assert.AreEqual(IdleMove.Startle, idle.Tick(0.05f, default));
    }

    [Test]
    public void Idle_SituationsOverrideBoredom()
    {
        IdleAnimator idle = Idle();
        Assert.AreEqual(IdleMove.Victory, idle.Tick(0.1f, new IdleInput { Won = true }));
        Assert.AreEqual(IdleMove.Scribble, idle.Tick(0.1f, new IdleInput { Typing = true }));
        Assert.AreEqual(IdleMove.Panic, idle.Tick(0.1f, new IdleInput { Panic = true }));
        Assert.AreEqual(IdleMove.None, idle.Tick(0.1f, new IdleInput { Busy = true }));
        Run(idle, 20f, new IdleInput { Panic = true });
        Assert.AreEqual(IdleMove.Panic, idle.Current, "Tehdit sürerken uyumaz");
    }

    [Test]
    public void Idle_SameSeedSameChoices_DifferentSeedsDesync()
    {
        IdleAnimator a = Idle(7), b = Idle(7);
        var firstFidgetAt = new List<float>();
        for (int seed = 1; seed <= 6; seed++)
        {
            IdleAnimator each = Idle(seed);
            float t = 0f;
            while (each.Tick(0.05f, default) == IdleMove.Breathe && t < 10f) t += 0.05f;
            firstFidgetAt.Add(t);
        }
        for (int i = 0; i < 200; i++) Assert.AreEqual(a.Tick(0.05f, default), b.Tick(0.05f, default), "Aynı oyuncu her istemcide aynı hareketi seçer");
        Assert.Greater(new HashSet<float>(firstFidgetAt).Count, 1, "Karakterler aynı anda sıkılmaz");
    }

    // ---- Pozlar ----

    [Test]
    public void Poses_PlayDeadLiesOnItsSide()
    {
        CharacterPose pose = CharacterPoses.Emote(CharacterPoses.PlayDead, 1f, 1f, 0.45f);
        Assert.AreEqual(90f, pose.Tilt, 0.01f);
        Assert.IsTrue(pose.Left.Active && pose.Right.Active);
    }

    [Test]
    public void Poses_AreFiniteForEveryStyleAndMove()
    {
        foreach (string style in CharacterPoses.AllStyles)
            for (float t = 0f; t < 3f; t += 0.37f)
                AssertFinite(CharacterPoses.Emote(style, t, t, 0.45f), style);
        foreach (IdleMove move in System.Enum.GetValues(typeof(IdleMove)))
            for (float t = 0f; t < 3f; t += 0.37f)
                AssertFinite(CharacterPoses.Idle(move, t, t, 2.4f, 0.03f, 1.6f, 0.45f), move.ToString());

        CharacterPose none = CharacterPoses.Idle(IdleMove.None, 1f, 1f, 2.4f, 0.03f, 1.6f, 0.45f);
        Assert.AreEqual(Vector2.one, none.Scale);
        Assert.IsFalse(none.Left.Active);
    }

    [Test]
    public void Poses_DanceFollowsTheBeat()
    {
        // Aynı ritim zamanında iki dansçı aynı pozdadır (ortak dans).
        CharacterPose a = CharacterPoses.Emote(CharacterPoses.Dance, 0.3f, 1.2f, 0.45f);
        CharacterPose b = CharacterPoses.Emote(CharacterPoses.Dance, 1.7f, 1.2f, 0.45f);
        Assert.AreEqual(a.Lift, b.Lift, 1e-5f);
        Assert.GreaterOrEqual(a.Lift, 0f);
    }

    static void AssertFinite(CharacterPose pose, string what)
    {
        foreach (float v in new[] { pose.Scale.x, pose.Scale.y, pose.Tilt, pose.Turn, pose.Lift, pose.Shift, pose.Left.Lift, pose.Right.Side })
            Assert.IsFalse(float.IsNaN(v) || float.IsInfinity(v), what);
        Assert.Greater(pose.Scale.x, 0.5f, what);
        Assert.Greater(pose.Scale.y, 0.5f, what);
    }

    // ---- Ortak dans ----

    [Test]
    public void DanceSync_NearbyDancersShareTheEarliestBeat()
    {
        var positions = new List<Vector2> { new Vector2(0, 0), new Vector2(2, 0), new Vector2(4, 0), new Vector2(20, 0) };
        var starts = new List<float> { 5f, 3f, 7f, 1f };
        var groups = new List<int>();
        var origins = new List<float>();
        DanceSync.Solve(positions, starts, 3f, groups, origins);

        Assert.AreEqual(groups[0], groups[1]);
        Assert.AreEqual(groups[1], groups[2], "Zincirleme yakınlık da aynı grup");
        Assert.GreaterOrEqual(groups[0], 0);
        Assert.AreEqual(-1, groups[3], "Uzaktaki tek başına dans eder");
        Assert.AreEqual(3f, origins[0]);
        Assert.AreEqual(3f, origins[2]);
        Assert.AreEqual(1f, origins[3]);
    }

    // ---- Çark ----

    [Test]
    public void Wheel_SectorsGoClockwiseFromTop()
    {
        Assert.AreEqual(0, EmoteWheelMath.SectorAt(new Vector2(0, -100), 8, 30f));
        Assert.AreEqual(2, EmoteWheelMath.SectorAt(new Vector2(100, 0), 8, 30f));
        Assert.AreEqual(4, EmoteWheelMath.SectorAt(new Vector2(0, 100), 8, 30f));
        Assert.AreEqual(6, EmoteWheelMath.SectorAt(new Vector2(-100, 0), 8, 30f));
        Assert.AreEqual(-1, EmoteWheelMath.SectorAt(new Vector2(10, 10), 8, 30f), "Ortada bırakınca seçim yok");
        for (int i = 0; i < 8; i++)
            Assert.AreEqual(i, EmoteWheelMath.SectorAt(EmoteWheelMath.SectorDirection(i, 8) * 100f, 8, 30f));
    }

    [Test]
    public void Settings_UnknownWheelKeyFallsBackToT()
    {
        var settings = new GameSettings { emoteWheelKey = "Escape" };
        settings.Clamp();
        Assert.AreEqual("T", settings.emoteWheelKey);
        settings.emoteWheelKey = "G";
        settings.Clamp();
        Assert.AreEqual("G", settings.emoteWheelKey);
        CollectionAssert.DoesNotContain(EmoteInput.WheelKeyOptions, "R", "R doldurma tuşu");
    }

    // ---- Ağ ----

    [Test]
    public void NetCodec_RoundTrips()
    {
        foreach (int index in new[] { -1, 0, 7 })
            foreach (bool scratch in new[] { false, true })
            {
                int token = EmoteNetCodec.Encode(123, index, scratch);
                EmoteNetCodec.Decode(token, out int seq, out int gotIndex, out bool gotScratch);
                Assert.AreEqual(123, seq);
                Assert.AreEqual(index, gotIndex);
                Assert.AreEqual(scratch, gotScratch);
            }
        Assert.AreEqual(-1, EmoteNetCodec.Decode(EmoteNetCodec.None));
        Assert.AreNotEqual(EmoteNetCodec.Encode(1, 0, false), EmoteNetCodec.Encode(2, 0, false), "Aynı emote tekrar başlayınca da değişir");
    }

    [Test]
    public void NetLimit_HostAcceptsAboutOneRequestPerSecond()
    {
        GameConfig config = ScriptableObject.CreateInstance<GameConfig>();
        var limiter = new RpcRateLimiter(1f, config.emoteRequestsPerSecond);
        int accepted = 0;
        for (int i = 0; i < 100; i++) if (limiter.Allow(0, i * 0.05f)) accepted++; // 5 sn boyunca saniyede 20 istek
        Assert.LessOrEqual(accepted, 6);
        Assert.GreaterOrEqual(accepted, 4);
        Object.DestroyImmediate(config);
    }

    // ---- Botlar ----

    [Test]
    public void Bots_DanceOnceWhenTheyWin()
    {
        var bot = new BotEmotes(1, 0f, 0f, 10f, 5f);
        Assert.AreEqual(BotEmotes.DanceId, bot.OnWin());
        Assert.IsNull(bot.OnWin());
        bot.Reset();
        Assert.AreEqual(BotEmotes.DanceId, bot.OnWin());
    }

    [Test]
    public void Bots_TauntRespectsChanceAndCooldown()
    {
        var always = new BotEmotes(1, 1f, 0f, 10f, 5f);
        Assert.AreEqual(BotEmotes.TauntId, always.OnElimination());
        Assert.IsNull(always.OnElimination(), "Bekleme sürüyor");
        always.Tick(5.1f, false);
        Assert.AreEqual(BotEmotes.TauntId, always.OnElimination());

        var never = new BotEmotes(1, 0f, 0f, 10f, 0f);
        for (int i = 0; i < 20; i++) Assert.IsNull(never.OnElimination());
    }

    [Test]
    public void Bots_WaveAfterStayingSafe()
    {
        var bot = new BotEmotes(2, 0f, 1f, 4f, 0f);
        Assert.IsNull(bot.Tick(3f, true));
        Assert.IsNull(bot.Tick(3f, false), "Tehlike güven süresini sıfırlar");
        Assert.IsNull(bot.Tick(3.9f, true));
        Assert.AreEqual(BotEmotes.WaveId, bot.Tick(0.2f, true));
    }

    [Test]
    public void Bots_SafeOnlyFarFromDangers()
    {
        var dangers = new List<DangerZone> { new DangerZone(new Vector2(10, 0), 1f) };
        Assert.IsTrue(BotEmotes.IsSafe(Vector2.zero, dangers, 5f));
        Assert.IsFalse(BotEmotes.IsSafe(new Vector2(6, 0), dangers, 5f));
        Assert.IsTrue(BotEmotes.IsSafe(Vector2.zero, null, 5f));
    }

    // ---- Başarımlar ----

    [Test]
    public void PlayDeadWatch_CountsCreatureThatPassedBy()
    {
        var watch = new PlayDeadWatch(1.5f, 3f);
        Assert.IsFalse(watch.Tick(true, 5f, false));
        Assert.IsFalse(watch.Tick(true, 1f, false));
        Assert.IsFalse(watch.Tick(true, 2f, false));
        Assert.IsTrue(watch.Tick(true, 3.5f, false), "Yaklaşıp uzaklaştı");
        Assert.IsFalse(watch.Tick(true, 4f, false), "Bir kez sayılır");

        Assert.IsFalse(watch.Tick(true, 1f, false));
        Assert.IsFalse(watch.Tick(true, 1f, true), "Vuruldu: sayılmaz");
        Assert.IsFalse(watch.Tick(true, 4f, false));

        Assert.IsFalse(watch.Tick(true, 1f, false));
        Assert.IsFalse(watch.Tick(false, 1f, false), "Taklit bozuldu");
        Assert.IsFalse(watch.Tick(true, 4f, false));
    }

    [Test]
    public void Achievements_PoliteNeedsTenWavesInOneMatch()
    {
        var polite = new AchievementDefinition { id = "kibar", name = "Kibar", kind = AchievementKind.EmotesUsed, tags = new[] { "wave" }, perMatch = true, target = 10 };
        var dance = new AchievementDefinition { id = "dans", name = "Dans", kind = AchievementKind.GroupDance, target = 1 };
        var book = new AchievementBook(new[] { polite, dance });
        var counter = new EmoteMatchCounter();

        for (int i = 0; i < 9; i++) book.RecordEmote(AchievementKind.EmotesUsed, "wave", counter.Count("wave"));
        book.RecordEmote(AchievementKind.EmotesUsed, "dance", counter.Count("dance"));
        Assert.IsFalse(book.IsUnlocked("kibar"));
        counter.BeginMatch();
        book.RecordEmote(AchievementKind.EmotesUsed, "wave", counter.Count("wave"));
        Assert.IsFalse(book.IsUnlocked("kibar"), "Yeni maçta sayı baştan");
        for (int i = 0; i < 9; i++) book.RecordEmote(AchievementKind.EmotesUsed, "wave", counter.Count("wave"));
        Assert.IsTrue(book.IsUnlocked("kibar"));

        Assert.IsFalse(book.IsUnlocked("dans"));
        book.RecordEmote(AchievementKind.GroupDance, null, 1);
        Assert.IsTrue(book.IsUnlocked("dans"));
    }
}
