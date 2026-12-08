/// <summary>
/// Son itilme kaydı: biri seni itti/yumrukladı/fırlattıysa kim ve ne ile, ve kaydın daha kaç saniye geçerli olduğu.
/// Bu sürede lava, uçuruma ya da tehdide düşüp ölürsen ölüm iten oyuncuya yazılır (<see cref="DeathCauseRules.Resolve"/>).
/// Düz C# sınıfı; süreyi <see cref="StatusEffects.Tick"/> ilerletir.
/// </summary>
public class PushCredit
{
    DamageCause cause;
    float timeLeft;

    /// <summary>Kayıt hâlâ geçerli mi?</summary>
    public bool IsActive => timeLeft > 0f;

    /// <summary>Geçerli kayıt; yoksa null.</summary>
    public DamageCause? Current => IsActive ? cause : (DamageCause?)null;

    /// <summary>Kaydın kalan süresi (sn).</summary>
    public float TimeLeft => timeLeft;

    /// <summary>İtilmeyi kaydeder (eskisinin yerine geçer). Kaynağı olmayan itiş ya da 0 süre kaydedilmez.</summary>
    public void Mark(DamageCause pushedBy, float seconds)
    {
        if (!pushedBy.HasSource || seconds <= 0f) return;
        cause = pushedBy;
        timeLeft = seconds;
    }

    public void Tick(float deltaSeconds)
    {
        if (timeLeft <= 0f) return;
        timeLeft -= deltaSeconds > 0f ? deltaSeconds : 0f;
        if (timeLeft < 0f) timeLeft = 0f;
    }

    /// <summary>Kayıt geçerliyse en az <paramref name="seconds"/> daha geçerli kalır (lava düşme animasyonu sürerken bitmesin).</summary>
    public void KeepAlive(float seconds)
    {
        if (timeLeft > 0f && seconds > timeLeft) timeLeft = seconds;
    }

    public void Clear() => timeLeft = 0f;
}
