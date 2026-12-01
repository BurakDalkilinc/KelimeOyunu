#if UNITY_EDITOR
using UnityEditor;
using UnityEngine;
using UnityEngine.InputSystem;

/// <summary>
/// Fragman kaydı oturumu (yalnızca Unity Editor'da). Editör tarafı <see cref="ShotKey"/>'e bir sahne adı yazıp Play'e basar;
/// sahne yüklenmeden önce maç ayarları o sahneye göre değiştirilir (20 oyuncu, sabit harita ve tohum), sahne yüklenince
/// <see cref="TrailerDirector"/> eklenir. Play bitince ayarlar eski hâline döner. Normal Play'de hiçbir şey yapmaz.
/// </summary>
public static class TrailerSession
{
    /// <summary>Kaydedilecek sahnenin adı (SessionState). Okununca silinir: sonraki normal Play etkilenmez.</summary>
    public const string ShotKey = "WordRoyale.Trailer.Shot";

    /// <summary>Kaydın durumu (SessionState): "recording", "done:&lt;kare&gt;" ya da "error:&lt;mesaj&gt;".</summary>
    public const string StatusKey = "WordRoyale.Trailer.Status";

    /// <summary>Bu Play'de kaydedilen sahne; normal Play'de boş.</summary>
    public static string Shot { get; private set; } = string.Empty;

    static GameConfig config;
    static int savedBotCount, savedRandomSeed, savedTerrainSeed;
    static string savedTheme;
    static string savedLanguage;
    static InputSettings.BackgroundBehavior savedBackground;
    static InputSettings.EditorInputBehaviorInPlayMode savedEditorInput;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    static void BeforeSceneLoad()
    {
        Shot = SessionState.GetString(ShotKey, string.Empty);
        if (string.IsNullOrEmpty(Shot)) return;
        SessionState.EraseString(ShotKey);

        TrailerShotSettings settings = TrailerShots.SettingsFor(Shot);
        if (settings == null)
        {
            SessionState.SetString(StatusKey, "error:bilinmeyen sahne " + Shot);
            Shot = string.Empty;
            return;
        }

        config = GameConfigLoader.Get();
        savedBotCount = config.botCount;
        savedRandomSeed = config.randomSeed;
        savedTerrainSeed = config.terrainSeed;
        savedTheme = config.forcedMapTheme;
        savedLanguage = Loc.Current;

        config.botCount = settings.BotCount;
        config.randomSeed = settings.Seed;
        config.terrainSeed = settings.Seed;
        config.forcedMapTheme = settings.Theme;
        Loc.SetLanguage(TrailerShots.Language);

        // Kayıt sırasında Unity arka planda olabilir: klavye kapanmasın ve otomatik pilotun bastığı tuşlar oyuna gitsin.
        savedBackground = InputSystem.settings.backgroundBehavior;
        savedEditorInput = InputSystem.settings.editorInputBehaviorInPlayMode;
        InputSystem.settings.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus;
        InputSystem.settings.editorInputBehaviorInPlayMode = InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;

        SessionState.SetString(StatusKey, "recording");
        Application.quitting += Restore;
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void AfterSceneLoad()
    {
        if (string.IsNullOrEmpty(Shot)) return;
        new GameObject("Fragman yönetmeni").AddComponent<TrailerDirector>();
    }

    /// <summary>Play bitince maç ayarlarını ve dili eski hâline getirir (ayar dosyası diske yazılmamış olur).</summary>
    static void Restore()
    {
        Application.quitting -= Restore;
        if (config != null)
        {
            config.botCount = savedBotCount;
            config.randomSeed = savedRandomSeed;
            config.terrainSeed = savedTerrainSeed;
            config.forcedMapTheme = savedTheme;
        }
        if (!string.IsNullOrEmpty(savedLanguage)) Loc.SetLanguage(savedLanguage);
        InputSystem.settings.backgroundBehavior = savedBackground;
        InputSystem.settings.editorInputBehaviorInPlayMode = savedEditorInput;
        Shot = string.Empty;
    }
}
#endif
