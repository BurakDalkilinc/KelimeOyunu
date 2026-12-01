using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

public static class TrailerRecord
{
    // Bir fragman sahnesini başlatır: Game görünümü 1920x1080, Arena sahnesi, Play.
    public static string Start(string shot)
    {
        if (EditorApplication.isPlaying) return "zaten Play'de";
        if (EditorSceneManager.GetActiveScene().path != "Assets/Scenes/Arena.unity")
        {
            EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo();
            EditorSceneManager.OpenScene("Assets/Scenes/Arena.unity");
        }
        PlayModeWindow.SetCustomRenderingResolution(1920, 1080, "Fragman 1080p");
        SessionState.SetString("WordRoyale.Trailer.Status", "starting");
        SessionState.SetString("WordRoyale.Trailer.Shot", shot);
        EditorApplication.isPlaying = true;
        return "başladı: " + shot;
    }

    public static string Status()
    {
        return SessionState.GetString("WordRoyale.Trailer.Status", "") + " playing=" + EditorApplication.isPlaying;
    }
}
