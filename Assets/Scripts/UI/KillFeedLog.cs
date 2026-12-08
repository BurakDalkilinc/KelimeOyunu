using System.Collections.Generic;

/// <summary>
/// Ölüm bildirimi satırlarının listesi: en yeni en altta, en çok <see cref="MaxLines"/> satır, her satır belli süre kalır.
/// Düz C# sınıfı (zamanı dışarıdan alır), test edilebilir. Çizimi <see cref="KillFeed"/> yapar.
/// </summary>
public class KillFeedLog<T>
{
    struct Line
    {
        public T Item;
        public float ExpiresAt;
    }

    readonly List<Line> lines = new List<Line>();
    readonly List<T> visible = new List<T>();

    public int MaxLines { get; }
    public float LineSeconds { get; }

    public KillFeedLog(int maxLines, float lineSeconds)
    {
        MaxLines = maxLines < 1 ? 1 : maxLines;
        LineSeconds = lineSeconds;
    }

    public int Count => lines.Count;

    /// <summary>Satır ekler; çok olursa en eskisi düşer.</summary>
    public void Add(T item, float now)
    {
        lines.Add(new Line { Item = item, ExpiresAt = now + LineSeconds });
        while (lines.Count > MaxLines) lines.RemoveAt(0);
    }

    /// <summary>Süresi dolanları atar, kalanları (eskiden yeniye) verir. Sonucu saklamayın.</summary>
    public IReadOnlyList<T> Visible(float now)
    {
        lines.RemoveAll(line => line.ExpiresAt <= now);
        visible.Clear();
        foreach (Line line in lines) visible.Add(line.Item);
        return visible;
    }

    /// <summary>Satırın kalan ömrünün oranı (1 yeni, 0 bitti): solma için. Yoksa 0.</summary>
    public float LifeFraction(int index, float now)
    {
        if (index < 0 || index >= lines.Count || LineSeconds <= 0f) return 0f;
        float left = lines[index].ExpiresAt - now;
        return left <= 0f ? 0f : left >= LineSeconds ? 1f : left / LineSeconds;
    }

    public void Clear() => lines.Clear();
}
