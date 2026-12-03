using System;
using System.Collections.Generic;

/// <summary>Başarım kaydının diske yazılan biçimi (persistentDataPath/achievements.json).</summary>
[Serializable]
public class AchievementSaveData
{
    public const int CurrentVersion = 1;

    public int version;
    public List<AchievementRecord> records = new List<AchievementRecord>();
}
