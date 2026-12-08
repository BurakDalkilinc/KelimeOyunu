using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;

/// <summary>
/// Sol üst piksel göstergenin düz hesapları: piksel ölçeği, bekleme oranı, simge sırası,
/// yanıp sönme, etkilerden simge listesi.
/// </summary>
public class PlayerHudTests
{
    // ---- Piksel ölçeği ----

    [Test]
    public void PixelScale_IsWholeMultipleOfReference()
    {
        Assert.AreEqual(2, HudRules.PixelScale(720, 360, 1, 6));
        Assert.AreEqual(3, HudRules.PixelScale(1080, 360, 1, 6));
        Assert.AreEqual(3, HudRules.PixelScale(1400, 360, 1, 6), "Aşağı yuvarlanır");
        Assert.AreEqual(1, HudRules.PixelScale(200, 360, 1, 6), "En az min");
        Assert.AreEqual(6, HudRules.PixelScale(4320, 360, 1, 6), "En fazla max");
        Assert.AreEqual(2, HudRules.PixelScale(1080, 0, 2, 6), "Referans yoksa min");
    }

    [Test]
    public void SnapToPixel_RoundsToScale()
    {
        Assert.AreEqual(6f, HudRules.SnapToPixel(7f, 3));
        Assert.AreEqual(-3f, HudRules.SnapToPixel(-2f, 3));
        Assert.AreEqual(7f, HudRules.SnapToPixel(7.2f, 1));
    }

    // ---- Bekleme ----

    [Test]
    public void CooldownFraction_ClampsAndHandlesZero()
    {
        Assert.AreEqual(0.5f, HudRules.CooldownFraction(1.5f, 3f), 1e-5f);
        Assert.AreEqual(0f, HudRules.CooldownFraction(0f, 3f));
        Assert.AreEqual(0f, HudRules.CooldownFraction(2f, 0f));
        Assert.AreEqual(1f, HudRules.CooldownFraction(5f, 3f));
    }

    [Test]
    public void DurationGauge_UsesStartAsTotal_AndRefreshes()
    {
        var gauge = new DurationGauge();
        gauge.Update(3f);
        Assert.AreEqual(3f, gauge.Total, 1e-5f);
        gauge.Update(1.5f);
        Assert.AreEqual(0.5f, gauge.FilledFraction, 1e-5f);
        gauge.Update(4f); // tazelendi
        Assert.AreEqual(4f, gauge.Total, 1e-5f);
        Assert.AreEqual(1f, gauge.RemainingFraction, 1e-5f);
        gauge.Update(0f);
        Assert.AreEqual(0f, gauge.Total);
        Assert.AreEqual(0f, gauge.RemainingFraction);
    }

    [Test]
    public void DurationGauge_MinimumTotal_WhenOpenedMidway()
    {
        var gauge = new DurationGauge();
        gauge.Update(1f, 3f);
        Assert.AreEqual(3f, gauge.Total, 1e-5f);
        Assert.AreEqual(1f / 3f, gauge.RemainingFraction, 1e-5f);
    }

    [Test]
    public void SecondsLabel_RoundsUp()
    {
        Assert.AreEqual(1, HudRules.SecondsLabel(0.2f));
        Assert.AreEqual(3, HudRules.SecondsLabel(3f));
        Assert.AreEqual(0, HudRules.SecondsLabel(-1f));
    }

    // ---- Yanıp sönme ----

    [Test]
    public void Blink_OnlyNearTheEnd()
    {
        Assert.IsTrue(HudRules.IsBlinkVisible(5f, 2f, 0.3f, 4f), "Uzun süre kaldıysa hep görünür");
        Assert.IsTrue(HudRules.IsBlinkVisible(-1f, 2f, 0.3f, 4f), "Süre bilinmiyorsa hep görünür");
        Assert.IsTrue(HudRules.IsBlinkVisible(1f, 2f, 0.0f, 4f));
        Assert.IsFalse(HudRules.IsBlinkVisible(1f, 2f, 0.13f, 4f), "Saniyede 4 kez: 0,125-0,25 arası sönük");
        Assert.IsTrue(HudRules.IsBlinkVisible(1f, 2f, 0.26f, 4f));
        Assert.IsTrue(HudRules.IsBlinkVisible(1f, 2f, 0.13f, 0f), "Hz 0 ise yanıp sönmez");
    }

    // ---- Sıra ----

    [Test]
    public void Sort_FollowsPriority_AndIsStable()
    {
        var list = new List<HudStatus>
        {
            new HudStatus(HudStatusKind.Slow, 1f),
            new HudStatus(HudStatusKind.Shield, 2f, 1),
            new HudStatus(HudStatusKind.Burn, 3f),
            new HudStatus(HudStatusKind.Slow, 4f),
            new HudStatus(HudStatusKind.Weapon, 5f, 2),
        };
        HudRules.SortByPriority(list);
        Assert.AreEqual(HudStatusKind.Shield, list[0].Kind);
        Assert.AreEqual(HudStatusKind.Weapon, list[1].Kind);
        Assert.AreEqual(HudStatusKind.Burn, list[2].Kind);
        Assert.AreEqual(1f, list[3].TimeLeft, "Aynı tür eski sırasını korur");
        Assert.AreEqual(4f, list[4].TimeLeft);
    }

    [Test]
    public void EveryKind_HasPriorityAndIcon()
    {
        foreach (HudStatusKind kind in System.Enum.GetValues(typeof(HudStatusKind)))
        {
            Assert.Less(HudRules.PriorityOf(kind), HudRules.Priority.Length, kind + " sırada yok");
            StringAssert.StartsWith("ui_status_", HudRules.IconName(kind));
        }
    }

    [Test]
    public void FallbackColors_CoverEveryKind()
    {
        var config = ScriptableObject.CreateInstance<GameConfig>();
        Assert.GreaterOrEqual(config.hudStatusFallbackColors.Length, System.Enum.GetValues(typeof(HudStatusKind)).Length);
        Object.DestroyImmediate(config);
    }

    // ---- Etkilerden simgeler ----

    [Test]
    public void Collect_FromStatusEffects_TimesAndCounts()
    {
        var status = new StatusEffects();
        status.ApplySlow(0.5f, 2f);
        status.ApplyShield(2, 6f);
        status.ApplyStealth(4f, "cali");
        var list = new List<HudStatus>();
        HudStatusCollector.Collect(status, list);

        Assert.AreEqual(3, list.Count);
        Assert.AreEqual(HudStatusKind.Shield, list[0].Kind);
        Assert.AreEqual(2, list[0].Count, "Kalkanın kalan bloğu rozet olur");
        Assert.AreEqual(6f, list[0].TimeLeft, 1e-5f);
        Assert.AreEqual(HudStatusKind.Disguise, list[1].Kind, "Kılıklı görünmezlik ayrı simge");
        Assert.AreEqual(HudStatusKind.Slow, list[2].Kind);
        Assert.AreEqual(-1, list[2].Count);

        status.TryAbsorbHit();
        list.Clear();
        HudStatusCollector.Collect(status, list);
        Assert.AreEqual(1, list[0].Count);
    }

    [Test]
    public void Collect_Weapon_HasShotsAndOwnSprite()
    {
        var status = new StatusEffects();
        var gun = new WordEntry { id = "tabanca", sprite = "tabanca_spr" };
        status.ArmWeapon(gun, 3, 10f);
        var list = new List<HudStatus>();
        HudStatusCollector.Collect(status, list);
        Assert.AreEqual(1, list.Count);
        Assert.AreEqual(HudStatusKind.Weapon, list[0].Kind);
        Assert.AreEqual(3, list[0].Count);
        Assert.AreEqual("tabanca_spr", list[0].SpriteOverride);
        Assert.AreEqual("tabanca", HudStatusCollector.WeaponSprite(new WordEntry { id = "tabanca" }));
        Assert.IsNull(HudStatusCollector.WeaponSprite(null));
    }

    [Test]
    public void Collect_FromFlags_HasNoTimes()
    {
        var list = new List<HudStatus>();
        HudStatusCollector.Collect(StatusFlags.Slow | StatusFlags.Shield | StatusFlags.Burning, list);
        Assert.AreEqual(3, list.Count);
        Assert.AreEqual(HudStatusKind.Shield, list[0].Kind);
        Assert.AreEqual(HudStatusKind.Burn, list[1].Kind);
        Assert.AreEqual(HudStatusKind.Slow, list[2].Kind);
        foreach (HudStatus s in list) Assert.IsFalse(s.HasTime);
    }

    [Test]
    public void Collect_NothingActive_IsEmpty()
    {
        var list = new List<HudStatus>();
        HudStatusCollector.Collect(new StatusEffects(), list);
        HudStatusCollector.Collect(StatusFlags.None, list);
        HudStatusCollector.Collect((StatusEffects)null, list);
        Assert.IsEmpty(list);
    }

    [Test]
    public void Snapshot_Clear_ResetsEverything()
    {
        var hud = new HudSnapshot { HasPlayer = true, Alive = true, Health = 2, ShoveLeft = 1f, Armed = true, WeaponShots = 3, ChanceText = "x" };
        hud.Statuses.Add(new HudStatus(HudStatusKind.Slow, 1f));
        hud.Clear();
        Assert.IsFalse(hud.HasPlayer);
        Assert.IsFalse(hud.Armed);
        Assert.AreEqual(-1, hud.WeaponShots);
        Assert.IsEmpty(hud.Statuses);
        Assert.AreEqual(string.Empty, hud.ChanceText);
    }

    [Test]
    public void FillHud_BaseSource_ReadsLocalPlayer()
    {
        var go = new GameObject("hud test");
        var source = go.AddComponent<FakeSource>();
        var hud = new HudSnapshot();

        source.FillHud(hud);
        Assert.IsFalse(hud.HasPlayer, "Yerel oyuncu yoksa gösterge boş");

        source.Local = new PlayerState(1, "Ben", 3);
        source.Local.TakeDamage(1);
        source.Local.Status.ApplyShield(1, 5f);
        source.FillHud(hud);
        Assert.IsTrue(hud.HasPlayer);
        Assert.IsTrue(hud.Alive);
        Assert.AreEqual(2, hud.Health);
        Assert.AreEqual(3, hud.MaxHealth);
        Assert.AreEqual(1, hud.Statuses.Count);

        source.Local.Eliminate(); // (TakeDamage kalkana takılırdı)
        source.FillHud(hud);
        Assert.IsFalse(hud.Alive);
        Assert.IsEmpty(hud.Statuses, "Hayalette etki simgesi yok");
        Object.DestroyImmediate(go);
    }

    /// <summary>Taban <see cref="TurnViewSource.FillHud"/>'u denemek için en küçük tur kaynağı.</summary>
    class FakeSource : TurnViewSource
    {
        public PlayerState Local;
        public override ITurnView View => null;
        public override IReadOnlyList<PlayerState> Players => new List<PlayerState>();
        public override IReadOnlyList<WordEntry> UsedWords => new List<WordEntry>();
        public override PlayerState LocalPlayer => Local;
        public override string DescribeLocalStatus() => string.Empty;
        public override string DescribeShove() => string.Empty;
        public override void SubmitWord(string text, System.Action<SubmitStatus, WordEntry> onResult) { }
        public override IReadOnlyList<WordEntry> AllWords => new List<WordEntry>();
        public override bool CanRestart => false;
        public override void Restart() { }
    }
}
