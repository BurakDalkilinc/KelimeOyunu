using System;
using System.Collections.Generic;

/// <summary>achievements.json dosyasının kökü.</summary>
[Serializable]
public class AchievementFile
{
    public int version;
    public List<AchievementDefinition> achievements = new List<AchievementDefinition>();
}
