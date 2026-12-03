/// <summary>
/// Başarım yazıları (seçili dilde): gizli başarımın "???" görünmesi, ilerleme ("47 / 100"), özet yüzdesi.
/// </summary>
public static class AchievementText
{
    public const string HiddenName = "???";

    /// <summary>Görünen ad: gizli ve kilitliyse "???".</summary>
    public static string Name(AchievementDefinition achievement, bool unlocked, string language)
    {
        if (achievement == null) return "";
        if (achievement.hidden && !unlocked) return HiddenName;
        return achievement.DisplayName(language);
    }

    /// <summary>Açıklama: gizli ve kilitliyse "Gizli başarım".</summary>
    public static string Description(AchievementDefinition achievement, bool unlocked, string language)
    {
        if (achievement == null) return "";
        if (achievement.hidden && !unlocked) return Loc.TextFor(language, "achievements.hidden");
        return achievement.Description(language);
    }

    /// <summary>İlerleme yazısı ("47 / 100"); hedef 1 ise boş (tek seferlik başarımda sayı gösterilmez).</summary>
    public static string ProgressLabel(int progress, int target)
    {
        if (target <= 1) return "";
        if (progress < 0) progress = 0;
        if (progress > target) progress = target;
        return progress + " / " + target;
    }

    /// <summary>Açılanların yüzdesi (aşağı yuvarlanır; hepsi açılmadan %100 görünmez).</summary>
    public static int Percent(int unlocked, int total)
    {
        if (total <= 0) return 0;
        if (unlocked >= total) return 100;
        return unlocked * 100 / total;
    }

    /// <summary>Üstteki özet: "Açılan: 5 / 20 (%25)".</summary>
    public static string Summary(int unlocked, int total) =>
        Loc.F("achievements.summary", unlocked, total, Percent(unlocked, total));
}
