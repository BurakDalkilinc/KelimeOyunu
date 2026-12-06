using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;

/// <summary>Silah envanteri: 3 yuva, şarjör + yedek, doldurma, mermi kutusu, elenince yere düşme, ağ yazısı.</summary>
public class WeaponInventoryTests
{
    class FakeWorld : IPlayerLocator
    {
        readonly List<PlayerState> players = new List<PlayerState>();
        readonly Dictionary<int, Vector2> positions = new Dictionary<int, Vector2>();

        public IReadOnlyList<PlayerState> Players => players;

        public PlayerState Add(int id, Vector2 position)
        {
            var player = new PlayerState(id, "P" + id, 3);
            players.Add(player);
            positions[id] = position;
            return player;
        }

        public void Move(int id, Vector2 position) => positions[id] = position;

        public bool TryGetPosition(int playerId, out Vector2 position) => positions.TryGetValue(playerId, out position);
    }

    static WordDatabase words;
    GameConfig config;

    [OneTimeSetUp]
    public void LoadWords() => words = WordDatabase.LoadFromResources(50);

    [SetUp]
    public void SetUp()
    {
        config = ScriptableObject.CreateInstance<GameConfig>();
        config.arenaSize = new Vector2(34f, 19f);
    }

    [TearDown]
    public void TearDown()
    {
        if (config != null) Object.DestroyImmediate(config);
    }

    static WordEntry Ranged(string id, int magazine, int reserve, float reload = 1f) => new WordEntry
    {
        id = id, display = id, category = WordEntry.CategoryDefense, scope = WordEntry.ScopeSelf, tags = new[] { "weapon" },
        stats = new WordStats { damage = 1f, speed = 16f, radius = 0.3f, magazine = magazine, reserve = reserve, reloadSeconds = reload },
    };

    static WordEntry Melee(string id) => new WordEntry
    {
        id = id, display = id, category = WordEntry.CategoryDefense, scope = WordEntry.ScopeSelf, tags = new[] { "weapon", "melee" },
        stats = new WordStats { damage = 2f, radius = 1.3f, count = 2 },
    };

    WeaponSlot Slot(WordEntry word) => WeaponTag.CreateSlot(word, config);

    static void Shoot(WeaponInventory inventory, int times)
    {
        for (int i = 0; i < times; i++) Assert.IsTrue(inventory.TryUseShot(0f, out _), "Atış " + (i + 1));
    }

    // ---- Yuva ----

    [Test]
    public void CreateSlot_ReadsMagazineReserveAndReload_FromTheWord()
    {
        config.ammoReserveCapFactor = 2f;
        WeaponSlot slot = Slot(Ranged("tabanca", 8, 24, 1.2f));
        Assert.AreEqual(8, slot.Magazine);
        Assert.AreEqual(8, slot.MagazineSize);
        Assert.AreEqual(24, slot.Reserve);
        Assert.AreEqual(48, slot.ReserveCap);
        Assert.AreEqual(1.2f, slot.ReloadSeconds, 0.001f);

        WeaponSlot fallback = Slot(new WordEntry { id = "x", tags = new[] { "weapon" }, stats = new WordStats { count = 3 } });
        Assert.AreEqual(3, fallback.Magazine, "Şarjör yazmıyorsa sayısı");
        Assert.AreEqual(config.weaponDefaultReloadSeconds, fallback.ReloadSeconds, 0.001f);
    }

    [Test]
    public void RealWords_EveryRangedWeapon_HasMagazineAndReserve()
    {
        int checkedCount = 0;
        foreach (WordEntry word in words.Words)
        {
            if (!word.HasTag("weapon") || word.scope == WordEntry.ScopeGlobal || MeleeRules.IsMelee(word)) continue;
            Assert.Greater(word.stats.magazine, 0, word.id + " şarjör");
            Assert.Greater(word.stats.reserve, 0, word.id + " yedek");
            Assert.Greater(word.stats.reloadSeconds, 0f, word.id + " doldurma");
            checkedCount++;
        }
        Assert.Greater(checkedCount, 10);
    }

    // ---- Ekleme ----

    [Test]
    public void Add_FillsEmptySlots_AndTakesTheNewOneInHand()
    {
        var inventory = new WeaponInventory();
        Assert.IsTrue(inventory.Add(Slot(Ranged("a", 5, 5)), false));
        Assert.IsTrue(inventory.Add(Slot(Melee("b")), false));
        Assert.AreEqual(2, inventory.Count);
        Assert.AreEqual(1, inventory.ActiveIndex);
        Assert.AreEqual("b", inventory.Active.Word.id);
    }

    [Test]
    public void Add_SameWeapon_MergesAmmoIntoReserve_UpToTheCap()
    {
        var inventory = new WeaponInventory();
        inventory.Add(Slot(Ranged("a", 5, 10)), false);
        Assert.IsTrue(inventory.CanAccept(Ranged("a", 5, 10)));
        Assert.IsTrue(inventory.Add(Slot(Ranged("a", 5, 10)), false));
        Assert.AreEqual(1, inventory.Count, "Aynı silah ikinci yuvaya girmez");
        Assert.AreEqual(10 * 2, inventory.Active.Reserve, "15 mermi eklenir ama yedek sınırı 20");
    }

    [Test]
    public void Add_WhenFull_ReplacesTheWeaponInHand_OrRefuses()
    {
        var inventory = new WeaponInventory();
        inventory.Add(Slot(Ranged("a", 5, 5)), false);
        inventory.Add(Slot(Ranged("b", 5, 5)), false);
        inventory.Add(Slot(Ranged("c", 5, 5)), false);
        inventory.Select(1);

        Assert.IsFalse(inventory.CanAccept(Ranged("d", 5, 5)));
        Assert.IsFalse(inventory.Add(Slot(Ranged("d", 5, 5)), false), "Yerden kapma: yer yoksa alınmaz");

        Assert.IsTrue(inventory.Add(Slot(Ranged("d", 5, 5)), true), "Yazılan silah eldekinin yerine geçer");
        Assert.AreEqual("d", inventory[1].Word.id);
        Assert.AreEqual(1, inventory.ActiveIndex);
        List<WeaponSlot> lost = inventory.TakeLost();
        Assert.AreEqual(1, lost.Count);
        Assert.AreEqual("b", lost[0].Word.id, "Değişen silah yere düşmek üzere");
        Assert.IsNull(inventory.TakeLost());
    }

    // ---- Seçme ----

    [Test]
    public void Select_EmptySlot_PutsFistsInHand()
    {
        var inventory = new WeaponInventory();
        inventory.Add(Slot(Ranged("a", 5, 5)), false);
        Assert.IsFalse(inventory.IsFistInHand);
        Assert.IsTrue(inventory.Select(2), "Boş yuva seçilir: yumruk");
        Assert.IsTrue(inventory.IsFistInHand);
        Assert.IsFalse(inventory.ActiveUsable);
        Assert.IsTrue(inventory.Select(0));
        Assert.IsFalse(inventory.IsFistInHand);
    }

    [Test]
    public void Cycle_VisitsWeapons_AndFistsOnce()
    {
        var inventory = new WeaponInventory();
        Assert.IsFalse(inventory.Cycle(1), "Silah yoksa tekerlek bir şey yapmaz");

        inventory.Add(Slot(Ranged("a", 5, 5)), false);   // [a, _, _]
        Assert.IsTrue(inventory.Cycle(1));
        Assert.IsTrue(inventory.IsFistInHand, "Silahtan sonra yumruk");
        Assert.AreEqual(1, inventory.ActiveIndex);
        Assert.IsTrue(inventory.Cycle(1));
        Assert.AreEqual(0, inventory.ActiveIndex, "İkinci boş yuva atlanır, başa döner");
        Assert.IsTrue(inventory.Cycle(-1));
        Assert.IsTrue(inventory.IsFistInHand, "Geriye de yumruk durağı var");

        inventory.Add(Slot(Ranged("b", 5, 5)), false);   // Yumruk eldeyken gelen silah o yuvaya
        Assert.AreEqual("b", inventory.Active.Word.id);
        Assert.AreEqual(2, inventory.ActiveIndex);
    }

    // ---- Atış ve doldurma ----

    [Test]
    public void EmptyMagazine_ReloadsFromReserve_AfterTheReloadTime()
    {
        var inventory = new WeaponInventory();
        inventory.Add(Slot(Ranged("a", 2, 3, 1f)), false);
        Shoot(inventory, 2);

        Assert.IsTrue(inventory.IsReloading, "Şarjör bitince kendiliğinden doldurur");
        Assert.IsFalse(inventory.TryUseShot(0f, out _), "Dolarken ateş edilmez");
        inventory.Tick(0.5f);
        Assert.AreEqual(0.5f, inventory.ReloadProgress, 0.01f);
        inventory.Tick(0.6f);
        Assert.IsFalse(inventory.IsReloading);
        Assert.AreEqual(2, inventory.Active.Magazine);
        Assert.AreEqual(1, inventory.Active.Reserve);
    }

    [Test]
    public void StartReload_ManualR_OnlyWhenMagazineNotFullAndReserveLeft()
    {
        var inventory = new WeaponInventory();
        inventory.Add(Slot(Ranged("a", 3, 3, 1f)), false);
        Assert.IsFalse(inventory.StartReload(), "Şarjör dolu");
        Shoot(inventory, 1);
        Assert.IsTrue(inventory.StartReload());
        inventory.Tick(1.1f);
        Assert.AreEqual(3, inventory.Active.Magazine);
        Assert.AreEqual(2, inventory.Active.Reserve);
    }

    [Test]
    public void SwitchingWeapon_CancelsTheReload()
    {
        var inventory = new WeaponInventory();
        inventory.Add(Slot(Ranged("a", 3, 3, 1f)), false);
        inventory.Add(Slot(Melee("b")), false);
        inventory.Select(0);
        Shoot(inventory, 1);
        inventory.StartReload();
        inventory.Select(1);
        Assert.IsFalse(inventory.IsReloading);
        inventory.Tick(2f);
        Assert.AreEqual(2, inventory[0].Magazine, "Yarım kalan doldurma mermi taşımaz");
    }

    [Test]
    public void OutOfAmmo_WeaponStaysInInventory_AndHandSwitchesToAUsableOne()
    {
        var inventory = new WeaponInventory();
        inventory.Add(Slot(Melee("kilic")), false);
        inventory.Add(Slot(Ranged("a", 2, 0)), false);
        Shoot(inventory, 2);

        Assert.AreEqual(2, inventory.Count, "Boş silah envanterde kalır");
        Assert.AreEqual("kilic", inventory.Active.Word.id, "El kullanılabilir silaha geçer");
        Assert.IsFalse(inventory[1].IsUsable);
    }

    [Test]
    public void OnlyEmptyWeapon_HandIsUnarmed_ButHoldsIt()
    {
        var status = new StatusEffects();
        status.ArmWeapon(Slot(Ranged("a", 1, 0)));
        Assert.IsTrue(status.TryUseWeaponShot(0f, out _));
        Assert.IsFalse(status.HasWeapon, "Mermisiz silahla ateş edilmez (Boşluk itiş olur)");
        Assert.AreEqual("a", status.HeldWeapon.id, "Elde yine görünür");
    }

    [Test]
    public void Melee_NeverRunsOut()
    {
        var inventory = new WeaponInventory();
        inventory.Add(Slot(Melee("kilic")), false);
        Shoot(inventory, 20);
        Assert.IsTrue(inventory.ActiveUsable);
    }

    [Test]
    public void ShotInterval_BlocksTheNextShot_UntilTicked()
    {
        var inventory = new WeaponInventory();
        inventory.Add(Slot(Ranged("a", 5, 0)), false);
        Assert.IsTrue(inventory.TryUseShot(0.3f, out _));
        Assert.IsFalse(inventory.TryUseShot(0.3f, out _));
        inventory.Tick(0.31f);
        Assert.IsTrue(inventory.TryUseShot(0.3f, out _));
    }

    // ---- Kutu silahı ----

    [Test]
    public void CrateWeapon_HasNoReserve_VanishesWhenEmptyOrTheThreatEnds()
    {
        var crate = new object();
        var status = new StatusEffects();
        status.ArmWeapon(Ranged("a", 5, 5), 2, 60f, crate);
        Assert.IsTrue(status.IsCrateWeapon);
        Assert.AreEqual(0, status.WeaponReserve);
        Assert.IsFalse(status.Inventory.CanTakeAmmo, "Kutu silahı mermi kutusuyla dolmaz");
        Assert.IsTrue(status.TryUseWeaponShot(0f, out _));
        Assert.IsTrue(status.TryUseWeaponShot(0f, out _));
        Assert.AreEqual(0, status.Inventory.Count, "Mermisi bitince kaybolur");

        status.ArmWeapon(Ranged("a", 5, 5), 2, 60f, crate);
        Assert.IsTrue(status.DropCrateWeapon(crate));
        Assert.AreEqual(0, status.Inventory.Count);
        Assert.IsFalse(status.Inventory.HasLost, "Kutu silahı yere düşmez");
    }

    // ---- Mermi kutusu ----

    [Test]
    public void AddAmmo_FillsTheHeldWeaponsReserve_AndRefillsAnEmptyGun()
    {
        config.ammoReserveCapFactor = 2f;
        var inventory = new WeaponInventory();
        inventory.Add(Slot(Ranged("a", 4, 4, 1f)), false);
        Shoot(inventory, 4);
        inventory.Tick(1.1f);
        Shoot(inventory, 4);
        Assert.IsFalse(inventory.ActiveUsable);

        Assert.IsTrue(inventory.AddAmmo(1));
        Assert.AreEqual(4, inventory.Active.Reserve);
        Assert.IsTrue(inventory.IsReloading, "Boş silah kutuyu alınca doldurmaya başlar");
        Assert.IsTrue(inventory.AddAmmo(5));
        Assert.AreEqual(8, inventory.Active.Reserve, "Yedek sınırını aşmaz");
        Assert.IsFalse(inventory.CanTakeAmmo);
    }

    [Test]
    public void AmmoBoxItem_OnlyPlayersWithARangedWeapon_CanTakeIt()
    {
        var unarmed = new PlayerState(1, "a", 3);
        var swordsman = new PlayerState(2, "b", 3);
        swordsman.Status.ArmWeapon(Slot(Melee("kilic")));
        var gunner = new PlayerState(3, "c", 3);
        gunner.Status.ArmWeapon(Slot(Ranged("a", 4, 4)));

        CarriedItem box = CarriedItem.AmmoBox(config.ammoBoxMagazines);
        Assert.AreEqual(CarriedItem.AmmoId, box.Id);
        Assert.IsFalse(box.CanGiveTo(unarmed));
        Assert.IsFalse(box.CanGiveTo(swordsman));
        Assert.IsTrue(box.CanGiveTo(gunner));
        box.GiveTo(gunner);
        Assert.AreEqual(Mathf.Min(gunner.Status.Inventory.Active.ReserveCap, 4 + 4 * config.ammoBoxMagazines), gunner.Status.WeaponReserve);
    }

    [Test]
    public void AmmoBoxSpawner_WaitsForARangedWeapon_ThenDropsUpToTheLimit()
    {
        config.ammoBoxFirstDelaySeconds = 2f;
        config.ammoBoxIntervalSeconds = 5f;
        config.ammoBoxMaxOnMap = 2;
        config.ammoBoxSpawnMargin = 1f;
        var world = new FakeWorld();
        PlayerState player = world.Add(1, Vector2.zero);
        var field = new WeaponDropField();
        var spawner = new AmmoBoxSpawner(config, new System.Random(3));
        var arena = new ArenaBounds(config.arenaSize);

        Assert.IsFalse(spawner.Tick(10f, world, field, arena), "Menzilli silahı olan yokken kutu düşmez");
        player.Status.ArmWeapon(Slot(Ranged("a", 4, 4)));

        Assert.IsFalse(spawner.Tick(1f, world, field, arena));
        Assert.IsTrue(spawner.Tick(1.1f, world, field, arena), "İlk kutu ilk gecikmeden sonra");
        Assert.IsTrue(spawner.Tick(5.1f, world, field, arena));
        Assert.IsFalse(spawner.Tick(5.1f, world, field, arena), "Sınır dolu");
        Assert.AreEqual(2, AmmoBoxSpawner.CountBoxes(field));

        foreach (WeaponDrop drop in field.Drops)
        {
            Assert.AreEqual(CarriedItemKind.Ammo, drop.Item.Kind);
            Assert.GreaterOrEqual(drop.Position.magnitude, config.ammoBoxSpawnMargin, "Oyuncunun dibine düşmez");
        }
    }

    [Test]
    public void AmmoBoxOnTheGround_IsPickedUpByWalkingOverIt()
    {
        var world = new FakeWorld();
        PlayerState gunner = world.Add(1, new Vector2(3f, 0f));
        gunner.Status.ArmWeapon(Slot(Ranged("a", 4, 0)));
        gunner.Status.Inventory.Active.ReserveCap = 20;
        var field = new WeaponDropField();
        field.Add(new WeaponDrop(CarriedItem.AmmoBox(2), new Vector2(3f, 0f), config.ammoBoxPickupRadius));

        Assert.AreEqual(1, field.Update(world, config));
        Assert.AreEqual(8, gunner.Status.WeaponReserve);
        Assert.AreEqual(0, field.Drops.Count);
    }

    // ---- Yere düşme ----

    [Test]
    public void Eliminated_WeaponsDropWhereThePlayerWas_WithTheirAmmo()
    {
        var world = new FakeWorld();
        PlayerState dead = world.Add(1, new Vector2(2f, 1f));
        PlayerState other = world.Add(2, new Vector2(-5f, 0f));
        dead.Status.ArmWeapon(Slot(Ranged("a", 4, 4)));
        dead.Status.ArmWeapon(Slot(Melee("kilic")));
        dead.Status.ArmWeapon(Ranged("b", 5, 5), 3, 60f, new object()); // Kutu silahı düşmez
        dead.Status.Inventory[0].Magazine = 1;

        dead.Status.Clear();
        var field = new WeaponDropField();
        Assert.AreEqual(2, LostWeaponRules.DropAll(world, field, config, new ArenaBounds(config.arenaSize)));
        Assert.AreEqual(0, dead.Status.Inventory.Count);

        foreach (WeaponDrop drop in field.Drops)
            Assert.Less((drop.Position - new Vector2(2f, 1f)).magnitude, config.weaponDropPickupRadius + 0.01f);

        world.Move(other.Id, field.Drops[0].Position);
        field.Update(world, config);
        Assert.AreEqual("a", other.Status.HeldWeapon.id);
        Assert.AreEqual(1, other.Status.WeaponShots, "Mermisiyle birlikte geçer");
        Assert.AreEqual(4, other.Status.WeaponReserve);
    }

    [Test]
    public void SeagullSnatch_TakesOnlyTheWeaponInHand_WithItsAmmo()
    {
        var player = new PlayerState(1, "a", 3);
        player.Status.ArmWeapon(Slot(Melee("kilic")));
        player.Status.ArmWeapon(Slot(Ranged("a", 4, 4)));

        CarriedItem item = CarriedItem.TakeFrom(player);
        Assert.AreEqual(CarriedItemKind.Weapon, item.Kind);
        Assert.AreEqual("a", item.Word.id);
        Assert.AreEqual(1, player.Status.Inventory.Count, "Diğer silah envanterde kalır");
        Assert.AreEqual("kilic", player.Status.Weapon.id);

        var taker = new PlayerState(2, "b", 3);
        Assert.IsTrue(item.CanGiveTo(taker));
        item.GiveTo(taker);
        Assert.AreEqual(4, taker.Status.WeaponShots);
        Assert.AreEqual(4, taker.Status.WeaponReserve);
    }

    // ---- Girdi ----

    [Test]
    public void InventoryInput_Apply_SelectsCyclesAndReloads()
    {
        var player = new PlayerState(1, "a", 3);
        player.Status.ArmWeapon(Slot(Ranged("a", 3, 3)));
        player.Status.ArmWeapon(Slot(Melee("kilic")));

        Assert.IsTrue(InventoryInput.Apply(player, InventoryAction.Slot1));
        Assert.AreEqual(0, player.Status.Inventory.ActiveIndex);
        Assert.IsTrue(InventoryInput.Apply(player, InventoryAction.Slot3), "Boş yuva: yumruk");
        Assert.IsTrue(player.Status.Inventory.IsFistInHand);
        Assert.IsFalse(player.Status.HasWeapon, "Yumrukta sol tık itiş atar");
        Assert.IsTrue(InventoryInput.Apply(player, InventoryAction.Slot1));
        Assert.IsTrue(InventoryInput.Apply(player, InventoryAction.Next));
        Assert.AreEqual(1, player.Status.Inventory.ActiveIndex);
        Assert.IsTrue(InventoryInput.Apply(player, InventoryAction.Previous));
        Assert.IsFalse(InventoryInput.Apply(player, InventoryAction.Reload), "Şarjör dolu");
        player.Status.TryUseWeaponShot(0f, out _);
        Assert.IsTrue(InventoryInput.Apply(player, InventoryAction.Reload));
    }

    // ---- Ağ ----

    [Test]
    public void Codec_RoundTrips_SlotsAmmoActiveAndReload()
    {
        WordEntry pistol = Ranged("tabanca", 8, 24, 1f);
        WordEntry sword = Melee("kilic");
        var inventory = new WeaponInventory();
        inventory.Add(Slot(pistol), false);
        inventory.Add(Slot(sword), false);
        inventory.Select(0);
        inventory.TryUseShot(0f, out _);
        inventory.StartReload();
        inventory.Tick(0.5f);

        string text = InventoryCodec.Encode(inventory);
        Assert.LessOrEqual(text.Length, 125, "FixedString128 içine sığar");
        WeaponInventoryView view = InventoryCodec.Decode(text, id => id == "tabanca" ? pistol : id == "kilic" ? sword : null);

        Assert.AreEqual(0, view.ActiveIndex);
        Assert.IsTrue(view.IsReloading);
        Assert.AreEqual(0.5f, view.ReloadProgress, 0.12f);
        Assert.AreEqual("tabanca", view.Slots[0].Word.id);
        Assert.AreEqual(7, view.Slots[0].Magazine);
        Assert.AreEqual(24, view.Slots[0].Reserve);
        Assert.AreEqual("kilic", view.Slots[1].Word.id);
        Assert.IsNull(view.Slots[2]);
    }

    [Test]
    public void Codec_MarksCrateWeapons_AndToleratesGarbage()
    {
        var inventory = new WeaponInventory();
        WordEntry gun = Ranged("a", 5, 5);
        inventory.Add(new WeaponSlot { Word = gun, Magazine = 3, MagazineSize = 5, Crate = new object(), CrateTimeLeft = 10f }, false);
        WeaponInventoryView view = InventoryCodec.Decode(InventoryCodec.Encode(inventory), id => gun);
        Assert.IsTrue(view.Slots[0].IsCrate);

        Assert.IsTrue(InventoryCodec.Decode("bozuk", id => gun).IsEmpty);
        Assert.IsTrue(InventoryCodec.Decode(string.Empty, id => gun).IsEmpty);
        Assert.IsTrue(InventoryCodec.Decode("0|0|yok:1:1:;;", id => null).IsEmpty, "Bilinmeyen kelime atlanır");
    }
}
