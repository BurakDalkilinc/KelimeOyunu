using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Resources/Sprites içindeki piksel sanat sprite'larını ada göre verir. Bulamazsa null döner;
/// çağıran taraf eski daire/kare görüntüye geri düşer. Animasyonlu sprite iki karedir: "ad" ve "ad_b".
/// Yaratığın saldırı karesi (varsa) "ad_atk"tır: vuruş anında kısa süre gösterilir.
/// </summary>
public static class SpriteLibrary
{
    const string Folder = "Sprites/";

    /// <summary>Saldırı karesinin ad eki ("aslan" -> "aslan_atk").</summary>
    public const string AttackSuffix = "_atk";

    static readonly Dictionary<string, Sprite> cache = new Dictionary<string, Sprite>();

    /// <summary>Tek sprite; yoksa null.</summary>
    public static Sprite Get(string spriteName)
    {
        if (string.IsNullOrEmpty(spriteName)) return null;
        if (!cache.TryGetValue(spriteName, out Sprite sprite) || sprite == null)
        {
            sprite = Resources.Load<Sprite>(Folder + spriteName);
            cache[spriteName] = sprite;
        }
        return sprite;
    }

    /// <summary>
    /// Yürüme döngüsünün ek kareleri (Aşama 2, <c>Tools/GenerateWalkFrames.py</c>): "_c" öne eğik, "_d" öne eğik + aşağıda,
    /// "_e" geriye eğik + aşağıda, "_f" geriye eğik. Hepsi varsa döngü 6 karedir: a → c → d → b → e → f.
    /// </summary>
    public static readonly string[] WalkSuffixes = { "_c", "_d", "_e", "_f" };

    /// <summary>
    /// Animasyon kareleri: "ad" (+ varsa "ad_b"); yürüme ek kareleri de varsa 6 karelik döngü (<see cref="WalkSuffixes"/>).
    /// Hiç sprite yoksa boş dizi.
    /// </summary>
    public static Sprite[] GetFrames(string spriteName)
    {
        Sprite a = Get(spriteName);
        if (a == null) return System.Array.Empty<Sprite>();
        Sprite b = Get(spriteName + "_b");
        if (b == null) return new[] { a };

        Sprite c = Get(spriteName + WalkSuffixes[0]);
        Sprite d = Get(spriteName + WalkSuffixes[1]);
        Sprite e = Get(spriteName + WalkSuffixes[2]);
        Sprite f = Get(spriteName + WalkSuffixes[3]);
        if (c == null || d == null || e == null || f == null) return new[] { a, b };
        return new[] { a, c, d, b, e, f };
    }

    /// <summary>Saldırı karesi ("ad_atk"); yoksa null (çağıran normal kareyle devam eder).</summary>
    public static Sprite GetAttackFrame(string spriteName)
    {
        if (string.IsNullOrEmpty(spriteName)) return null;
        return Get(spriteName + AttackSuffix);
    }

    /// <summary>Kelimenin sprite adı: JSON'daki "sprite" alanı, yoksa kelime kimliği; hiçbiri yoksa "unknown".</summary>
    public static string NameFor(WordEntry word)
    {
        if (word != null && !string.IsNullOrEmpty(word.sprite) && Get(word.sprite) != null) return word.sprite;
        if (word != null && Get(word.id) != null) return word.id;
        return "unknown";
    }
}
