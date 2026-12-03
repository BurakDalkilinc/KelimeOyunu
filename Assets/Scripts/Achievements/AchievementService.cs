using System.Collections.Generic;
using System.IO;
using UnityEngine;

/// <summary>
/// Bu bilgisayardaki oyuncunun tek başarım defteri: ilk istenince achievements.json ve kayıt dosyasından kurulur, sahneler arasında
/// aynı kalır. Bir başarım açılınca kaydı hemen yazar ve eklenen yerlere (<see cref="IAchievementSink"/>: ekrandaki bildirim,
/// ileride Steam) haber verir. Kişisel ilerlemedir; sunucuya gitmez.
/// </summary>
public static class AchievementService
{
    static AchievementBook book;
    static ICollectionStore store;
    static readonly List<IAchievementSink> sinks = new List<IAchievementSink>();
    static bool quitHooked;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void ResetStatics()
    {
        book = null;
        store = null;
        sinks.Clear();
        if (quitHooked) Application.quitting -= Save;
        quitHooked = false;
    }

    /// <summary>Başarım defteri; ilk çağrıda yüklenir.</summary>
    public static AchievementBook Book
    {
        get
        {
            if (book == null) Load();
            return book;
        }
    }

    /// <summary>Açılma haberini alacak yeri ekler (aynısı iki kez eklenmez).</summary>
    public static void AddSink(IAchievementSink sink)
    {
        if (sink != null && !sinks.Contains(sink)) sinks.Add(sink);
    }

    public static void RemoveSink(IAchievementSink sink) => sinks.Remove(sink);

    /// <summary>Kaydı diske yazar.</summary>
    public static void Save()
    {
        if (book == null || store == null) return;
        AchievementStorage.Save(store, book);
    }

    static void Load()
    {
        GameConfig config = GameConfigLoader.Get();
        AchievementCatalog catalog = AchievementCatalog.LoadFromResources(config.achievementsPath);
        store = new FileCollectionStore(Path.Combine(Application.persistentDataPath, config.achievementsFileName));
        book = AchievementStorage.Load(store, catalog.Achievements);
        book.Unlocked += OnUnlocked;

        if (!quitHooked)
        {
            Application.quitting += Save;
            quitHooked = true;
        }
    }

    static void OnUnlocked(AchievementDefinition achievement)
    {
        Save();
        AchievementToast.Show(achievement);
        for (int i = sinks.Count - 1; i >= 0; i--) sinks[i].OnUnlocked(achievement);
    }
}
