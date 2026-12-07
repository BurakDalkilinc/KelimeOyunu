using UnityEngine;
using UnityEngine.InputSystem;

/// <summary>
/// Fareyle nişan: imlecin dünyadaki yerini karakterden imlece birim yöne çevirir ve sol tıkı (ateş) okur. Ayarlarda "Fareyle nişan"
/// kapalıysa ya da fare yoksa kapalıdır (o zaman Boşluk baktığın yöne ateş eder). Hedef seçilirken (fareyle rakip seçme) ve tam
/// ekran pencere açıkken sol tık ateş etmez. Yalnızca girdi; ateşin kendisini maç (ya da ağda host) hesaplar.
/// </summary>
public static class AimInput
{
    const int PickGraceFrames = 2;
    static int pickFrame = -100;

    /// <summary>Fareyle nişan açık mı (ayar + fare var)?</summary>
    public static bool Enabled => Mouse.current != null && SettingsService.Current.mouseAim;

    /// <summary>Hedef seçici bu kare fareyi kullanıyor: sol tık ateş etmesin (seçiciler her kare çağırır).</summary>
    public static void MarkTargetPicking() => pickFrame = Time.frameCount;

    /// <summary>Sol tık şu an ateş için basılı mı?</summary>
    public static bool FireHeld
    {
        get
        {
            Mouse mouse = Mouse.current;
            if (mouse == null || UiInputBlock.IsBlocked || EmoteWheel.IsOpen) return false; // Emote çarkı açıkken tık seçimdir
            if (Time.frameCount - pickFrame <= PickGraceFrames) return false;
            return mouse.leftButton.isPressed;
        }
    }

    /// <summary>Karakterden (<paramref name="from"/>) imlece doğru birim yön. Kamera ya da fare yoksa ya da imleç karakterin üstündeyse false.</summary>
    public static bool TryGetDirection(Vector2 from, out Vector2 direction)
    {
        direction = Vector2.up;
        Mouse mouse = Mouse.current;
        Camera camera = Camera.main;
        if (mouse == null || camera == null) return false;

        Vector2 screen = mouse.position.ReadValue();
        Vector3 world = camera.ScreenToWorldPoint(new Vector3(screen.x, screen.y, -camera.transform.position.z));
        return AimAngleCodec.TrySanitize((Vector2)world - from, out direction);
    }
}
