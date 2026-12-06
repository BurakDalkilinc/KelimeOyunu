using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;

/// <summary>Fareyle nişan ve atış fiziği: sapma, nişan açılması, geri tepme, bot tepki süresi, ağ açı kodu, isabet itişi ve veri.</summary>
public class AimAndShotTests
{
    class FakeWorld : ICreatureWorld
    {
        readonly List<PlayerState> players = new List<PlayerState>();
        readonly Dictionary<int, Vector2> positions = new Dictionary<int, Vector2>();
        public readonly List<KeyValuePair<int, Vector2>> Pushes = new List<KeyValuePair<int, Vector2>>();

        public IReadOnlyList<PlayerState> Players => players;

        public PlayerState Add(int id, Vector2 position)
        {
            var player = new PlayerState(id, "P" + id, 3);
            players.Add(player);
            positions[id] = position;
            return player;
        }

        public bool TryGetPosition(int playerId, out Vector2 position) => positions.TryGetValue(playerId, out position);

        public bool TryApplyKnockback(int playerId, Vector2 distance)
        {
            Pushes.Add(new KeyValuePair<int, Vector2>(playerId, distance));
            return true;
        }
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

    static WordEntry Gun(float spread = 0f, float recoil = 0f, float interval = 0f, int shots = 10, params string[] extraTags)
    {
        var tags = new List<string> { "weapon" };
        tags.AddRange(extraTags);
        return new WordEntry
        {
            id = "silah", display = "Silah", category = WordEntry.CategoryDefense, scope = WordEntry.ScopeSelf,
            tags = tags.ToArray(),
            stats = new WordStats { damage = 1f, speed = 16f, duration = 15f, radius = 0.3f, count = shots,
                                    spread = spread, recoil = recoil, fireInterval = interval },
        };
    }

    static float AngleBetween(Vector2 a, Vector2 b) => Vector2.Angle(a, b);

    // ---- Sapma ve nişan açılması ----

    [Test]
    public void Deviate_StaysWithinMaxDegrees_AndUsesBothSides()
    {
        var random = new System.Random(5);
        bool left = false, right = false;
        for (int i = 0; i < 200; i++)
        {
            Vector2 dir = ShotSpread.Deviate(Vector2.right, 10f, random);
            Assert.LessOrEqual(AngleBetween(Vector2.right, dir), 10.01f);
            Assert.AreEqual(1f, dir.magnitude, 0.001f);
            if (dir.y > 0f) left = true;
            if (dir.y < 0f) right = true;
        }
        Assert.IsTrue(left && right, "Sapma iki yöne de olmalı");
    }

    [Test]
    public void Deviate_ZeroSpread_KeepsDirection()
    {
        Vector2 dir = ShotSpread.Deviate(new Vector2(0f, 3f), 0f, new System.Random(1));
        Assert.AreEqual(0f, AngleBetween(Vector2.up, dir), 0.001f);
    }

    [Test]
    public void BaseSpread_UsesWordValue_OrConfigDefault()
    {
        config.weaponDefaultSpread = 3f;
        Assert.AreEqual(1.5f, ShotSpread.BaseSpread(Gun(spread: 1.5f), config), 0.0001f);
        Assert.AreEqual(3f, ShotSpread.BaseSpread(Gun(), config), 0.0001f);
    }

    [Test]
    public void Bloom_GrowsWithShots_CapsAtMax_AndRecovers()
    {
        config.weaponBloomPerShot = 4f;
        config.weaponBloomMax = 10f;
        config.weaponBloomRecoverSeconds = 0.4f;
        var spread = new ShotSpread();

        spread.OnShot(config);
        Assert.AreEqual(4f, spread.Bloom, 0.0001f);
        for (int i = 0; i < 5; i++) spread.OnShot(config);
        Assert.AreEqual(10f, spread.Bloom, 0.0001f, "Açılma en fazla weaponBloomMax");

        spread.Tick(0.2f, config);
        Assert.AreEqual(5f, spread.Bloom, 0.01f, "Yarı sürede yarısı toparlanır");
        spread.Tick(0.3f, config);
        Assert.AreEqual(0f, spread.Bloom, 0.0001f, "~0.4 sn'de tamamen toparlanır");
    }

    [Test]
    public void Current_AddsMovingPenalty()
    {
        config.weaponDefaultSpread = 2f;
        config.weaponMovingSpread = 6f;
        var spread = new ShotSpread();
        Assert.AreEqual(2f, spread.Current(Gun(), false, config), 0.0001f);
        Assert.AreEqual(8f, spread.Current(Gun(), true, config), 0.0001f, "Koşarken ateş isabeti düşürür");
    }

    // ---- Geri tepme ----

    [Test]
    public void Recoil_PushesOppositeToShot()
    {
        Vector2 push = Recoil.Push(Vector2.right, Gun(recoil: 0.4f), config);
        Assert.AreEqual(-0.4f, push.x, 0.0001f);
        Assert.AreEqual(0f, push.y, 0.0001f);
    }

    [Test]
    public void Recoil_UsesConfigDefault_WhenWordHasNone()
    {
        config.weaponDefaultRecoil = 0.07f;
        Assert.AreEqual(0.07f, Recoil.Distance(Gun(), config), 0.0001f);
        Assert.AreEqual(Vector2.zero, Recoil.Push(Vector2.zero, Gun(), config));
    }

    // ---- Atış (ShotTracker) ----

    [Test]
    public void TryShoot_SpendsShot_AppliesSpread_AndBuildsRecoil()
    {
        config.weaponBloomPerShot = 0f;
        config.weaponMovingSpread = 0f;
        var tracker = new ShotTracker(config, new System.Random(3));
        var shooter = new PlayerState(1, "a", 3);
        WeaponTag.Arm(shooter, Gun(spread: 5f, recoil: 0.3f), config);
        int before = shooter.Status.WeaponShots;

        Assert.IsTrue(tracker.TryShoot(shooter, Vector2.zero, Vector2.right, false, false, arena, out ShotResult shot));
        Assert.AreEqual(before - 1, shooter.Status.WeaponShots);
        Assert.LessOrEqual(AngleBetween(Vector2.right, shot.Direction), 5.01f);
        Assert.AreEqual(shot.Direction.x * -0.3f, shot.Recoil.x, 0.0001f, "Geri tepme gerçek atış yönünün tersine");
        Assert.IsNotNull(shot.Projectile);
        Assert.IsTrue(shot.Projectile.IsProjectile);
    }

    [Test]
    public void TryShoot_RespectsWeaponFireInterval()
    {
        var tracker = new ShotTracker(config, new System.Random(3));
        var shooter = new PlayerState(1, "a", 3);
        WeaponTag.Arm(shooter, Gun(interval: 0.5f), config);

        Assert.IsTrue(tracker.TryShoot(shooter, Vector2.zero, Vector2.right, false, false, arena, out _));
        Assert.IsFalse(tracker.TryShoot(shooter, Vector2.zero, Vector2.right, false, false, arena, out _), "Atış hızı dolmadı");
        shooter.Status.Tick(0.3f);
        Assert.IsFalse(tracker.TryShoot(shooter, Vector2.zero, Vector2.right, false, false, arena, out _));
        shooter.Status.Tick(0.25f);
        Assert.IsTrue(tracker.TryShoot(shooter, Vector2.zero, Vector2.right, false, false, arena, out _));
    }

    [Test]
    public void TryShoot_GrowsBloom_ForThatShooterOnly()
    {
        config.weaponBloomPerShot = 3f;
        var tracker = new ShotTracker(config, new System.Random(3));
        var shooter = new PlayerState(1, "a", 3);
        WeaponTag.Arm(shooter, Gun(), config);

        tracker.TryShoot(shooter, Vector2.zero, Vector2.right, false, false, arena, out _);
        Assert.AreEqual(3f, tracker.SpreadOf(1).Bloom, 0.0001f);
        Assert.AreEqual(0f, tracker.SpreadOf(2).Bloom, 0.0001f);
    }

    [Test]
    public void TryShoot_WithoutWeapon_Fails()
    {
        var tracker = new ShotTracker(config, new System.Random(3));
        Assert.IsFalse(tracker.TryShoot(new PlayerState(1, "a", 3), Vector2.zero, Vector2.right, false, false, arena, out _));
    }

    [Test]
    public void Trigger_HeldFiresOnlyAutomaticWeapons()
    {
        Assert.IsTrue(ShotTracker.TriggerAllows(Gun(), true), "Yeni basış her silahta ateş eder");
        Assert.IsFalse(ShotTracker.TriggerAllows(Gun(), false), "Yarı otomatik: basılı tutmak seri atmaz");
        Assert.IsTrue(ShotTracker.TriggerAllows(Gun(0f, 0f, 0f, 10, WeaponFire.AutomaticTag), false));
    }

    [Test]
    public void FireInterval_UsesWordValue_OrConfigDefault()
    {
        config.weaponShotIntervalSeconds = 0.35f;
        Assert.AreEqual(0.1f, WeaponFire.FireInterval(Gun(interval: 0.1f), config), 0.0001f);
        Assert.AreEqual(0.35f, WeaponFire.FireInterval(Gun(), config), 0.0001f);
    }

    // ---- Bot nişanı ----

    [Test]
    public void BotAim_WaitsReactionTime_ThenReady()
    {
        config.botReactionMinSeconds = 0.2f;
        config.botReactionMaxSeconds = 0.5f;
        config.botAimDifficulty = BotAimDifficulty.Normal;
        var aim = new BotAim(new System.Random(9));
        object target = new object();

        Assert.IsFalse(aim.Ready(target, config), "Hedefi ilk görünce hemen ateş etmez");
        Assert.GreaterOrEqual(aim.ReactionSeconds, 0.2f);
        Assert.LessOrEqual(aim.ReactionSeconds, 0.5f);
        aim.Tick(0.6f);
        Assert.IsTrue(aim.Ready(target, config));
    }

    [Test]
    public void BotAim_NewTarget_RestartsReaction()
    {
        var aim = new BotAim(new System.Random(9));
        object first = new object(), second = new object();
        aim.Ready(first, config);
        aim.Tick(1f);
        Assert.IsTrue(aim.Ready(first, config));
        Assert.IsFalse(aim.Ready(second, config), "Hedef değişince bekleme yeniden başlar");
        Assert.IsFalse(aim.Ready(null, config));
    }

    [Test]
    public void BotAim_ErrorAndReaction_FollowDifficulty()
    {
        config.botAimErrorEasy = 14f; config.botAimErrorNormal = 8f; config.botAimErrorHard = 3f;
        config.botAimDifficulty = BotAimDifficulty.Easy;
        Assert.AreEqual(14f, BotAim.ErrorDegrees(config));
        config.botAimDifficulty = BotAimDifficulty.Hard;
        Assert.AreEqual(3f, BotAim.ErrorDegrees(config));
        Assert.Less(BotAim.ReactionScale(config), 1f);
        config.botAimDifficulty = BotAimDifficulty.Normal;
        Assert.AreEqual(8f, BotAim.ErrorDegrees(config));
    }

    [Test]
    public void TryAimForBot_ReportsTarget()
    {
        var world = new FakeWorld();
        PlayerState shooter = world.Add(1, Vector2.zero);
        PlayerState near = world.Add(2, new Vector2(3f, 0f));
        world.Add(3, new Vector2(8f, 0f));

        Assert.IsTrue(WeaponFire.TryAimForBot(shooter, Vector2.zero, world, null, 10f, out Vector2 dir, out object target));
        Assert.AreSame(near, target);
        Assert.AreEqual(1f, dir.x, 0.001f);
    }

    // ---- Ağ: nişan açısı ----

    [Test]
    public void AimAngleCodec_RoundTripsWithinOneStep()
    {
        for (int deg = 0; deg < 360; deg += 7)
        {
            float r = deg * Mathf.Deg2Rad;
            var dir = new Vector2(Mathf.Cos(r), Mathf.Sin(r));
            Vector2 back = AimAngleCodec.Decode(AimAngleCodec.Encode(dir));
            Assert.LessOrEqual(AngleBetween(dir, back), 360f / 256f, "Açı " + deg);
        }
    }

    [Test]
    public void AimAngleCodec_Sanitize_RejectsBadInput()
    {
        Assert.IsFalse(AimAngleCodec.TrySanitize(new Vector2(float.NaN, 1f), out _));
        Assert.IsFalse(AimAngleCodec.TrySanitize(new Vector2(float.PositiveInfinity, 0f), out _));
        Assert.IsFalse(AimAngleCodec.TrySanitize(Vector2.zero, out _));
        Assert.IsTrue(AimAngleCodec.TrySanitize(new Vector2(30f, 40f), out Vector2 dir));
        Assert.AreEqual(1f, dir.magnitude, 0.0001f, "Uzun vektör birim vektöre çevrilir (hileli yön kabul edilmez)");
    }

    // ---- Mermi isabeti ----

    [Test]
    public void BulletHit_PushesVictimAlongShot_AndRaisesHitEvent()
    {
        config.bulletHitPush = 0.5f;
        var world = new FakeWorld();
        PlayerState shooter = world.Add(1, Vector2.zero);
        PlayerState victim = world.Add(2, new Vector2(3f, 0f));
        CreatureModel bullet = WeaponFire.Build(shooter, Gun(), Vector2.zero, Vector2.right, config, arena);

        int raised = -1;
        System.Action<int> listener = id => raised = id;
        ShotEvents.Hit += listener;
        try
        {
            var hits = new List<CreatureHit>();
            for (int i = 0; i < 120 && !bullet.IsFinished; i++) CreatureDriver.Advance(bullet, 1f / 60f, world, config, hits, null);
        }
        finally { ShotEvents.Hit -= listener; }

        Assert.AreEqual(2, victim.Health.Current, "Mermi hasar verdi");
        Assert.AreEqual(1, world.Pushes.Count);
        Assert.AreEqual(2, world.Pushes[0].Key);
        Assert.AreEqual(0.5f, world.Pushes[0].Value.x, 0.001f, "Vurulan atış yönünde itilir");
        Assert.AreEqual(1, raised, "Atanın nişangâhına isabet bildirilir");
    }

    [Test]
    public void BulletReachingRangeEnd_IsSpent()
    {
        config.weaponRange = 2f;
        var world = new FakeWorld();
        PlayerState shooter = world.Add(1, Vector2.zero);
        CreatureModel bullet = WeaponFire.Build(shooter, Gun(), Vector2.zero, Vector2.right, config, arena);
        var hits = new List<CreatureHit>();
        for (int i = 0; i < 120 && !bullet.IsFinished; i++) CreatureDriver.Advance(bullet, 1f / 60f, world, config, hits, null);

        Assert.IsTrue(bullet.IsFinished);
        Assert.IsTrue(bullet.ProjectileSpent, "Hiçbir şeye değmeden menzil sonunda düştü (ok saplanır)");
    }

    // ---- Veri ----

    [Test]
    public void EveryRangedWeapon_HasSpreadAndFireInterval()
    {
        WordDatabase words = WordDatabase.LoadFromResources(config.maxWordLength);
        int ranged = 0;
        foreach (WordEntry word in words.Words)
        {
            if (!word.HasTag("weapon") || MeleeRules.IsMelee(word)) continue;
            ranged++;
            Assert.Greater(word.stats.spread, 0f, word.id + ": spread yazmalı");
            Assert.Greater(word.stats.fireInterval, 0f, word.id + ": fireInterval yazmalı");
        }
        Assert.Greater(ranged, 10);
    }

    [Test]
    public void ShotSounds_InWords_ExistAsAudio()
    {
        WordDatabase words = WordDatabase.LoadFromResources(config.maxWordLength);
        var names = new HashSet<string> { config.weaponShotSound, config.hitmarkerSound };
        foreach (WordEntry word in words.Words)
            if (!string.IsNullOrEmpty(word.shotSound)) names.Add(word.shotSound);

        foreach (string name in names)
            Assert.IsNotNull(Resources.Load<AudioClip>("Audio/" + name), name + " ses dosyası yok");
    }
}
