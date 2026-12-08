using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;

/// <summary>Kan kaybı: can 10 ve altında her saniye 1 azalır, iyileşmezse ölür; kalkan durdurmaz, iyileşince durur.</summary>
public class BleedOutTests
{
    GameConfig config;

    [SetUp]
    public void SetUp() => config = ScriptableObject.CreateInstance<GameConfig>();

    [TearDown]
    public void TearDown() => Object.DestroyImmediate(config);

    static PlayerState At(int id, int health)
    {
        var player = new PlayerState(id, "P" + id, 100);
        player.TakeDamage(100 - health);
        return player;
    }

    [Test]
    public void LowHealth_LosesOnePerSecond_UntilDeath_WithBleedCause()
    {
        PlayerState player = At(1, 3);
        var bleed = new BleedOut(config);
        var players = new List<PlayerState> { player };

        bleed.Tick(0.9f, players);
        Assert.AreEqual(3, player.Health.Current, "Saniye dolmadan düşmez");
        bleed.Tick(0.2f, players);
        Assert.AreEqual(2, player.Health.Current, "Her saniye 1 can");

        bleed.Tick(2.5f, players);
        Assert.IsFalse(player.IsAlive, "İyileşmezse kan kaybından ölür");
        Assert.AreEqual(DamageKind.Bleed, player.LastDeathCause.Kind);
    }

    [Test]
    public void AboveThreshold_DoesNotBleed()
    {
        PlayerState player = At(1, 11);
        new BleedOut(config).Tick(30f, new List<PlayerState> { player });
        Assert.AreEqual(11, player.Health.Current);
        Assert.IsFalse(BleedOut.IsBleeding(11, config));
        Assert.IsTrue(BleedOut.IsBleeding(10, config));
        Assert.IsFalse(BleedOut.IsBleeding(0, config), "Hayalet kanamaz");
    }

    [Test]
    public void Shield_DoesNotStopBleeding_HealingDoes()
    {
        PlayerState player = At(1, 9);
        player.Status.ApplyShield(1, 30f);
        var bleed = new BleedOut(config);
        var players = new List<PlayerState> { player };

        bleed.Tick(1f, players);
        Assert.AreEqual(8, player.Health.Current, "İç kanama: kalkan durduramaz");
        Assert.IsTrue(player.Status.HasShield, "Kalkan harcanmaz");

        player.Health.Heal(config.defaultHealAmount);
        bleed.Tick(5f, players);
        Assert.AreEqual(8 + config.defaultHealAmount, player.Health.Current, "İyileşen kanamaz");
    }

    [Test]
    public void Bleed_DeathTexts_Exist()
    {
        Assert.AreEqual("bleed", DeathLineText.KindName(DamageKind.Bleed));
        Assert.AreEqual(DamageKind.Bleed, DamageCause.Unpack(new DamageCause(DamageKind.Bleed).PackKind(), null, -1).Kind, "Ağda da gider");
        string feed = DeathLineText.FeedMiddle(new DamageCause(DamageKind.Bleed), null, key => key);
        Assert.AreEqual("death.place.bleed", feed);
    }

    [Test]
    public void Heartbeat_StopsAfterLimit()
    {
        Assert.AreEqual(3f, config.lowHealthHeartbeatSeconds);
        Assert.IsTrue(HitFeelMath.HeartbeatAudible(2.9f, 3f));
        Assert.IsFalse(HitFeelMath.HeartbeatAudible(3f, 3f));
        Assert.IsTrue(HitFeelMath.HeartbeatAudible(100f, 0f), "0 = hiç susmaz");
    }

    [Test]
    public void Bosses_AreStronger()
    {
        var words = JsonUtility.FromJson<WordFile>(Resources.Load<TextAsset>("Data/words").text);
        int bosses = 0;
        foreach (WordEntry word in words.words)
        {
            if (word.tags == null || System.Array.IndexOf(word.tags, "boss") < 0) continue;
            bosses++;
            Assert.AreEqual(40, Mathf.RoundToInt(word.stats.damage), word.id + ": boss ağır vurur");
            Assert.GreaterOrEqual(word.stats.hp, 80, word.id);
            Assert.AreEqual(0, word.stats.hp % config.bossHitDamage, word.id + ": boss canı vuruş sayısıyla yazılır");
        }
        Assert.Greater(bosses, 10);
        Assert.AreEqual(100, config.bossDefaultHealth);
        Assert.AreEqual(10, config.bossHealthPerExtraPlayer);
    }
}
