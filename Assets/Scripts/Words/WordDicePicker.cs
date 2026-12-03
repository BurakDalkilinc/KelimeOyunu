using System;
using System.Collections.Generic;

/// <summary>
/// Kelime zarının (yazı kutusunun yanındaki öneri zarı) havuzu ve seçimi: bu maçta kullanılmamış kelimelerden rastgele biri.
/// Büyük tehditler (<c>scope: "global"</c>) yalnızca <c>includeGlobal</c> açıksa havuza girer. Zar kelimeyi oynamaz;
/// yalnızca kutuya yazar, gönderen yine oyuncudur (zar kelimenin gücünü belirlemez). İstemcide çalışır; düz C# sınıfı.
/// </summary>
public static class WordDicePicker
{
    /// <summary>Zarın seçebileceği kelimeler, dosyadaki sırayla.</summary>
    public static List<WordEntry> Pool(IReadOnlyList<WordEntry> words, Func<string, bool> isUsed, bool includeGlobal)
    {
        var pool = new List<WordEntry>();
        if (words == null) return pool;
        foreach (WordEntry word in words)
        {
            if (word == null || string.IsNullOrEmpty(word.id)) continue;
            if (isUsed != null && isUsed(word.id)) continue;
            if (!includeGlobal && word.scope == WordEntry.ScopeGlobal) continue;
            pool.Add(word);
        }
        return pool;
    }

    /// <summary>
    /// Havuzdan rastgele bir kelime; havuz boşsa null. <paramref name="avoid"/> (kutuda zaten duran kelime) havuzda
    /// başka seçenek varken tekrar gelmez, böylece her atış kutudakini gerçekten değiştirir.
    /// </summary>
    public static WordEntry Pick(IReadOnlyList<WordEntry> words, Func<string, bool> isUsed, bool includeGlobal, Random random,
                                 WordEntry avoid = null)
    {
        if (random == null) throw new ArgumentNullException(nameof(random));
        List<WordEntry> pool = Pool(words, isUsed, includeGlobal);
        if (avoid != null && pool.Count > 1) pool.Remove(avoid);
        return pool.Count == 0 ? null : pool[random.Next(pool.Count)];
    }
}
