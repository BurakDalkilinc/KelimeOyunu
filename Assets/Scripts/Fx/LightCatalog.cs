using UnityEngine;

/// <summary>
/// lights.json'dan okunan ışık kurallarının tek kopyası (ilk istenince yüklenir). Yaratık, arazi ve efekt görünümleri ışık
/// tanımını buradan alır.
/// </summary>
public static class LightCatalog
{
    const string DefaultPath = "Data/lights";

    static LightRules rules;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void ResetStatics() => rules = null;

    /// <summary>Geçerli kurallar; dosya yoksa ışıksız (eski görünüm).</summary>
    public static LightRules Rules
    {
        get
        {
            if (rules == null)
            {
                GameConfig config = GameConfigLoader.Get();
                string path = config != null && !string.IsNullOrEmpty(config.lightsResourcePath) ? config.lightsResourcePath : DefaultPath;
                rules = LightRules.LoadFromResources(path);
            }
            return rules;
        }
    }
}
