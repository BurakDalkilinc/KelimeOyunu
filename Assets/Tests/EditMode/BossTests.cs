using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;

/// <summary>Boss testleri: can, vuruş açısı/menzili, ödül, en yakını hedefleme ve Godzilla kelimesi.</summary>
public class BossTests
{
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

    CreatureModel Boss(int hp, Vector2 at, PlayerState target)
    {
        var word = new WordEntry
        {
            id = "godzilla", display = "Godzilla", category = WordEntry.CategoryAttack, scope = WordEntry.ScopeTarget,
            tags = new[] { "boss" }, stats = new WordStats { damage = 1, speed = 2f, duration = 40f, radius = 1.3f, hp = hp },
        };
        var model = new CreatureModel(word, target, at, 2f, 1, 0.4f, 40f, arena);
        TagRegistry.Apply(model, word.tags, new SpawnContext(0, 1, config));
        return model;
    }

    [Test]
    public void BossTag_GivesHealthFromStats_AndChasesNearest()
    {
        var target = new PlayerState(1, "a", 3);
        CreatureModel boss = Boss(12, Vector2.zero, target);

        Assert.IsTrue(boss.IsBoss);
        Assert.AreEqual(12, boss.BossHealth);
        Assert.AreEqual(12, boss.BossMaxHealth);
        Assert.IsTrue(boss.Persistent);
        Assert.IsTrue(boss.TargetsNearest);
        Assert.AreEqual(1.3f, boss.Radius, 0.001f, "gövde kelimenin yarıçapında");
        Assert.AreEqual(3f, CreatureSpriteScale.ForRadius(boss.Radius), "dev görünür (tam sayı kat)");
        Assert.AreEqual(1f, CreatureSpriteScale.ForRadius(0.4f));
        Assert.AreEqual("Godzilla 12/12", BossRules.Label(boss));
    }

    [Test]
    public void Hitting_InFrontAndInRange_Works_BehindOrFar_DoesNot()
    {
        var hitter = new PlayerState(1, "a", 100);
        CreatureModel boss = Boss(170, new Vector2(2.5f, 0f), hitter);
        var list = new List<CreatureModel> { boss };

        Assert.AreEqual(0, BossRules.HitBosses(list, hitter, Vector2.zero, Vector2.left, config, apply: true), "arkası dönük");
        Assert.AreEqual(170, boss.BossHealth);

        Assert.AreEqual(1, BossRules.HitBosses(list, hitter, Vector2.zero, Vector2.right, config, apply: false));
        Assert.AreEqual(170, boss.BossHealth, "apply false canı düşürmez");

        Assert.AreEqual(1, BossRules.HitBosses(list, hitter, Vector2.zero, Vector2.right, config, apply: true));
        Assert.AreEqual(160, boss.BossHealth);

        Assert.AreEqual(0, BossRules.HitBosses(list, hitter, new Vector2(-6f, 0f), Vector2.right, config, apply: true), "uzakta");
        Assert.AreEqual(1, BossRules.HitBosses(list, hitter, new Vector2(2.4f, 0f), Vector2.left, config, apply: true), "içindeyken her yöne vurur");
    }

    [Test]
    public void LastHitter_KillsBoss_AndGetsHealth_OrShieldIfFull()
    {
        var weak = new PlayerState(1, "a", 100);
        weak.TakeDamage(67);
        var full = new PlayerState(2, "b", 100);
        CreatureModel boss = Boss(20, new Vector2(1.5f, 0f), weak);
        var list = new List<CreatureModel> { boss };

        BossRules.HitBosses(list, full, Vector2.zero, Vector2.right, config, apply: true);
        Assert.IsFalse(boss.IsFinished);
        Assert.IsFalse(full.Status.HasShield);

        BossRules.HitBosses(list, weak, Vector2.zero, Vector2.right, config, apply: true);
        Assert.IsTrue(boss.IsFinished, "can bitince ölür");
        Assert.AreEqual(weak, boss.LastBossHitter);
        Assert.AreEqual(63, weak.Health.Current, "son vuran +30 can");

        CreatureModel second = Boss(10, new Vector2(1.5f, 0f), full);
        BossRules.HitBosses(new List<CreatureModel> { second }, full, Vector2.zero, Vector2.right, config, apply: true);
        Assert.AreEqual(100, full.Health.Current);
        Assert.IsTrue(full.Status.HasShield, "canı tamsa kalkan alır");
    }

    [Test]
    public void DeadBoss_CannotBeHitAgain()
    {
        var hitter = new PlayerState(1, "a", 3);
        CreatureModel boss = Boss(1, new Vector2(1.5f, 0f), hitter);
        var list = new List<CreatureModel> { boss };

        BossRules.HitBosses(list, hitter, Vector2.zero, Vector2.right, config, apply: true);
        Assert.AreEqual(0, BossRules.HitBosses(list, hitter, Vector2.zero, Vector2.right, config, apply: true));
    }

    [Test]
    public void ShoveCooldown_CustomSeconds_ForBossHits()
    {
        var cooldown = new ShoveCooldown(3f);
        Assert.IsTrue(cooldown.TryUse(0.5f));
        Assert.AreEqual(0.5f, cooldown.Remaining, 0.001f);
        cooldown.Tick(0.6f);
        Assert.IsTrue(cooldown.IsReady);
    }

    [Test]
    public void Bot_PicksNearestBoss_OnlyWhenHealthyInRangeAndNotMelee()
    {
        var bot = new PlayerState(1, "bot", 100);
        CreatureModel far = Boss(5, new Vector2(10f, 0f), bot);
        CreatureModel near = Boss(5, new Vector2(4f, 0f), bot);
        var list = new List<CreatureModel> { far, near };

        Assert.AreSame(near, BossRules.PickBossToAttack(list, bot, Vector2.zero, config));

        config.botBossAggroRange = 1f;
        Assert.IsNull(BossRules.PickBossToAttack(list, bot, Vector2.zero, config), "menzil dışı");
        config.botBossAggroRange = 14f;

        bot.TakeDamage(100 - config.botBossAttackMinHealth + 1);
        Assert.IsNull(BossRules.PickBossToAttack(list, bot, Vector2.zero, config), "canı az: kaçar");

        var armed = new PlayerState(2, "b", 100);
        armed.Status.ArmWeapon(new WordEntry { id = "silah", display = "Silah", stats = new WordStats() }, 1, 10f);
        Assert.AreSame(near, BossRules.PickBossToAttack(list, armed, Vector2.zero, config), "ateşli silahlı bot da saldırır");
        Assert.AreEqual(config.botBossShootStandoff, BossRules.ShootStandoff(armed, config), "silahlı bot uzakta durup ateş eder");
        Assert.AreEqual(0f, BossRules.ShootStandoff(bot, config), "silahsız yanına gider");

        var melee = new PlayerState(3, "c", 100);
        melee.Status.ArmWeapon(new WordEntry { id = "kilic", display = "Kılıç", tags = new[] { "weapon", "melee" }, stats = new WordStats() }, 1, 10f);
        Assert.IsNull(BossRules.PickBossToAttack(list, melee, Vector2.zero, config), "yakın dövüş silahlı bot boss'a vurmaz");
    }

    [Test]
    public void BossHealth_CapAt20Players_NeverAboveTwiceTheWord()
    {
        var target = new PlayerState(1, "a", 100);
        foreach (int hp in new[] { 80, 100, 120, 220 })
        {
            CreatureModel boss = Boss(hp, Vector2.zero, target);
            BossRules.ScaleForPlayers(boss, 20, config);
            Assert.LessOrEqual(boss.BossMaxHealth, hp * 2, "20 kişide boss canı tavanı aşmaz");
            Assert.Greater(boss.BossMaxHealth, hp, "kalabalıkta yine artar");
        }
        Assert.AreEqual(200, BossRules.ScaledHealth(100, 20, config), "Yeti 20 kişide 200 can = 20 vuruş");
    }

    [Test]
    public void Bullet_HitsBoss_ForHalfDamage_AndStops()
    {
        var shooter = new PlayerState(1, "a", 100);
        CreatureModel boss = Boss(100, new Vector2(3f, 0f), shooter);
        var gun = new WordEntry { id = "tabanca", display = "Tabanca", tags = new[] { "weapon" }, stats = new WordStats { damage = 20, speed = 20f } };
        CreatureModel bullet = WeaponFire.Build(shooter, gun, Vector2.zero, Vector2.right, config, arena);

        for (int i = 0; i < 30 && !bullet.IsFinished; i++)
            bullet.TickProjectile(0.02f, null, config.playerRadius, new List<CreatureModel> { boss });

        Assert.IsTrue(bullet.IsFinished, "mermi boss'ta biter");
        Assert.IsTrue(bullet.StruckCreature);
        Assert.AreEqual(100 - Mathf.RoundToInt(20 * config.bossBulletDamageFactor), boss.BossHealth, "yarım hasar");
        Assert.AreSame(shooter, boss.LastBossHitter);
        Assert.IsTrue(WeaponFire.TryAimAtNearestKillable(new List<CreatureModel> { boss }, Vector2.zero, 10f, out _), "bot boss'a nişan alır");
    }

    [Test]
    public void Boss_DecaysOverTime_WithoutReward()
    {
        var target = new PlayerState(1, "a", 100);
        CreatureModel boss = Boss(100, Vector2.zero, target);
        Assert.IsFalse(boss.DecayBoss(1f, config.bossDecayPercentPerSecond));
        Assert.AreEqual(98, boss.BossHealth, "saniyede %2");

        for (int i = 0; i < 4; i++) boss.DecayBoss(0.25f, config.bossDecayPercentPerSecond); // Kesirler birikir
        Assert.AreEqual(96, boss.BossHealth);

        bool died = false;
        for (int i = 0; i < 60 && !died; i++) died = boss.DecayBoss(1f, config.bossDecayPercentPerSecond);
        Assert.IsTrue(died, "kimse vurmasa da ~50 sn'de biter");
        Assert.IsTrue(boss.IsFinished);
        Assert.IsNull(boss.LastBossHitter, "eriyerek biten boss'un bitireni yok");

        CreatureModel frozen = Boss(100, Vector2.zero, target);
        Assert.IsFalse(frozen.DecayBoss(10f, 0f));
        Assert.AreEqual(100, frozen.BossHealth, "0 = erimez");
    }

    [Test]
    public void BotBrain_BossAttack_ApproachesHoldsAndBacksOff_FacingBoss()
    {
        var brain = new BotBrain(config, arena, new System.Random(1));
        Vector2 bossAt = new Vector2(6f, 0f);
        var dangers = new List<DangerZone> { new DangerZone(bossAt, 1.3f) };
        float stand = 1.3f + config.playerRadius + config.botBossStandoff;

        Vector2 move = brain.ThinkBossAttack(Vector2.zero, dangers, bossAt, 1.3f, out Vector2 face);
        Assert.Greater(move.x, 0.9f, "uzaktan boss'a yaklaşır (kendi tehlike alanından kaçmaz)");
        Assert.Greater(face.x, 0.99f);

        Vector2 holdAt = bossAt - new Vector2(stand, 0f);
        Assert.AreEqual(Vector2.zero, brain.ThinkBossAttack(holdAt, dangers, bossAt, 1.3f, out face), "menzilde durur");
        Assert.Greater(face.x, 0.99f, "yüzü boss'a dönük");
        Assert.LessOrEqual(stand - 1.3f, config.shoveRange, "durduğu yerden vurabilir");

        Vector2 tooClose = bossAt - new Vector2(1.4f, 0f);
        Assert.Less(brain.ThinkBossAttack(tooClose, dangers, bossAt, 1.3f, out face).x, -0.9f, "çok yakın: geri çekilir");

        dangers.Add(new DangerZone(new Vector2(1f, 0f), 1f)); // Başka bir tehlike (örn. ateş)
        Assert.Less(brain.ThinkBossAttack(Vector2.zero, dangers, bossAt, 1.3f, out face).x, 0f, "başka tehlikeden yine kaçar");
    }

    [Test]
    public void BossHealth_GrowsWithAlivePlayers_BotsHitSlower()
    {
        var target = new PlayerState(1, "a", 3);
        CreatureModel boss = Boss(12, Vector2.zero, target);
        BossRules.ScaleForPlayers(boss, 20, config);
        Assert.AreEqual(Mathf.Min(12 + 19 * config.bossHealthPerExtraPlayer, 24), boss.BossMaxHealth, "en çok iki katı");
        Assert.AreEqual(boss.BossMaxHealth, boss.BossHealth);

        CreatureModel few = Boss(100, Vector2.zero, target);
        BossRules.ScaleForPlayers(few, 3, config);
        Assert.AreEqual(100 + 2 * config.bossHealthPerExtraPlayer, few.BossMaxHealth, "az kişide ek oyuncu başı bir vuruş");

        CreatureModel solo = Boss(12, Vector2.zero, target);
        BossRules.ScaleForPlayers(solo, 1, config);
        Assert.AreEqual(12, solo.BossMaxHealth, "tek kişide değişmez");

        var bot = new PlayerState(2, "bot", 3, isBot: true);
        Assert.Greater(BossRules.HitCooldown(bot, config), BossRules.HitCooldown(target, config), "bot daha seyrek vurur");
    }

    [Test]
    public void GodzillaWord_IsABoss()
    {
        WordEntry word = WordDatabase.LoadFromResources(50).Lookup("gojira").Entry;
        Assert.IsNotNull(word);
        Assert.AreEqual("godzilla", word.id);
        CollectionAssert.Contains(word.tags, "boss");
        Assert.Greater(word.stats.hp, 0);
    }
}
