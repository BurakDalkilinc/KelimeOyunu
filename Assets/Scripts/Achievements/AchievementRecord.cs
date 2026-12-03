using System;

/// <summary>Bir başarımın kayıttaki durumu: ilerleme ve açıldıysa ne zaman (UTC, ISO 8601).</summary>
[Serializable]
public class AchievementRecord
{
    public string id;
    public int progress;
    public bool unlocked;
    public string unlockedUtc;
}
