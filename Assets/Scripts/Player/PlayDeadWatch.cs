/// <summary>
/// "Ölü Taklidi" başarımının kuralı (düz hesap): ölü taklidi yaparken zararlı bir yaratık <c>nearRadius</c> içine girip, oyuncu
/// can kaybetmeden ve taklit bozulmadan <c>leaveRadius</c> dışına çıkarsa oyuncu onu kandırmış sayılır. (Yaratık gerçekte
/// kandırılmaz; ölü taklidi yalnızca görüntüdür. Bu sadece şanslı anı ödüllendirir.)
/// </summary>
public class PlayDeadWatch
{
    readonly float nearRadius;
    readonly float leaveRadius;
    bool close;

    public PlayDeadWatch(float nearRadius, float leaveRadius)
    {
        this.nearRadius = nearRadius;
        this.leaveRadius = System.Math.Max(nearRadius, leaveRadius);
    }

    /// <summary>
    /// Her kare: <paramref name="playingDead"/> taklit sürüyor mu, <paramref name="nearestDistance"/> en yakın zararlı yaratığa uzaklık
    /// (yoksa çok büyük), <paramref name="hurt"/> bu kare can kaybetti mi. Yaratık yanından geçip gittiyse true (bir kez).
    /// </summary>
    public bool Tick(bool playingDead, float nearestDistance, bool hurt)
    {
        if (!playingDead || hurt) { close = false; return false; }
        if (nearestDistance <= nearRadius) { close = true; return false; }
        if (close && nearestDistance >= leaveRadius) { close = false; return true; }
        return false;
    }
}
