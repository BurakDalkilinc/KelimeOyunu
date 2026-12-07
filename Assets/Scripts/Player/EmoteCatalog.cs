using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Emote listesi (Resources/Data/emotes.json). Sırası önemlidir: çarkın dilimleri ve 4-5-6-7 hızlı tuşları bu sırayla eşlenir,
/// ağda emote bu sıradaki numarasıyla (bir bayt) gider. Düz C#; testte JSON metninden kurulur.
/// </summary>
public class EmoteCatalog
{
    const string ResourcePath = "Data/emotes";

    /// <summary>Ağda ve çarkta en çok bu kadar emote (bayt ve 8 dilim sınırı).</summary>
    public const int MaxEmotes = 8;

    static EmoteCatalog loaded;

    readonly List<EmoteDefinition> emotes = new List<EmoteDefinition>();

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void ResetStatics() => loaded = null;

    /// <summary>Oyunun emote listesi; ilk çağrıda yüklenir. Dosya yoksa boş liste (emote yok, oyun çalışır).</summary>
    public static EmoteCatalog Default
    {
        get
        {
            if (loaded == null)
            {
                var asset = Resources.Load<TextAsset>(ResourcePath);
                loaded = FromJson(asset != null ? asset.text : null);
            }
            return loaded;
        }
    }

    /// <summary>JSON metninden kurar. Kimliği boş ya da tekrar eden satırlar atlanır; en çok <see cref="MaxEmotes"/> emote.</summary>
    public static EmoteCatalog FromJson(string json)
    {
        var catalog = new EmoteCatalog();
        if (string.IsNullOrEmpty(json)) return catalog;

        EmoteFile file = JsonUtility.FromJson<EmoteFile>(json);
        if (file == null || file.emotes == null) return catalog;
        foreach (EmoteDefinition each in file.emotes)
        {
            if (each == null || string.IsNullOrEmpty(each.id) || catalog.IndexOf(each.id) >= 0) continue;
            if (catalog.emotes.Count >= MaxEmotes) break;
            catalog.emotes.Add(each);
        }
        return catalog;
    }

    public int Count => emotes.Count;

    public IReadOnlyList<EmoteDefinition> All => emotes;

    /// <summary>Sıradaki numarasıyla emote; geçersizse null.</summary>
    public EmoteDefinition At(int index) => index >= 0 && index < emotes.Count ? emotes[index] : null;

    /// <summary>Kimliğin sırası; yoksa -1.</summary>
    public int IndexOf(string id)
    {
        if (string.IsNullOrEmpty(id)) return -1;
        for (int i = 0; i < emotes.Count; i++) if (emotes[i].id == id) return i;
        return -1;
    }

    public EmoteDefinition Find(string id) => At(IndexOf(id));
}
