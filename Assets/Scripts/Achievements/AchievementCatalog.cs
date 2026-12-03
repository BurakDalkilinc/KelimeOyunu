using System;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// achievements.json dosyasını okur ve doğrular. Hatalı satır (id yok, tekrar eden id, bilinmeyen tür) atlanır ve
/// <see cref="Problems"/> listesine yazılır; dosya bozuksa boş liste döner, oyun çökmez.
/// </summary>
public class AchievementCatalog
{
    public List<AchievementDefinition> Achievements { get; } = new List<AchievementDefinition>();
    public List<string> Problems { get; } = new List<string>();

    /// <summary>JSON metninden kurar.</summary>
    public static AchievementCatalog FromJson(string json)
    {
        var catalog = new AchievementCatalog();
        if (string.IsNullOrWhiteSpace(json))
        {
            catalog.Problems.Add("Başarım dosyası boş.");
            return catalog;
        }

        AchievementFile file;
        try { file = JsonUtility.FromJson<AchievementFile>(json); }
        catch (Exception exception)
        {
            catalog.Problems.Add("Başarım dosyası okunamadı: " + exception.Message);
            return catalog;
        }

        var ids = new HashSet<string>();
        if (file?.achievements == null) return catalog;
        foreach (AchievementDefinition each in file.achievements)
        {
            if (each == null || string.IsNullOrWhiteSpace(each.id)) { catalog.Problems.Add("id'si olmayan başarım atlandı."); continue; }
            if (!ids.Add(each.id)) { catalog.Problems.Add($"'{each.id}' iki kez tanımlı; ikincisi atlandı."); continue; }
            if (!AchievementKind.IsKnown(each.kind)) { catalog.Problems.Add($"'{each.id}': bilinmeyen tür '{each.kind}'; atlandı."); continue; }
            if (each.target < 1) catalog.Problems.Add($"'{each.id}': hedef en az 1 olmalı; 1 sayıldı.");
            catalog.Achievements.Add(each);
        }
        return catalog;
    }

    /// <summary>Resources içindeki dosyadan kurar (örneğin "Data/achievements"); sorunları konsola yazar.</summary>
    public static AchievementCatalog LoadFromResources(string resourcePath)
    {
        TextAsset asset = Resources.Load<TextAsset>(resourcePath);
        AchievementCatalog catalog = FromJson(asset != null ? asset.text : null);
        foreach (string problem in catalog.Problems) Debug.LogWarning("Başarımlar: " + problem);
        return catalog;
    }
}
