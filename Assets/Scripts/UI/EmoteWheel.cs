using UnityEngine;
using UnityEngine.InputSystem;

/// <summary>
/// Emote çarkı (yalnızca görüntü ve seçim): çark tuşu basılıyken farenin olduğu yerde 8 dilimli bir çark açılır; fare bir dilime
/// gidince o emote parlar, tuş bırakılınca seçilir (<see cref="EmoteInput"/> okur). Ortada bırakılırsa bir şey olmaz. Açıkken sol tık
/// ateş etmez (<see cref="AimInput"/>). Kendi kendini kurar; sahneye elle eklenmez.
/// </summary>
public class EmoteWheel : MonoBehaviour
{
    static EmoteWheel instance;

    GameConfig config;
    Vector2 center;        // Ekran (IMGUI) koordinatı
    int selected = -1;
    float openedAt;
    GUIStyle labelStyle;

    /// <summary>Çark açık mı?</summary>
    public static bool IsOpen => instance != null && instance.enabled && instance.open;

    /// <summary>Şu an parlayan dilim (yoksa -1).</summary>
    public static int Selected => instance != null && instance.open ? instance.selected : -1;

    bool open;

    /// <summary>Çarkı farenin olduğu yerde açar.</summary>
    public static void Open()
    {
        EmoteWheel wheel = Ensure();
        if (wheel == null) return;
        Mouse mouse = Mouse.current;
        Vector2 at = mouse != null ? mouse.position.ReadValue() : new Vector2(Screen.width * 0.5f, Screen.height * 0.5f);
        wheel.center = new Vector2(at.x, Screen.height - at.y);
        wheel.selected = -1;
        wheel.open = true;
        wheel.openedAt = Time.unscaledTime;
    }

    /// <summary>Çarkı kapatır (seçim yapmadan).</summary>
    public static void Close()
    {
        if (instance != null) instance.open = false;
    }

    static EmoteWheel Ensure()
    {
        if (instance != null) return instance;
        if (!Application.isPlaying) return null;
        var go = new GameObject("Emote çarkı");
        DontDestroyOnLoad(go);
        instance = go.AddComponent<EmoteWheel>();
        instance.config = GameConfigLoader.Get();
        return instance;
    }

    float Scale => Screen.height / Mathf.Max(1f, config.collectionReferenceHeight);

    void Update()
    {
        if (!open) return;
        Mouse mouse = Mouse.current;
        if (mouse == null) return;
        Vector2 at = mouse.position.ReadValue();
        Vector2 delta = new Vector2(at.x, Screen.height - at.y) - center;
        selected = EmoteWheelMath.SectorAt(delta / Scale, EmoteCatalog.Default.Count, config.emoteWheelDeadZone);
    }

    void OnGUI()
    {
        if (!open || config == null || Event.current.type != EventType.Repaint) return;
        EmoteCatalog catalog = EmoteCatalog.Default;
        if (catalog.Count == 0) return;

        GUI.depth = -90;
        float scale = Scale;
        float grow = Mathf.SmoothStep(0.6f, 1f, Mathf.Clamp01((Time.unscaledTime - openedAt) / 0.12f));
        float radius = config.emoteWheelRadius * scale * grow;
        float cell = radius * 0.62f;

        if (labelStyle == null)
            labelStyle = new GUIStyle { font = GameFont.Get(), alignment = TextAnchor.UpperCenter, wordWrap = false };
        labelStyle.fontSize = Mathf.RoundToInt(config.emoteWheelFontSize * scale);

        UiSprites.Fill(new Rect(center.x - 6f * scale, center.y - 6f * scale, 12f * scale, 12f * scale), config.emoteWheelColor);
        for (int i = 0; i < catalog.Count; i++)
        {
            EmoteDefinition emote = catalog.At(i);
            Vector2 at = center + EmoteWheelMath.SectorDirection(i, catalog.Count) * radius;
            Rect box = new Rect(at.x - cell * 0.5f, at.y - cell * 0.5f, cell, cell);
            bool chosen = i == selected;
            UiSprites.Fill(UiDraw.Shrink(box, chosen ? 1.12f : 1f), chosen ? config.emoteWheelSelectedColor : config.emoteWheelColor);
            UiSprites.Draw(UiDraw.Shrink(box, 0.7f), SpriteLibrary.Get(emote.icon), Color.white);

            string label = Loc.T(emote.nameKey);
            if (i < EmoteInput.QuickKeyCount) label = (i + EmoteInput.FirstQuickDigit) + " " + label;
            Rect text = new Rect(box.x - cell, box.yMax + 2f * scale, cell * 3f, labelStyle.fontSize * 1.4f);
            UiSprites.OutlinedLabel(text, label, labelStyle, chosen ? config.emoteWheelSelectedColor : Color.white,
                                    new Color(0f, 0f, 0f, 0.85f), Mathf.Max(1f, scale));
        }
    }
}
