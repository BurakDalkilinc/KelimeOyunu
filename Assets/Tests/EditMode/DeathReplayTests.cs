using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;

/// <summary>
/// Ölüm tekrarı: ölüm nedeni kaydı (her hasar yolu), itiş kredisi, kendini öldürme, ağ paketi, ölüm cümlesi seçimi,
/// kayıt halkası ve tekrar zamanlaması, ölüm bildirimi listesi, ölüm başarımları.
/// </summary>
public class DeathReplayTests
{
    class FakeWorld : ICreatureWorld
    {
        readonly List<PlayerState> players = new List<PlayerState>();
        readonly Dictionary<int, Vector2> positions = new Dictionary<int, Vector2>();

        public IReadOnlyList<PlayerState> Players => players;

        public PlayerState Add(int id, Vector2 position, int health = 1)
        {
            var player = new PlayerState(id, "P" + id, health);
            players.Add(player);
            positions[id] = position;
            return player;
        }

        public bool TryGetPosition(int playerId, out Vector2 position) => positions.TryGetValue(playerId, out position);
        public bool TryApplyKnockback(int playerId, Vector2 distance) => true;
    }

    GameConfig config;
    ArenaBounds arena;

    [SetUp]
    public void SetUp()
    {
        config = ScriptableObject.CreateInstance<GameConfig>();
        config.arenaSize = new Vector2(34f, 19f);
        arena = new ArenaBounds(config.arenaSize);
    }

    [TearDown]
    public void TearDown()
    {
        if (config != null) Object.DestroyImmediate(config);
    }

    static WordEntry Word(string id, string category, string scope, params string[] tags) => new WordEntry
    {
        id = id, display = id, category = category, scope = scope, tags = tags,
        stats = new WordStats { damage = 1f, speed = 16f, duration = 15f, radius = 0.3f, count = 10 },
    };

    // ---- PlayerState: neden kaydı ----

    [Test]
    public void LethalDamage_RecordsCause_NonLethalDoesNot()
    {
        var player = new PlayerState(1, "A", 2);
        var cause = new DamageCause(DamageKind.Creature, "ejderha", 5);

        player.TakeDamage(1, cause);
        Assert.IsTrue(player.LastDeathCause.IsUnknown, "Ölmeyen hasar neden yazmaz");

        player.TakeDamage(1, cause);
        Assert.IsFalse(player.IsAlive);
        Assert.AreEqual(cause, player.LastDeathCause);
    }

    [Test]
    public void ShieldedHit_DoesNotRecordCause()
    {
        var player = new PlayerState(1, "A", 1);
        player.Status.ApplyShield(1, 10f);
        player.TakeDamage(5, new DamageCause(DamageKind.Bullet, "tufek", 2));
        Assert.IsTrue(player.IsAlive);
        Assert.IsTrue(player.LastDeathCause.IsUnknown);
    }

    [Test]
    public void CauseIsKnown_WhenDiedEventFires()
    {
        var player = new PlayerState(1, "A", 1);
        DamageCause seen = DamageCause.Unknown;
        player.Health.Died += () => seen = player.LastDeathCause;
        player.TakeDamage(1, new DamageCause(DamageKind.Cactus));
        Assert.AreEqual(DamageKind.Cactus, seen.Kind, "Ölüm olayını dinleyen nedeni hemen okuyabilmeli");
    }

    [Test]
    public void Eliminate_RecordsCause_AndOldSignatureIsUnknown()
    {
        var a = new PlayerState(1, "A", 3);
        a.Eliminate(new DamageCause(DamageKind.RedLight, "kirmizi_isik", 4));
        Assert.AreEqual(DamageKind.RedLight, a.LastDeathCause.Kind);
        Assert.AreEqual(4, a.LastDeathCause.SourceId);

        var b = new PlayerState(2, "B", 3);
        b.TakeDamage(3);
        Assert.IsFalse(b.IsAlive);
        Assert.IsTrue(b.LastDeathCause.IsUnknown, "Eski imza 'bilinmeyen neden'");
    }

    [Test]
    public void InvulnerablePlayer_IsNotEliminated_AndKeepsNoCause()
    {
        var player = new PlayerState(1, "A", 1);
        player.MakeInvulnerable();
        player.Eliminate(new DamageCause(DamageKind.Lava));
        Assert.IsTrue(player.IsAlive);
        Assert.IsTrue(player.LastDeathCause.IsUnknown);
    }

    // ---- İtiş kredisi ----

    [Test]
    public void PushedIntoLava_WithinCreditTime_IsCreditedToPusher()
    {
        config.pushCreditSeconds = 3f;
        var victim = new PlayerState(1, "A", 3);
        victim.Status.MarkPushed(new DamageCause(DamageKind.Shove, null, 7), config.pushCreditSeconds);
        victim.Status.Tick(2.5f);

        victim.Eliminate(new DamageCause(DamageKind.Lava));

        Assert.IsTrue(victim.LastDeathCause.Pushed);
        Assert.AreEqual(7, victim.LastDeathCause.SourceId);
        Assert.AreEqual(DamageKind.Lava, victim.LastDeathCause.Kind, "Tür düştüğü yer kalır");
    }

    [Test]
    public void PushCredit_ExpiresAfterSeconds()
    {
        var victim = new PlayerState(1, "A", 3);
        victim.Status.MarkPushed(new DamageCause(DamageKind.Shove, null, 7), 3f);
        victim.Status.Tick(3.1f);

        victim.Eliminate(new DamageCause(DamageKind.Chasm));

        Assert.IsFalse(victim.LastDeathCause.Pushed);
        Assert.IsFalse(victim.LastDeathCause.HasSource, "Süre geçti: kendi düştü");
    }

    [Test]
    public void PushCredit_KeepAlive_CoversFallAnimation()
    {
        var credit = new PushCredit();
        credit.Mark(new DamageCause(DamageKind.Shove, null, 2), 0.2f);
        credit.KeepAlive(1f);
        credit.Tick(0.9f);
        Assert.IsTrue(credit.IsActive);

        var expired = new PushCredit();
        expired.KeepAlive(1f);
        Assert.IsFalse(expired.IsActive, "Kredi yoksa KeepAlive yenisini açmaz");
    }

    [Test]
    public void PushCredit_DoesNotApplyToCreatureOrSelf()
    {
        var push = new DamageCause(DamageKind.Shove, null, 7);
        var creature = new DamageCause(DamageKind.Creature, "zombi", 3);
        Assert.AreEqual(creature, DeathCauseRules.Resolve(creature, push, 1), "Yaratık kendi sahibine yazılır");

        var lava = new DamageCause(DamageKind.Lava);
        Assert.AreEqual(lava, DeathCauseRules.Resolve(lava, new DamageCause(DamageKind.Shove, null, 1), 1), "Kendini itme sayılmaz");
        Assert.AreEqual(lava, DeathCauseRules.Resolve(lava, null, 1));
    }

    [Test]
    public void PushCredit_IgnoresSourcelessPush_AndClearsWithStatus()
    {
        var player = new PlayerState(1, "A", 3);
        player.Status.MarkPushed(new DamageCause(DamageKind.Creature, "bomba"), 3f);
        Assert.IsFalse(player.Status.PushCredit.IsActive, "Kaynaksız itiş kaydedilmez");

        player.Status.MarkPushed(new DamageCause(DamageKind.Shove, null, 2), 3f);
        player.Status.Clear();
        Assert.IsFalse(player.Status.PushCredit.IsActive);
    }

    [Test]
    public void PushWithCreatureWord_KeepsWordForSentence()
    {
        var push = new DamageCause(DamageKind.Creature, "boks_eldiveni", 4);
        DamageCause resolved = DeathCauseRules.Resolve(new DamageCause(DamageKind.Threat, "tsunami", 9), push, 1);
        Assert.IsTrue(resolved.Pushed);
        Assert.AreEqual(4, resolved.SourceId);
        Assert.AreEqual("boks_eldiveni", resolved.WordId);
    }

    [Test]
    public void SelfInflicted_IsRecognized()
    {
        Assert.IsTrue(DeathCauseRules.IsSelfInflicted(new DamageCause(DamageKind.Creature, "bomba", 3), 3));
        Assert.IsFalse(DeathCauseRules.IsSelfInflicted(new DamageCause(DamageKind.Creature, "bomba", 4), 3));
        Assert.IsFalse(DeathCauseRules.IsSelfInflicted(new DamageCause(DamageKind.Lava), 3));
    }

    // ---- Hasar yolları ----

    [Test]
    public void Bullet_KillsWithBulletCause_FromShooter_AndMarksPushCredit()
    {
        var world = new FakeWorld();
        PlayerState shooter = world.Add(1, Vector2.zero, 3);
        PlayerState victim = world.Add(2, new Vector2(3f, 0f), 1);
        WordEntry gun = Word("tufek", WordEntry.CategoryDefense, WordEntry.ScopeSelf, "weapon");
        CreatureModel bullet = WeaponFire.Build(shooter, gun, Vector2.zero, Vector2.right, config, arena);

        var hits = new List<CreatureHit>();
        for (int i = 0; i < 120 && !bullet.IsFinished; i++) CreatureDriver.Advance(bullet, 1f / 60f, world, config, hits, null);

        Assert.IsFalse(victim.IsAlive);
        Assert.AreEqual(DamageKind.Bullet, victim.LastDeathCause.Kind);
        Assert.AreEqual("tufek", victim.LastDeathCause.WordId);
        Assert.AreEqual(1, victim.LastDeathCause.SourceId);
    }

    [Test]
    public void Creature_Cause_UsesSummoner()
    {
        WordEntry dragon = Word("ejderha", WordEntry.CategoryAttack, WordEntry.ScopeTarget);
        var model = new CreatureModel(dragon, null, Vector2.zero, 1f, 1, 0.5f, 5f, arena) { SummonerId = 6 };
        Assert.AreEqual(new DamageCause(DamageKind.Creature, "ejderha", 6), model.Cause);

        var shooter = new PlayerState(3, "S", 1);
        model.MakeProjectile(shooter, Vector2.right);
        Assert.AreEqual(new DamageCause(DamageKind.Bullet, "ejderha", 3), model.Cause, "Mermide atan oyuncu");
    }

    [Test]
    public void Melee_KillsWithMeleeCause()
    {
        var world = new FakeWorld();
        PlayerState me = world.Add(1, Vector2.zero, 3);
        PlayerState victim = world.Add(2, new Vector2(0.5f, 0f), 1);
        WordEntry sword = Word("kilic", WordEntry.CategoryDefense, WordEntry.ScopeSelf, "weapon", "melee");

        MeleeRules.Strike(me, Vector2.zero, Vector2.right, sword, world, config, true, new List<PlayerState>());

        Assert.IsFalse(victim.IsAlive);
        Assert.AreEqual(new DamageCause(DamageKind.Melee, "kilic", 1), victim.LastDeathCause);
    }

    [Test]
    public void MapBlast_KillsWithThreatCause_FromWriter()
    {
        var world = new FakeWorld();
        PlayerState writer = world.Add(1, Vector2.zero, 3);
        PlayerState victim = world.Add(2, new Vector2(4f, 0f), 1);
        WordEntry nuke = Word("atom_bombasi", WordEntry.CategoryThreat, WordEntry.ScopeGlobal);

        new MapBlastEffect().Begin(new ThreatContext(nuke, writer, config, arena, world, new System.Random(1), new SafeZoneField()));

        Assert.IsFalse(victim.IsAlive);
        Assert.AreEqual(new DamageCause(DamageKind.Threat, "atom_bombasi", 1), victim.LastDeathCause);
    }

    [Test]
    public void ThreatContext_Cause_WithoutWriter_HasNoSource()
    {
        var context = new ThreatContext(Word("dalga", WordEntry.CategoryThreat, WordEntry.ScopeGlobal), null, config, arena,
                                        new FakeWorld(), new System.Random(1), new SafeZoneField());
        Assert.IsFalse(context.Cause().HasSource);
        Assert.AreEqual(DamageKind.RedLight, context.Cause(DamageKind.RedLight).Kind);
    }

    // ---- Ağ paketi ----

    [Test]
    public void PackKind_RoundTrips_WithPushedFlag()
    {
        var cause = new DamageCause(DamageKind.Lava, "boks_eldiveni", 12, pushed: true);
        DamageCause back = DamageCause.Unpack(cause.PackKind(), cause.WordId, cause.SourceId);
        Assert.AreEqual(cause, back);

        var plain = new DamageCause(DamageKind.Bullet, "tufek", 3);
        Assert.AreEqual(plain, DamageCause.Unpack(plain.PackKind(), "tufek", 3));
        Assert.Less(plain.PackKind(), 0x80);
    }

    [Test]
    public void Unpack_UnknownKind_AndEmptyWord_AreSafe()
    {
        DamageCause cause = DamageCause.Unpack(0x7F, "", -5);
        Assert.AreEqual(DamageKind.Unknown, cause.Kind);
        Assert.IsNull(cause.WordId);
        Assert.AreEqual(DamageCause.NoSource, cause.SourceId);
    }

    // ---- Ölüm cümlesi ----

    static string Fake(string key) => key == "death.someone" ? "Biri" : key == "death.something" ? "bir şey" : "[" + key + "]{0}|{1}";

    [Test]
    public void Group_ChoosesBySituation()
    {
        Assert.AreEqual("self", DeathLineText.Group(new DamageCause(DamageKind.Creature, "bomba", 3), 3));
        Assert.AreEqual("pushed_lava", DeathLineText.Group(new DamageCause(DamageKind.Lava, null, 4, true), 3));
        Assert.AreEqual("pushed_chasm", DeathLineText.Group(new DamageCause(DamageKind.Chasm, null, 4, true), 3));
        Assert.AreEqual("pushed", DeathLineText.Group(new DamageCause(DamageKind.Threat, "dalga", 4, true), 3));
        Assert.AreEqual("creature", DeathLineText.Group(new DamageCause(DamageKind.Creature, "ejderha", 4), 3));
        Assert.AreEqual("lava", DeathLineText.Group(new DamageCause(DamageKind.Lava), 3));
        Assert.AreEqual("unknown", DeathLineText.Group(DamageCause.Unknown, 3));
    }

    [Test]
    public void Key_WrapsAnyPick()
    {
        var cause = new DamageCause(DamageKind.Fire);
        Assert.AreEqual("death.fire.0", DeathLineText.Key(cause, 1, 0));
        Assert.AreEqual("death.fire.1", DeathLineText.Key(cause, 1, 4));
        Assert.AreEqual("death.fire.2", DeathLineText.Key(cause, 1, -1));
    }

    [Test]
    public void Sentence_FillsNames_AndFallsBack()
    {
        var cause = new DamageCause(DamageKind.Creature, "ejderha", 4);
        Assert.AreEqual("[death.creature.0]Ahmet|Ejderha", DeathLineText.Sentence(cause, 1, "Ahmet", "Ejderha", 0, Fake));
        Assert.AreEqual("[death.creature.0]Biri|bir şey", DeathLineText.Sentence(cause, 1, null, " ", 0, Fake));
        Assert.AreEqual("[death.creature.0]<b>Ahmet</b>|<b>Ejderha</b>",
                        DeathLineText.Sentence(cause, 1, "Ahmet", "Ejderha", 0, Fake, s => "<b>" + s + "</b>"));
    }

    [Test]
    public void Sentence_BrokenTemplate_DoesNotThrow()
    {
        string line = DeathLineText.Sentence(DamageCause.Unknown, 1, "A", "B", 0, key => key.StartsWith("death.unknown") ? "{5}" : "x");
        Assert.AreEqual("{5}", line);
    }

    [Test]
    public void EveryDeathLine_ExistsInBothLanguages()
    {
        var causes = new List<DamageCause> { new DamageCause(DamageKind.Creature, "x", 3) }; // kendi
        foreach (DamageKind kind in System.Enum.GetValues(typeof(DamageKind)))
        {
            causes.Add(new DamageCause(kind, "x", 2));
            causes.Add(new DamageCause(kind, null, 2, pushed: true));
        }

        foreach (string language in new[] { "tr", "en" })
        {
            LocTable table = Loc.TableFor(language);
            foreach (string key in new[] { "death.someone", "death.something", "replay.tag", "replay.slow", "replay.skip", "replay.by",
                                           "settings.death_replay", "settings.kill_feed" })
                Assert.IsTrue(table.TryGet(key, out _), language + ": " + key);

            foreach (DamageCause cause in causes)
            {
                for (int i = 0; i < DeathLineText.Variants; i++)
                {
                    string key = DeathLineText.Key(cause, 3, i);
                    Assert.IsTrue(table.TryGet(key, out string text), language + ": " + key);
                    Assert.DoesNotThrow(() => string.Format(text, "A", "B"), key);
                }
                string middle = DeathLineText.FeedMiddle(cause, null, key => table.TryGet(key, out string t) ? t : "EKSIK:" + key);
                StringAssert.DoesNotStartWith("EKSIK:", middle, language + " " + cause);
            }
        }
    }

    [Test]
    public void FeedMiddle_ShowsWordOrPlace()
    {
        System.Func<string, string> t = key => key;
        Assert.AreEqual("Ejderha", DeathLineText.FeedMiddle(new DamageCause(DamageKind.Creature, "ejderha", 2), "Ejderha", t));
        Assert.AreEqual("death.place.lava", DeathLineText.FeedMiddle(new DamageCause(DamageKind.Lava, null, 2, true), null, t));
        Assert.AreEqual("Tsunami", DeathLineText.FeedMiddle(new DamageCause(DamageKind.Threat, "tsunami", 2), "Tsunami", t));
        Assert.AreEqual(string.Empty, DeathLineText.FeedMiddle(DamageCause.Unknown, null, t));
    }

    [Test]
    public void FeedSourceId_HidesSelfAndSourceless()
    {
        Assert.AreEqual(4, DeathLineText.FeedSourceId(new DamageCause(DamageKind.Bullet, "tufek", 4), 1));
        Assert.AreEqual(-1, DeathLineText.FeedSourceId(new DamageCause(DamageKind.Bullet, "tufek", 1), 1));
        Assert.AreEqual(-1, DeathLineText.FeedSourceId(new DamageCause(DamageKind.Lava), 1));
    }

    // ---- Kayıt halkası ve zamanlama ----

    [Test]
    public void Ring_WrapsAround_AndIndexesFromNewest()
    {
        var ring = new ReplayRing(3);
        Assert.AreEqual(0, ring.Push());
        Assert.AreEqual(1, ring.Push());
        Assert.AreEqual(2, ring.Push());
        Assert.AreEqual(0, ring.Push(), "Dolunca en eskisinin üstüne yazar");
        Assert.AreEqual(3, ring.Count);

        Assert.AreEqual(0, ring.SlotFromNewest(0));
        Assert.AreEqual(2, ring.SlotFromNewest(1));
        Assert.AreEqual(1, ring.SlotFromNewest(2));
        Assert.AreEqual(-1, ring.SlotFromNewest(3));
    }

    [Test]
    public void Ring_Window_ClampsToAvailableFrames()
    {
        var ring = new ReplayRing(10);
        for (int i = 0; i < 4; i++) ring.Push(); // yuva 0..3
        Assert.AreEqual(4, ring.WindowLength(6));
        Assert.AreEqual(0, ring.SlotInWindow(6, 0), "Pencerenin en eskisi");
        Assert.AreEqual(3, ring.SlotInWindow(6, 3), "En yeni");
        Assert.AreEqual(3, ring.SlotInWindow(6, 99), "Dışarıdaki indeks uca çekilir");
        Assert.AreEqual(0, ring.SlotInWindow(6, -2));

        ring.Clear();
        Assert.AreEqual(-1, ring.SlotInWindow(6, 0));
    }

    [Test]
    public void Ring_FramesFor_RoundsUp()
    {
        Assert.AreEqual(80, ReplayRing.FramesFor(4f, 20));
        Assert.AreEqual(61, ReplayRing.FramesFor(3.01f, 20));
        Assert.AreEqual(1, ReplayRing.FramesFor(0f, 20));
        Assert.Throws<System.ArgumentOutOfRangeException>(() => new ReplayRing(0));
    }

    [Test]
    public void Timeline_LastSecondIsSlowMotion()
    {
        var timeline = new ReplayTimeline(3f, 1f, 0.35f);
        Assert.AreEqual(2f + 1f / 0.35f, timeline.PlaybackSeconds, 0.0001f);
        Assert.AreEqual(1f, timeline.SourceTime(1f), 0.0001f);
        Assert.IsFalse(timeline.IsSlow(1.9f));
        Assert.IsTrue(timeline.IsSlow(2.1f));
        Assert.AreEqual(2f + 0.35f, timeline.SourceTime(3f), 0.0001f, "Ağır çekimde kayıt yavaş ilerler");
        Assert.AreEqual(3f, timeline.SourceTime(100f), 0.0001f, "Ölüm anında durur");
    }

    [Test]
    public void Timeline_FrameIndex_AlignsDeathToLastFrame()
    {
        var timeline = new ReplayTimeline(3f, 1f, 0.35f);
        Assert.AreEqual(59, timeline.FrameIndex(3f, 60, 20), "Ölüm anı son kare");
        Assert.AreEqual(0, timeline.FrameIndex(0f, 60, 20));
        Assert.AreEqual(39, timeline.FrameIndex(2f, 60, 20));

        // Maç yeni başladı: 10 kare var; baştaki zamanlar ilk karede bekler, son saniye yine sona hizalı.
        Assert.AreEqual(0, timeline.FrameIndex(0f, 10, 20));
        Assert.AreEqual(9, timeline.FrameIndex(3f, 10, 20));
        Assert.AreEqual(-1, timeline.FrameIndex(1f, 0, 20));
    }

    // ---- Ölüm bildirimi listesi ----

    [Test]
    public void KillFeedLog_KeepsMaxLines_AndExpires()
    {
        var log = new KillFeedLog<string>(2, 4f);
        log.Add("a", 0f);
        log.Add("b", 1f);
        log.Add("c", 2f);
        CollectionAssert.AreEqual(new[] { "b", "c" }, log.Visible(2f), "En eskisi düşer");
        CollectionAssert.AreEqual(new[] { "c" }, log.Visible(5.5f), "Süresi dolan gider");
        Assert.AreEqual(0.5f, log.LifeFraction(0, 4f), 0.0001f);
        Assert.AreEqual(0, log.Visible(10f).Count);
    }

    // ---- Başarımlar ----

    [Test]
    public void DeathAchievements_SelfPushAndFirstTurn()
    {
        var kinds = new List<string>();

        DeathAchievementRules.Collect(new DamageCause(DamageKind.Creature, "bomba", 1), 1, 1, 3, kinds);
        CollectionAssert.AreEqual(new[] { AchievementKind.SelfElimination }, kinds);

        DeathAchievementRules.Collect(new DamageCause(DamageKind.Lava, null, 1, true), 5, 1, 3, kinds);
        CollectionAssert.AreEqual(new[] { AchievementKind.PushedIntoLava }, kinds);

        DeathAchievementRules.Collect(new DamageCause(DamageKind.Chasm, null, 1, true), 5, 1, 3, kinds);
        CollectionAssert.IsEmpty(kinds, "Uçuruma itmek Nezaket değil");

        DeathAchievementRules.Collect(new DamageCause(DamageKind.Bullet, "tufek", 4), 1, 1, 1, kinds);
        CollectionAssert.AreEqual(new[] { AchievementKind.FirstTurnElimination }, kinds);

        DeathAchievementRules.Collect(new DamageCause(DamageKind.Bullet, "tufek", 4), 2, 1, 1, kinds);
        CollectionAssert.IsEmpty(kinds, "Başkasının ölümü (itme hariç) sayılmaz");
    }

    [Test]
    public void Settings_ReplayAndKillFeed_DefaultOn()
    {
        var settings = new GameSettings();
        Assert.IsTrue(settings.deathReplay);
        Assert.IsTrue(settings.killFeed);
    }
}
