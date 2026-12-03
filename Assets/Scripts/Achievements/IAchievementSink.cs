/// <summary>
/// Başarım açılınca haber alan yer (ekrandaki bildirim; ileride Steam başarımları). <see cref="AchievementService.AddSink"/> ile eklenir.
/// </summary>
public interface IAchievementSink
{
    void OnUnlocked(AchievementDefinition achievement);
}
