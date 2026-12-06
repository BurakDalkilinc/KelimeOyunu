using UnityEngine;
using UnityEngine.InputSystem;

/// <summary>
/// Nişangâh (yalnızca elinde menzilli silah olan yerel oyuncu fareyle nişan alırken): normal imleç gizlenir, yerine dört kollu piksel
/// artı çizilir. Kollar sapma kadar açılır (art arda atış, koşarken ateş), atışta nişangâh yukarı seker, isabette kısa kırmızı X
/// (hitmarker) ve "tık" sesi çıkar. Yalnızca görüntü; sahibi (<see cref="PlayerController"/>, <see cref="NetworkPlayer"/>) her kare
/// <see cref="Show"/> ile söyler; söylenmeyen karede gizlenir.
/// </summary>
public class CrosshairView : MonoBehaviour
{
    static CrosshairView instance;

    GameConfig config;
    int shownFrame = -100;
    float spread;
    float kick;       // 0..1, atışta 1 olur ve söner
    float kickPixels; // Son atışın sekme yüksekliği (referans piksel)
    float hitLeft;
    int localShooterId = -1;
    bool cursorHidden;

    /// <summary>
    /// Bu kare nişangâhı göster: <paramref name="spreadDegrees"/> o anki sapma. <paramref name="shooterId"/> verilirse (tek kişilik sahne)
    /// o oyuncunun isabetleri doğrudan (<see cref="ShotEvents"/>) dinlenir; ağda -1 (isabeti host bildirir, bkz. <see cref="Hitmarker"/>).
    /// </summary>
    public static void Show(float spreadDegrees, int shooterId)
    {
        CrosshairView view = Ensure();
        if (view == null) return;
        view.shownFrame = Time.frameCount;
        view.spread = spreadDegrees;
        view.localShooterId = shooterId;
    }

    /// <summary>Atış: nişangâh geri tepme oranında yukarı seker.</summary>
    public static void Kick(float recoil)
    {
        if (instance == null || instance.config == null) return;
        instance.kick = 1f;
        instance.kickPixels = recoil * instance.config.crosshairKickPixels;
    }

    /// <summary>İsabet: kısa kırmızı X ve "tık".</summary>
    public static void Hitmarker()
    {
        CrosshairView view = Ensure();
        if (view == null || view.config == null) return;
        view.hitLeft = view.config.hitmarkerSeconds;
        AudioService service = AudioService.Instance;
        if (service != null && !string.IsNullOrEmpty(view.config.hitmarkerSound))
            service.Play(view.config.hitmarkerSound, view.config.hitmarkerVolume, 0.03f);
    }

    static CrosshairView Ensure()
    {
        if (instance != null) return instance;
        if (!Application.isPlaying) return null;
        var go = new GameObject("Nişangâh");
        instance = go.AddComponent<CrosshairView>();
        instance.config = GameConfigLoader.Get();
        return instance;
    }

    bool Visible => Time.frameCount - shownFrame <= 1 && config != null && Mouse.current != null;

    void OnEnable() => ShotEvents.Hit += OnShotHit;

    void OnDisable()
    {
        ShotEvents.Hit -= OnShotHit;
        SetCursorHidden(false);
    }

    void OnShotHit(int shooterId)
    {
        if (localShooterId >= 0 && shooterId == localShooterId) Hitmarker();
    }

    void Update()
    {
        SetCursorHidden(Visible && !UiInputBlock.IsBlocked);
        if (config == null) return;
        if (kick > 0f) kick = Mathf.Max(0f, kick - Time.unscaledDeltaTime / config.crosshairKickSeconds);
        if (hitLeft > 0f) hitLeft -= Time.unscaledDeltaTime;
    }

    void SetCursorHidden(bool hidden)
    {
        if (hidden == cursorHidden) return;
        cursorHidden = hidden;
        Cursor.visible = !hidden;
    }

    void OnGUI()
    {
        if (!Visible || UiInputBlock.IsBlocked || Event.current.type != EventType.Repaint) return;

        GUI.depth = -50;
        float scale = Screen.height / Mathf.Max(1f, config.collectionReferenceHeight);
        Vector2 mouse = Mouse.current.position.ReadValue();
        float lift = kick * kickPixels * scale;
        var center = new Vector2(Mathf.Round(mouse.x), Mathf.Round(Screen.height - mouse.y - lift));

        float thick = Mathf.Max(1f, Mathf.Round(config.crosshairThickness * scale));
        float length = Mathf.Max(2f, Mathf.Round(config.crosshairArmLength * scale));
        float gap = Mathf.Round((config.crosshairBaseGap + spread * config.crosshairGapPerDegree) * scale);

        DrawArms(center, gap, length, thick, config.crosshairOutlineColor, Mathf.Max(1f, Mathf.Round(scale)));
        DrawArms(center, gap, length, thick, config.crosshairColor, 0f);
        UiDraw.Fill(new Rect(center.x - thick * 0.5f, center.y - thick * 0.5f, thick, thick), config.crosshairColor); // Orta nokta

        if (hitLeft > 0f) DrawHitmarker(center, scale, thick);
    }

    /// <summary>Dört kol (yukarı, aşağı, sol, sağ); <paramref name="outline"/> > 0 ise kolları o kadar büyüterek kenar çizer.</summary>
    static void DrawArms(Vector2 c, float gap, float length, float thick, Color color, float outline)
    {
        float t = thick + outline * 2f;
        float l = length + outline * 2f;
        float g = gap - outline;
        UiDraw.Fill(new Rect(c.x - t * 0.5f, c.y - g - l, t, l), color);
        UiDraw.Fill(new Rect(c.x - t * 0.5f, c.y + g, t, l), color);
        UiDraw.Fill(new Rect(c.x - g - l, c.y - t * 0.5f, l, t), color);
        UiDraw.Fill(new Rect(c.x + g, c.y - t * 0.5f, l, t), color);
    }

    /// <summary>Kırmızı X: dört çapraz piksel basamağı (döndürme olmadan, piksel sanat görünümü).</summary>
    void DrawHitmarker(Vector2 c, float scale, float thick)
    {
        Color color = config.hitmarkerColor;
        color.a *= Mathf.Clamp01(hitLeft / Mathf.Max(0.01f, config.hitmarkerSeconds) * 2f);
        float size = config.hitmarkerSize * scale;
        float inner = config.crosshairBaseGap * scale;
        int steps = Mathf.Max(2, Mathf.RoundToInt((size - inner) / thick));
        for (int i = 0; i < steps; i++)
        {
            float d = inner + i * thick;
            UiDraw.Fill(new Rect(c.x + d, c.y + d, thick, thick), color);
            UiDraw.Fill(new Rect(c.x - d - thick, c.y + d, thick, thick), color);
            UiDraw.Fill(new Rect(c.x + d, c.y - d - thick, thick, thick), color);
            UiDraw.Fill(new Rect(c.x - d - thick, c.y - d - thick, thick, thick), color);
        }
    }
}
