using System;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Başarım kaydı: JSON'a çevirir, JSON'dan okur. Kayıt yoksa ya da bozuksa sıfırdan başlar, asla çökmez.
/// Diske dokunmaz; okuma/yazma <see cref="ICollectionStore"/> üzerinden yapılır (testte bellekte).
/// </summary>
public static class AchievementStorage
{
    public static string ToJson(AchievementBook book)
    {
        AchievementSaveData data = book != null ? book.ToSaveData() : new AchievementSaveData();
        data.version = AchievementSaveData.CurrentVersion;
        return JsonUtility.ToJson(data, true);
    }

    public static AchievementSaveData FromJson(string json)
    {
        if (string.IsNullOrWhiteSpace(json)) return new AchievementSaveData();

        AchievementSaveData data;
        try { data = JsonUtility.FromJson<AchievementSaveData>(json); }
        catch (Exception) { return new AchievementSaveData(); }

        if (data == null || data.version <= 0) return new AchievementSaveData();
        if (data.records == null) data.records = new List<AchievementRecord>();
        return data;
    }

    public static AchievementBook Load(ICollectionStore store, IEnumerable<AchievementDefinition> definitions)
    {
        string text = null;
        if (store != null)
        {
            try { text = store.Read(); }
            catch (Exception exception) { Debug.LogWarning("Başarım kaydı okunamadı, sıfırdan başlanıyor: " + exception.Message); }
        }
        return new AchievementBook(definitions, FromJson(text));
    }

    public static bool Save(ICollectionStore store, AchievementBook book)
    {
        if (store == null || book == null) return false;
        try { return store.Write(ToJson(book)); }
        catch (Exception exception)
        {
            Debug.LogWarning("Başarım kaydı yazılamadı: " + exception.Message);
            return false;
        }
    }
}
