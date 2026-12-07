using System.Collections.Generic;

/// <summary>Yerel oyuncunun bu maçta hangi emote'u kaç kez yaptığı ("Kibar": bir maçta 10 kez el salla). Düz C#.</summary>
public class EmoteMatchCounter
{
    readonly Dictionary<string, int> counts = new Dictionary<string, int>();

    /// <summary>Emote'u bir kez daha sayar ve bu maçtaki toplamını verir.</summary>
    public int Count(string id)
    {
        if (string.IsNullOrEmpty(id)) return 0;
        counts.TryGetValue(id, out int now);
        counts[id] = ++now;
        return now;
    }

    /// <summary>Bu maçta kaç kez yapıldı?</summary>
    public int Of(string id) => !string.IsNullOrEmpty(id) && counts.TryGetValue(id, out int n) ? n : 0;

    /// <summary>Yeni maç: sayılar sıfırlanır.</summary>
    public void BeginMatch() => counts.Clear();
}
