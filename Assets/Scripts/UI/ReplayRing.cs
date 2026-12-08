using System;

/// <summary>
/// Ekran kaydı halkasının sayaçları: sabit sayıda yuva, en yeni kare en eskisinin üstüne yazılır. Kareleri (RenderTexture)
/// <see cref="ReplayRecorder"/> tutar; burası yalnızca hangi yuvaya yazılacağını ve hangi yuvanın hangi kare olduğunu hesaplar.
/// Düz C# sınıfı, test edilebilir.
/// </summary>
public class ReplayRing
{
    int head; // Bir sonraki yazılacak yuva

    public int Capacity { get; }

    /// <summary>Halkadaki geçerli kare sayısı (en çok <see cref="Capacity"/>).</summary>
    public int Count { get; private set; }

    public ReplayRing(int capacity)
    {
        if (capacity < 1) throw new ArgumentOutOfRangeException(nameof(capacity), "En az 1 yuva gerekir.");
        Capacity = capacity;
    }

    /// <summary>Yeni kare için yuva verir (doluysa en eskisinin yuvası). Kare bu yuvaya yazılmalı.</summary>
    public int Push()
    {
        int slot = head;
        head = (head + 1) % Capacity;
        if (Count < Capacity) Count++;
        return slot;
    }

    /// <summary>En yeniden geriye <paramref name="age"/>. karenin yuvası (0 = en yeni). Yoksa -1.</summary>
    public int SlotFromNewest(int age)
    {
        if (age < 0 || age >= Count) return -1;
        return ((head - 1 - age) % Capacity + Capacity) % Capacity;
    }

    /// <summary>
    /// Son <paramref name="windowFrames"/> karelik pencerenin <paramref name="index"/>. karesinin yuvası (0 = pencerenin en eskisi).
    /// Halkada daha az kare varsa pencere kısalır; dışarıdaki indeks en yakın uca çekilir. Halka boşsa -1.
    /// </summary>
    public int SlotInWindow(int windowFrames, int index)
    {
        int frames = WindowLength(windowFrames);
        if (frames == 0) return -1;
        if (index < 0) index = 0;
        if (index >= frames) index = frames - 1;
        return SlotFromNewest(frames - 1 - index);
    }

    /// <summary>İstenen pencerenin gerçekte kaç kare olduğu (halkadakinden fazla olamaz).</summary>
    public int WindowLength(int windowFrames) => Math.Max(0, Math.Min(windowFrames, Count));

    public void Clear()
    {
        head = 0;
        Count = 0;
    }

    /// <summary>Verilen süreyi verilen kare hızında tutmak için gereken yuva sayısı (en az 1).</summary>
    public static int FramesFor(float seconds, int framesPerSecond)
    {
        if (seconds <= 0f || framesPerSecond <= 0) return 1;
        return Math.Max(1, (int)Math.Ceiling(seconds * framesPerSecond));
    }
}
