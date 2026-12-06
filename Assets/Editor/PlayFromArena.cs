using UnityEditor;
using UnityEditor.SceneManagement;

/// <summary>
/// Editörde Play'e basınca hangi sahne açık olursa olsun oyun Arena sahnesinden başlar (boş "Untitled" sahne açıkken
/// Play'in boş ekran göstermesini önler). Üst menüden "KelimeOyunu/Play hep Arena'dan başlasın" ile açılıp kapanır;
/// seçim bu bilgisayarda saklanır. Yalnızca editör içindir, oyunun kendisine girmez.
/// </summary>
[InitializeOnLoad]
public static class PlayFromArena
{
    const string ScenePath = "Assets/Scenes/Arena.unity";
    const string MenuPath = "KelimeOyunu/Play hep Arena'dan başlasın";
    const string PrefKey = "KelimeOyunu.PlayFromArena";

    static PlayFromArena()
    {
        EditorApplication.delayCall += Apply; // Menü ve sahneler yüklendikten sonra
    }

    static bool Enabled
    {
        get => EditorPrefs.GetBool(PrefKey, true);
        set => EditorPrefs.SetBool(PrefKey, value);
    }

    [MenuItem(MenuPath)]
    static void Toggle()
    {
        Enabled = !Enabled;
        Apply();
    }

    [MenuItem(MenuPath, true)]
    static bool ToggleValidate()
    {
        Menu.SetChecked(MenuPath, Enabled);
        return true;
    }

    static void Apply()
    {
        EditorSceneManager.playModeStartScene = Enabled ? AssetDatabase.LoadAssetAtPath<SceneAsset>(ScenePath) : null;
        Menu.SetChecked(MenuPath, Enabled);
    }
}
