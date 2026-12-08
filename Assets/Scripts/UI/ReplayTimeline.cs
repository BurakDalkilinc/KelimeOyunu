using System;

/// <summary>
/// Ölüm tekrarının zamanlaması: kaydın son <see cref="ShowSeconds"/> saniyesi oynar; bunun son <see cref="SlowSeconds"/>
/// saniyesi <see cref="SlowSpeed"/> hızında (ağır çekim). Oynatma süresinden kayıttaki zamana çevirir. Düz C#, test edilebilir.
/// </summary>
public class ReplayTimeline
{
    public float ShowSeconds { get; }
    public float SlowSeconds { get; }
    public float SlowSpeed { get; }

    public ReplayTimeline(float showSeconds, float slowSeconds, float slowSpeed)
    {
        ShowSeconds = Math.Max(0.01f, showSeconds);
        SlowSeconds = Math.Max(0f, Math.Min(slowSeconds, ShowSeconds));
        SlowSpeed = Math.Max(0.01f, Math.Min(1f, slowSpeed));
    }

    /// <summary>Normal hızda oynayan kısım (sn).</summary>
    public float NormalSeconds => ShowSeconds - SlowSeconds;

    /// <summary>Tekrarın oynatma süresi (ağır çekimle uzar).</summary>
    public float PlaybackSeconds => NormalSeconds + SlowSeconds / SlowSpeed;

    /// <summary>Oynatmanın <paramref name="elapsed"/>. saniyesinde ağır çekimde mi?</summary>
    public bool IsSlow(float elapsed) => SlowSeconds > 0f && elapsed >= NormalSeconds;

    /// <summary>Oynatmanın <paramref name="elapsed"/>. saniyesinde kayıttaki zaman (0 = pencerenin başı, <see cref="ShowSeconds"/> = ölüm anı).</summary>
    public float SourceTime(float elapsed)
    {
        if (elapsed <= 0f) return 0f;
        if (elapsed < NormalSeconds) return elapsed;
        float slow = (elapsed - NormalSeconds) * SlowSpeed;
        return Math.Min(ShowSeconds, NormalSeconds + slow);
    }

    /// <summary>
    /// Kayıttaki zamanın pencere içindeki kare indeksi (0 = pencerenin en eskisi). <paramref name="frames"/> penceredeki kare sayısı,
    /// <paramref name="framesPerSecond"/> kayıt hızı. Kareler sona hizalıdır: ölüm anı her zaman son karedir; pencere kısa kaldıysa
    /// (maç yeni başladı) baştaki zamanlar ilk karede bekler.
    /// </summary>
    public int FrameIndex(float sourceTime, int frames, int framesPerSecond)
    {
        if (frames <= 0) return -1;
        float fromEnd = Math.Max(0f, ShowSeconds - sourceTime);
        int framesFromEnd = (int)Math.Floor(fromEnd * Math.Max(1, framesPerSecond));
        return Math.Max(0, Math.Min(frames - 1, frames - 1 - framesFromEnd));
    }
}
