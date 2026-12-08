using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using Random = System.Random;

/// <summary>
/// Silah kutusu testleri ("counter.crates"): kelime verisi, silah havuzu, kutu sayısı, paraşütle iniş ve açma,
/// kutu silahı (5 atış, oyuncuyu yalnızca iter, tehditle biter), vurulabilen tehdit ("shootable": ejderha), botlar ve yazılar.
/// </summary>
public class WeaponCrateTests
{
    class FakeWorld : ICreatureWorld
    {
        readonly List<PlayerState> players = new List<PlayerState>();
        readonly Dictionary<int, Vector2> positions = new Dictionary<int, Vector2>();
        public readonly List<Vector2> Pushes = new List<Vector2>();

        public IReadOnlyList<PlayerState> Players => players;

        public PlayerState Add(int id, Vector2 position, int health = 3)
        {
            var player = new PlayerState(id, "P" + id, health);
            players.Add(player);
            positions[id] = position;
            return player;
        }

        public void Move(int id, Vector2 position) => positions[id] = position;

        public bool TryGetPosition(int playerId, out Vector2 position) => positions.TryGetValue(playerId, out position);

        public bool TryApplyKnockback(int playerId, Vector2 distance)
        {
            Pushes.Add(distance);
            return true;
        }
    }

    class CollectingSink : ICreatureSink
    {
        public readonly List<CreatureModel> Models = new List<CreatureModel>();
        public void Spawn(CreatureModel model, string label) => Models.Add(model);
    }

    static readonly string[] Rains = { "meteor_yagmuru", "asit_yagmuru", "bomba_yagmuru", "ok_yagmuru", "yildirim_firtinasi", "uydu_dusmesi" };

    static WordDatabase words;
    static List<WordEntry> pool;
    ArenaBounds arena;
    GameConfig config;

    [OneTimeSetUp]
    public void LoadWords()
    {
        words = WordDatabase.LoadFromResources(50);
        pool = WeaponCrateRules.BuildPool(words.Words);
    }

    [SetUp]
    public void SetUp()
    {
        arena = new ArenaBounds(new Vector2(30f, 20f));
        config = ScriptableObject.CreateInstance<GameConfig>();
    }

    [TearDown]
    public void TearDown()
    {
        if (config != null) Object.DestroyImmediate(config);
    }

    FakeWorld Players(int count)
    {
        var world = new FakeWorld();
        for (int i = 1; i <= count; i++) world.Add(i, new Vector2(-12f + i * 1.2f, -8f));
        return world;
    }

    GlobalThreat Start(string wordId, FakeWorld world, IReadOnlyList<WordEntry> cratePool, int seed = 1)
        => new GlobalThreat(words.FindById(wordId), null, config, arena, world, new Random(seed), new CollectingSink(), null,
                            words.FindById, null, cratePool);

    static List<WeaponDrop> Crates(GlobalThreat threat)
    {
        var crates = new List<WeaponDrop>();
        foreach (WeaponDrop drop in threat.Weapons.Drops) if (drop.IsCrate) crates.Add(drop);
        return crates;
    }

    // ---- Kelime verisi ----

    [Test]
    public void Words_ShadowRains_DropCrates_AndKeepTheirShadows()
    {
        foreach (string id in Rains)
        {
            WordEntry word = words.FindById(id);
            Assert.IsNotNull(word, id);
            Assert.IsTrue(ThreatSpec.HasCrates(word), id + " kutu düşürmeli");
            Assert.AreEqual(ThreatSpec.ShadowsType, word.counter.type, id + " gölge çözümü yerinde kalır");
        }
    }

    [TestCase("ejderha", 240)]
    [TestCase("anka_kusu", 160)]
    [TestCase("ates_devi", 300)]
    public void Words_SingleCreatureThreats_AreShootable_WithHealth_AndDropCrates(string id, int hp)
    {
        WordEntry word = words.FindById(id);
        Assert.IsTrue(word.HasTag("shootable"));
        Assert.AreEqual(hp, word.stats.hp);
        Assert.IsTrue(ThreatSpec.HasCrates(word));
        Assert.AreEqual("cave", word.counter.type, "Mağara da yerinde kalır");
    }

    [Test]
    public void Words_ShelterThreats_DoNotDropCrates()
    {
        foreach (string id in new[] { "atom_bombasi", "tsunami", "zombi_suru", "anahtar_istilasi", "backrooms", "yer_lav" })
            Assert.IsFalse(ThreatSpec.HasCrates(words.FindById(id)), id);
    }

    [Test]
    public void ShootableTag_IsKnown()
    {
        Assert.IsTrue(TagRegistry.IsKnown("shootable"));
    }

    // ---- Havuz ve sayı ----

    [Test]
    public void Pool_IsRangedWeaponsOnly_FromTags()
    {
        Assert.Greater(pool.Count, 5);
        CollectionAssert.Contains(pool, words.FindById("tabanca"));
        CollectionAssert.Contains(pool, words.FindById("tufek"));
        CollectionAssert.Contains(pool, words.FindById("arbalet"));
        CollectionAssert.DoesNotContain(pool, words.FindById("kilic"), "Yakın dövüş silahı kutudan çıkmaz");
        foreach (WordEntry weapon in pool)
        {
            Assert.IsTrue(weapon.HasTag("weapon"), weapon.id);
            Assert.AreNotEqual(WordEntry.ScopeGlobal, weapon.scope, weapon.id);
            Assert.IsFalse(MeleeRules.IsMelee(weapon), weapon.id);
        }
    }

    [Test]
    public void Pool_FromNothing_IsEmpty()
    {
        Assert.AreEqual(0, WeaponCrateRules.BuildPool(null).Count);
    }

    [TestCase(20, 6)]
    [TestCase(9, 3)]
    [TestCase(3, 1)]
    [TestCase(0, 1)]
    public void Count_IsAThirdOfAlivePlayers_AtLeastOne(int alive, int expected)
    {
        Assert.AreEqual(expected, WeaponCrateRules.GetCount(alive, config));
    }

    // ---- Tehdit akışı ----

    [Test]
    public void Threat_MeteorShower_DropsCrates_WithRandomPoolWeapons()
    {
        FakeWorld world = Players(12);
        GlobalThreat threat = Start("meteor_yagmuru", world, pool);

        List<WeaponDrop> crates = Crates(threat);
        Assert.AreEqual(WeaponCrateRules.GetCount(12, config), crates.Count);
        foreach (WeaponDrop crate in crates)
        {
            CollectionAssert.Contains(pool, crate.Weapon);
            Assert.AreSame(threat, crate.Crate);
            Assert.AreEqual(ThreatSpec.CratesType, crate.SnapshotType);
            Assert.IsFalse(crate.IsLanded, "Paraşütle iner");
            Assert.IsTrue(arena.Contains(crate.Position));
        }
    }

    [Test]
    public void Threat_WithoutPool_OrWithoutCrates_DropsNoCrates()
    {
        Assert.AreEqual(0, Crates(Start("meteor_yagmuru", Players(9), null)).Count, "Havuz yoksa kutu yok");
        Assert.AreEqual(0, Crates(Start("atom_bombasi", Players(9), pool)).Count, "Sığınaklı tehditte kutu yok");
    }

    [Test]
    public void Threat_Dragon_DropsCrates_NextToItsCaves()
    {
        GlobalThreat threat = Start("ejderha", Players(9), pool);
        Assert.Greater(threat.Zones.Zones.Count, 0);
        Assert.AreEqual(3, Crates(threat).Count);
    }

    [Test]
    public void Crate_CannotBeOpenedWhileFalling_ThenArmsTheOpener()
    {
        FakeWorld world = Players(9);
        GlobalThreat threat = Start("meteor_yagmuru", world, pool);
        WeaponDrop crate = Crates(threat)[0];
        PlayerState opener = world.Players[0];
        world.Move(opener.Id, crate.Position);

        threat.Tick(config.weaponCrateFallSeconds * 0.5f);
        Assert.IsFalse(opener.Status.HasWeapon, "Havadaki kutu açılmaz");
        Assert.IsTrue(threat.Weapons.Drops.Contains(crate));

        threat.Tick(config.weaponCrateFallSeconds);
        Assert.IsTrue(opener.Status.HasWeapon);
        Assert.IsTrue(opener.Status.IsCrateWeapon);
        Assert.AreSame(crate.Weapon, opener.Status.Weapon);
        Assert.AreEqual(config.crateWeaponAmmo, opener.Status.WeaponShots);
        Assert.IsFalse(threat.Weapons.Drops.Contains(crate), "Açılan kutu yerden kalkar");
    }

    [Test]
    public void Crate_FullInventory_CannotOpenAnother()
    {
        FakeWorld world = Players(9);
        GlobalThreat threat = Start("meteor_yagmuru", world, pool);
        WeaponDrop crate = Crates(threat)[0];
        PlayerState armed = world.Players[0];
        armed.Status.ArmWeapon(words.FindById("tabanca"), 6, 15f); // Üç yuva da dolu
        armed.Status.ArmWeapon(words.FindById("tufek"), 5, 15f);
        armed.Status.ArmWeapon(words.FindById("kilic"), 1, 15f);
        world.Move(armed.Id, crate.Position);

        threat.Tick(config.weaponCrateFallSeconds + 0.1f);
        Assert.IsFalse(armed.Status.IsCrateWeapon);
        Assert.IsTrue(threat.Weapons.Drops.Contains(crate));
    }

    [Test]
    public void ThreatEnd_TakesCrateWeaponsAway_ButNotWrittenWeapons()
    {
        FakeWorld world = Players(9);
        GlobalThreat threat = Start("meteor_yagmuru", world, pool);
        PlayerState crateHolder = world.Players[0];
        PlayerState writtenHolder = world.Players[1];
        WeaponCrateRules.Arm(crateHolder, words.FindById("tabanca"), config, threat);
        writtenHolder.Status.ArmWeapon(words.FindById("tabanca"), 6, 500f);

        for (int i = 0; i < 4000 && threat.Phase != ThreatPhase.Finished; i++) threat.Tick(0.05f);

        Assert.AreEqual(ThreatPhase.Finished, threat.Phase);
        Assert.IsFalse(crateHolder.Status.HasWeapon, "Kutu silahı tehditle biter");
        Assert.IsTrue(writtenHolder.Status.HasWeapon, "Yazılan silah değişmez");
        Assert.AreEqual(0, threat.Weapons.Drops.Count, "Alınmayan kutular kaybolur");
    }

    [Test]
    public void DisarmAll_OnlyTouchesThatThreatsCrates()
    {
        FakeWorld world = Players(2);
        object first = new object(), second = new object();
        WeaponCrateRules.Arm(world.Players[0], words.FindById("tabanca"), config, first);
        WeaponCrateRules.Arm(world.Players[1], words.FindById("tabanca"), config, second);

        Assert.AreEqual(1, WeaponCrateRules.DisarmAll(world, first));
        Assert.IsFalse(world.Players[0].Status.HasWeapon);
        Assert.IsTrue(world.Players[1].Status.IsCrateWeapon);
    }

    [Test]
    public void CrateWeapon_LastShot_DropsIt_AndWrittenWeaponIsNotACrateWeapon()
    {
        var player = new PlayerState(1, "a", 3);
        WeaponCrateRules.Arm(player, words.FindById("tabanca"), config, new object());
        for (int i = 0; i < config.crateWeaponAmmo; i++)
        {
            Assert.IsTrue(player.Status.TryUseWeaponShot(0f, out _));
        }
        Assert.IsFalse(player.Status.HasWeapon);
        Assert.IsFalse(player.Status.IsCrateWeapon);

        player.Status.ArmWeapon(words.FindById("tabanca"), 6, 15f);
        Assert.IsFalse(player.Status.IsCrateWeapon);
    }

    [Test]
    public void CarriedItem_StolenCrateWeapon_StaysACrateWeapon()
    {
        object threat = new object();
        var owner = new PlayerState(1, "a", 3);
        var finder = new PlayerState(2, "b", 3);
        WeaponCrateRules.Arm(owner, words.FindById("tabanca"), config, threat);

        CarriedItem item = CarriedItem.TakeFrom(owner);
        Assert.AreSame(threat, item.Crate);
        item.GiveTo(finder);
        Assert.AreSame(threat, finder.Status.CrateSource);
    }

    // ---- Mermi ----

    [Test]
    public void CrateBullet_PushesPlayer_WithoutDamage()
    {
        var world = new FakeWorld();
        PlayerState shooter = world.Add(1, Vector2.zero);
        PlayerState target = world.Add(2, new Vector2(4f, 0f));

        CreatureModel bullet = WeaponFire.Build(shooter, words.FindById("tufek"), Vector2.zero, Vector2.right, config, arena, fromCrate: true);
        var hits = new List<CreatureHit>();
        for (int i = 0; i < 120 && !bullet.IsFinished; i++) CreatureDriver.Advance(bullet, 1f / 60f, world, config, hits, null);

        Assert.AreEqual(3, target.Health.Current, "Kutu silahı can götürmez");
        Assert.AreEqual(1, world.Pushes.Count);
        Assert.AreEqual(config.shoveDistance * config.crateWeaponPushFactor, world.Pushes[0].magnitude, 0.001f);
        Assert.Greater(world.Pushes[0].x, 0f, "Merminin yönünde iter");
    }

    [Test]
    public void WrittenBullet_StillDamages()
    {
        var world = new FakeWorld();
        PlayerState shooter = world.Add(1, Vector2.zero);
        PlayerState target = world.Add(2, new Vector2(4f, 0f), health: 100);

        CreatureModel bullet = WeaponFire.Build(shooter, words.FindById("tufek"), Vector2.zero, Vector2.right, config, arena);
        var hits = new List<CreatureHit>();
        for (int i = 0; i < 120 && !bullet.IsFinished; i++) CreatureDriver.Advance(bullet, 1f / 60f, world, config, hits, null);

        Assert.AreEqual(66, target.Health.Current, "Tüfek 34 hasar verir");
        Assert.AreEqual(1, world.Pushes.Count, "Normal mermi de vurduğunu hafifçe iter");
        Assert.AreEqual(config.bulletHitPush, world.Pushes[0].magnitude, 0.001f, "Kutu silahının itişi değil, yalnızca isabet itişi");
    }

    // ---- Vurulabilen tehdit ----

    CreatureModel Dragon(PlayerState target, Vector2 at)
        => CreatureFactory.CreateAttack(words.FindById("ejderha"), target, at, config, arena, 0, 1);

    [Test]
    public void Dragon_IsShootable_WithItsHealth_ButNotABoss()
    {
        var world = new FakeWorld();
        CreatureModel dragon = Dragon(world.Add(1, Vector2.zero), new Vector2(5f, 5f));

        Assert.IsTrue(dragon.IsShootable);
        Assert.IsFalse(dragon.IsBoss);
        Assert.IsTrue(dragon.HasHealthBar);
        Assert.AreEqual(240, dragon.BossMaxHealth);
        StringAssert.EndsWith("240/240", BossRules.Label(dragon));
    }

    [Test]
    public void Bullet_DamagesShootableThreat_ByWeaponDamage_AndStops()
    {
        var world = new FakeWorld();
        PlayerState shooter = world.Add(1, Vector2.zero);
        PlayerState behind = world.Add(2, new Vector2(8f, 0f));
        CreatureModel dragon = Dragon(shooter, new Vector2(4f, 0f));

        CreatureModel bullet = WeaponFire.Build(shooter, words.FindById("tufek"), Vector2.zero, Vector2.right, config, arena, fromCrate: true);
        var creatures = new List<CreatureModel> { dragon, bullet };
        var hits = new List<CreatureHit>();
        for (int i = 0; i < 120 && !bullet.IsFinished; i++) CreatureDriver.Advance(bullet, 1f / 60f, world, config, hits, null, creatures);

        Assert.AreEqual(206, dragon.BossHealth, "Tüfek tehdide tam hasar (34) verir");
        Assert.IsFalse(dragon.IsFinished);
        Assert.IsNull(bullet.KilledCreature);
        Assert.AreEqual(0, world.Pushes.Count, "Mermi ejderhada durur");
        Assert.AreEqual(3, behind.Health.Current);
    }

    [Test]
    public void KillingShootableThreat_RewardsTheShooter()
    {
        var world = new FakeWorld();
        PlayerState shooter = world.Add(1, Vector2.zero, health: 3);
        shooter.TakeDamage(1);
        CreatureModel dragon = Dragon(shooter, new Vector2(4f, 0f));
        dragon.TakeBossHit(shooter, dragon.BossHealth - 1);

        CreatureModel bullet = WeaponFire.Build(shooter, words.FindById("tabanca"), Vector2.zero, Vector2.right, config, arena, fromCrate: true);
        var creatures = new List<CreatureModel> { dragon, bullet };
        var hits = new List<CreatureHit>();
        for (int i = 0; i < 120 && !bullet.IsFinished; i++) CreatureDriver.Advance(bullet, 1f / 60f, world, config, hits, null, creatures);

        Assert.IsTrue(dragon.IsFinished);
        Assert.AreSame(dragon, bullet.KilledCreature);
        Assert.AreEqual(3, shooter.Health.Current, "Öldüren 1 can kazanır");
    }

    [Test]
    public void Shove_DoesNotHitShootableThreat()
    {
        var world = new FakeWorld();
        PlayerState hitter = world.Add(1, Vector2.zero);
        CreatureModel dragon = Dragon(hitter, new Vector2(config.shoveRange * 0.5f, 0f));
        Assert.AreEqual(0, BossRules.HitBosses(new[] { dragon }, hitter, Vector2.zero, Vector2.right, config, apply: true));
        Assert.AreEqual(240, dragon.BossHealth);
    }

    // ---- Botlar ----

    [Test]
    public void BotAim_PrefersShootableThreat_OverPlayers()
    {
        var world = new FakeWorld();
        PlayerState bot = world.Add(1, Vector2.zero);
        world.Add(2, new Vector2(2f, 0f));
        CreatureModel dragon = Dragon(bot, new Vector2(0f, 5f));

        Assert.IsTrue(WeaponFire.TryAimForBot(bot, Vector2.zero, world, new[] { dragon }, 10f, out Vector2 direction));
        Assert.AreEqual(Vector2.up, direction);
    }

    [Test]
    public void Refuge_UnarmedBot_RunsToCrate_WhenCloserThanCave_ArmedBotGoesToCave()
    {
        FakeWorld world = Players(9);
        GlobalThreat threat = Start("ejderha", world, pool);
        var threats = new List<GlobalThreat> { threat };
        WeaponDrop crate = Crates(threat)[0];
        PlayerState bot = world.Players[0];

        Assert.IsTrue(RefugeFinder.TryGetRefuge(threats, bot, crate.Position, out Vector2 point));
        Assert.AreEqual(crate.Position, point, "Kutunun yanındaki bot önce kutuyu kapar");

        bot.Status.ArmWeapon(words.FindById("tabanca"), 6, 15f);
        Assert.IsTrue(RefugeFinder.TryGetRefuge(threats, bot, crate.Position, out point));
        bool isCave = false;
        foreach (SafeZone zone in threat.Zones.Zones) if (zone.Position == point) isCave = true;
        Assert.IsTrue(isCave, "Silahlı bot mağaraya gider");
    }

    [Test]
    public void Refuge_InShadowRain_UnarmedBotRunsToNearestCrate()
    {
        FakeWorld world = Players(9);
        GlobalThreat threat = Start("meteor_yagmuru", world, pool);
        PlayerState bot = world.Players[0];

        Assert.IsTrue(RefugeFinder.TryGetRefuge(new List<GlobalThreat> { threat }, bot, Vector2.zero, out Vector2 point));
        threat.Weapons.TryGetNearest(Vector2.zero, out WeaponDrop nearest);
        Assert.AreEqual(nearest.Position, point);
    }

    // ---- Yazılar ----

    [Test]
    public void Texts_CrateZoneName_AlarmHint_AndWeaponLine()
    {
        Assert.AreEqual(Loc.T("zone.crates"), ThreatText.GetZoneName(ThreatSpec.CratesType));
        StringAssert.Contains(Loc.T("threat.hint_crates"), ThreatText.GetAlarm(words.FindById("meteor_yagmuru"), 0));
        StringAssert.DoesNotContain(Loc.T("threat.hint_crates"), ThreatText.GetAlarm(words.FindById("atom_bombasi"), 5));

        var player = new PlayerState(1, "a", 3);
        WeaponCrateRules.Arm(player, words.FindById("tabanca"), config, new object());
        Assert.AreEqual(Loc.F("weapon.crate", words.FindById("tabanca").LocalizedDisplay, config.crateWeaponAmmo, Loc.T("weapon.key_space")),
            WeaponText.Describe(WeaponInventoryView.From(player.Status.Inventory), false));
    }
}
