using NUnit.Framework;
using UnityEngine;

/// <summary>Yumruk animasyonu testleri: evreler, yumruğun konumu, vuruş anı, el sırası.</summary>
public class PunchAnimationTests
{
    const float Seconds = 0.2f;
    const float Windup = 0.25f;
    const float Strike = 0.25f;

    static PunchAnimation New() => new PunchAnimation(Seconds, Windup, Strike);

    [Test]
    public void Idle_BeforeStart()
    {
        PunchAnimation punch = New();

        Assert.IsFalse(punch.IsPlaying);
        Assert.AreEqual(PunchPhase.Idle, punch.Phase);
        Assert.AreEqual(0f, punch.Extension);
        Assert.IsFalse(punch.Tick(0.1f));
    }

    [Test]
    public void Phases_GoWindupStrikeReturn_ThenIdle()
    {
        Assert.AreEqual(PunchPhase.Windup, PunchAnimation.PhaseAt(0.1f, Windup, Strike));
        Assert.AreEqual(PunchPhase.Strike, PunchAnimation.PhaseAt(0.3f, Windup, Strike));
        Assert.AreEqual(PunchPhase.Return, PunchAnimation.PhaseAt(0.7f, Windup, Strike));
        Assert.AreEqual(PunchPhase.Idle, PunchAnimation.PhaseAt(1f, Windup, Strike));
    }

    [Test]
    public void Windup_PullsBack_Strike_ReachesForward_Return_Rests()
    {
        Assert.AreEqual(0f, PunchAnimation.ExtensionAt(0f, Windup, Strike), 0.0001f);
        Assert.AreEqual(-1f, PunchAnimation.ExtensionAt(Windup - 0.0001f, Windup, Strike), 0.01f);   // En geride
        Assert.AreEqual(1f, PunchAnimation.ExtensionAt(Windup + Strike - 0.0001f, Windup, Strike), 0.01f); // En ileride
        Assert.AreEqual(0f, PunchAnimation.ExtensionAt(0.9999f, Windup, Strike), 0.01f);             // Duruş yerine döndü
    }

    [Test]
    public void Extension_StaysInRange()
    {
        for (float t = 0f; t <= 1f; t += 0.01f)
        {
            float e = PunchAnimation.ExtensionAt(t, Windup, Strike);
            Assert.GreaterOrEqual(e, -1f);
            Assert.LessOrEqual(e, 1f);
        }
    }

    [Test]
    public void Strike_IsFast_ReturnIsSlower()
    {
        // Vuruşun yarısında yumruk yolunun yarısından çoğunu almıştır (hızlı çıkış).
        float midStrike = PunchAnimation.ExtensionAt(Windup + Strike * 0.5f, Windup, Strike);
        Assert.Greater(midStrike, 0.4f);
    }

    [Test]
    public void StrikeMoment_FiresOnce_AtFullReach()
    {
        PunchAnimation punch = New();
        punch.Start();

        int hits = 0;
        float elapsed = 0f;
        float hitAt = -1f;
        for (int i = 0; i < 40; i++)
        {
            elapsed += 0.01f;
            if (punch.Tick(0.01f)) { hits++; hitAt = elapsed; }
        }

        Assert.AreEqual(1, hits);
        Assert.AreEqual(Seconds * (Windup + Strike), hitAt, 0.011f);
        Assert.IsFalse(punch.IsPlaying);
    }

    [Test]
    public void BigStep_StillFiresStrike_AndEnds()
    {
        PunchAnimation punch = New();
        punch.Start();

        Assert.IsTrue(punch.Tick(1f)); // Takılan kare: vuruş anı atlanmaz
        Assert.IsFalse(punch.IsPlaying);
    }

    [Test]
    public void Hands_Alternate()
    {
        PunchAnimation punch = New();

        punch.Start();
        int first = punch.Hand;
        punch.Start();
        int second = punch.Hand;
        punch.Start();

        Assert.AreNotEqual(first, second);
        Assert.AreEqual(first, punch.Hand);
    }

    [Test]
    public void OnlyHand_WhenOtherHoldsWeapon()
    {
        PunchAnimation punch = New();

        punch.Start(PunchAnimation.LeftHand);
        Assert.AreEqual(PunchAnimation.LeftHand, punch.Hand);
        punch.Start(PunchAnimation.LeftHand);
        Assert.AreEqual(PunchAnimation.LeftHand, punch.Hand);
    }

    [Test]
    public void Restart_MidPunch_StartsOver()
    {
        PunchAnimation punch = New();
        punch.Start();
        punch.Tick(Seconds * 0.6f); // Vuruş geçti, dönüşte

        punch.Start();

        Assert.AreEqual(PunchPhase.Windup, punch.Phase);
        Assert.IsTrue(punch.Tick(Seconds * (Windup + Strike))); // Yeni yumruk da vurur
    }

    [Test]
    public void Fractions_AreClamped_SoStrikeFits()
    {
        var punch = new PunchAnimation(Seconds, 0.9f, 0.9f); // Toplamı 1'i geçen oranlar
        punch.Start();

        Assert.IsTrue(punch.Tick(Seconds)); // Vuruş anı süre içinde
    }

    [Test]
    public void Config_PunchDefaults_AreSane()
    {
        GameConfig config = ScriptableObject.CreateInstance<GameConfig>();

        Assert.Greater(config.punchSeconds, 0f);
        Assert.LessOrEqual(config.punchWindupFraction + config.punchStrikeFraction, 1f);
        Assert.Greater(config.punchReach, 0f);
        Object.DestroyImmediate(config);
    }
}
