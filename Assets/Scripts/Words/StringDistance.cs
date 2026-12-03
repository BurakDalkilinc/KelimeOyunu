using System;

/// <summary>
/// İki metin arasındaki yazım farkı: kaç harf eklenmeli, silinmeli, değiştirilmeli ya da yan yana iki harf yer değiştirmeli
/// (Damerau-Levenshtein, "optimal string alignment" türü). "ejdreha" → "ejderha" 1 hatadır.
/// Düz C# sınıfı; harfleri olduğu gibi karşılaştırır (normalleştirme çağıranın işidir).
/// </summary>
public static class StringDistance
{
    /// <summary>
    /// <paramref name="a"/> ile <paramref name="b"/> arasındaki hata sayısı. Sonuç <paramref name="max"/>'ı geçecekse
    /// erken durur ve <c>max + 1</c> döner (çok sayıda kelimeyle karşılaştırırken hız için).
    /// </summary>
    public static int Damerau(string a, string b, int max = int.MaxValue)
    {
        a = a ?? string.Empty;
        b = b ?? string.Empty;
        if (max < 0) max = 0;
        int limit = max == int.MaxValue ? max : max + 1;

        if (Math.Abs(a.Length - b.Length) > max) return limit;
        if (a.Length == 0) return Math.Min(b.Length, limit);
        if (b.Length == 0) return Math.Min(a.Length, limit);

        int columns = b.Length + 1;
        var previous2 = new int[columns];
        var previous = new int[columns];
        var current = new int[columns];
        for (int j = 0; j < columns; j++) previous[j] = j;

        for (int i = 1; i <= a.Length; i++)
        {
            current[0] = i;
            int rowMin = current[0];
            for (int j = 1; j < columns; j++)
            {
                int cost = a[i - 1] == b[j - 1] ? 0 : 1;
                int value = Math.Min(Math.Min(previous[j] + 1, current[j - 1] + 1), previous[j - 1] + cost);
                if (i > 1 && j > 1 && a[i - 1] == b[j - 2] && a[i - 2] == b[j - 1])
                    value = Math.Min(value, previous2[j - 2] + 1); // Yan yana iki harf yer değiştirmiş
                current[j] = value;
                if (value < rowMin) rowMin = value;
            }

            if (rowMin > max) return limit; // Bu satırdan sonra mesafe ancak büyür

            int[] spare = previous2;
            previous2 = previous;
            previous = current;
            current = spare;
        }

        return Math.Min(previous[b.Length], limit);
    }
}
