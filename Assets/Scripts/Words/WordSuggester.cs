using System;

/// <summary>
/// Sözlükte olmayan bir yazıya en yakın kelimeyi bulur ("ejdreha" → Ejderha). Kelimenin adı, eş anlamlıları, kimliği ve
/// İngilizce adıyla karşılaştırır (aksansız, küçük harf; bkz. <see cref="WordNormalizer.ToMatchKey"/>).
/// İzin verilen hata sayısı yazının uzunluğuna göre <see cref="GameConfig"/>'ten gelir. Bu maçta kullanılmış ya da
/// yasaklı kelime önerilmez. Eşitlikte daha az hata, sonra dosyadaki sıra kazanır.
/// Sunucuda (host'ta) çalışır; düz C# sınıfıdır.
/// </summary>
public class WordSuggester
{
    readonly WordDatabase database;
    readonly GameConfig config;

    public WordSuggester(WordDatabase database, GameConfig config)
    {
        this.database = database ?? throw new ArgumentNullException(nameof(database));
        this.config = config ?? throw new ArgumentNullException(nameof(config));
    }

    /// <summary>Verilen uzunluktaki (eşleştirme anahtarı harf sayısı) yazı için izin verilen en fazla hata; öneri yoksa -1.</summary>
    public int MaxErrorsFor(int length)
    {
        if (length < config.suggestMinLength) return -1;
        if (length <= config.suggestShortMaxLength) return config.suggestErrorsShort;
        if (length <= config.suggestMediumMaxLength) return config.suggestErrorsMedium;
        return config.suggestErrorsLong;
    }

    /// <summary>
    /// <paramref name="input"/>'a en yakın kullanılmamış kelime; izin verilen hata içinde kelime yoksa null.
    /// <paramref name="isUsed"/> kelime kimliğiyle bu maçta kullanılıp kullanılmadığını söyler (null: hiçbiri kullanılmadı).
    /// </summary>
    public WordEntry Suggest(string input, Func<string, bool> isUsed)
    {
        string key = WordNormalizer.ToMatchKey(input);
        int maxErrors = MaxErrorsFor(key.Length);
        if (maxErrors < 0) return null;

        WordEntry best = null;
        int bestDistance = maxErrors + 1;
        foreach (WordEntry entry in database.Words)
        {
            if (entry == null || (isUsed != null && isUsed(entry.id))) continue;

            int distance = Closest(key, entry, bestDistance - 1);
            if (distance < bestDistance)
            {
                best = entry;
                bestDistance = distance;
                if (distance == 0) break;
            }
        }
        return best;
    }

    /// <summary>Kelimenin tüm adları içinde <paramref name="key"/>'e en yakın olanın mesafesi (en çok <paramref name="max"/> + 1).</summary>
    int Closest(string key, WordEntry entry, int max)
    {
        int best = max + 1;
        best = Math.Min(best, Distance(key, entry.id, max));
        best = Math.Min(best, Distance(key, entry.display, max));
        best = Math.Min(best, Distance(key, entry.displayEn, max));
        if (entry.aliases != null)
            foreach (string alias in entry.aliases)
                best = Math.Min(best, Distance(key, alias, max));
        return best;
    }

    int Distance(string key, string name, int max)
    {
        string other = WordNormalizer.ToMatchKey(name);
        if (other.Length == 0 || database.IsBlockedKey(other)) return max + 1;
        return StringDistance.Damerau(key, other, max);
    }
}
