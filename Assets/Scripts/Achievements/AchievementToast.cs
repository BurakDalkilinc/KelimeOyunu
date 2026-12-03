using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Başarım açılınca sağ üstte kayarak giren kart (IMGUI): simge, "Başarım açıldı!" ve başarımın adı. Aynı anda birden çok
/// başarım açılırsa sırayla gösterilir. Sahneler arasında yaşar; ilk bildirimde kendiliğinden oluşur.
/// </summary>
public class AchievementToast : MonoBehaviour
{
    static AchievementToast instance;

    readonly Queue<AchievementDefinition> queue = new Queue<AchievementDefinition>();
    AchievementDefinition current;
    float shownAt;
    GameConfig config;
    GUIStyle titleStyle, nameStyle;

    /// <summary>Bildirimi sıraya ekler.</summary>
    public static void Show(AchievementDefinition achievement)
    {
        if (achievement == null) return;
        if (instance == null)
        {
            var go = new GameObject("AchievementToast");
            DontDestroyOnLoad(go);
            instance = go.AddComponent<AchievementToast>();
        }
        instance.queue.Enqueue(achievement);
    }

    /// <summary>Kartın kayma oranı: 0 = ekran dışında, 1 = yerinde. Giriş ve çıkış aynı süre.</summary>
    public static float SlideAmount(float elapsed, float total, float slide)
    {
        if (elapsed <= 0f || elapsed >= total) return 0f;
        if (slide <= 0f) return 1f;
        if (elapsed < slide) return Easing.OutCubic(elapsed / slide);
        if (elapsed > total - slide) return Easing.OutCubic((total - elapsed) / slide);
        return 1f;
    }

    void OnDestroy()
    {
        if (instance == this) instance = null;
    }

    void Update()
    {
        if (config == null) config = GameConfigLoader.Get();
        float now = Time.unscaledTime;

        if (current != null && now - shownAt >= config.achievementToastSeconds) current = null;
        if (current == null && queue.Count > 0)
        {
            current = queue.Dequeue();
            shownAt = now;
            GameAudio.Play(SoundId.WordOk, config.achievementToastVolume);
        }
    }

    void OnGUI()
    {
        if (current == null || config == null) return;
        EnsureStyles();

        GUI.depth = -200; // Defter ve ayarların da üstünde
        float scale = Screen.height / config.collectionReferenceHeight;
        Matrix4x4 old = GUI.matrix;
        GUI.matrix = Matrix4x4.Scale(new Vector3(scale, scale, 1f));
        float width = Screen.width / scale;

        float t = SlideAmount(Time.unscaledTime - shownAt, config.achievementToastSeconds, config.achievementToastSlideSeconds);
        Vector2 size = config.achievementToastSize;
        float m = config.achievementToastMargin;
        float x = Mathf.Lerp(width, width - size.x - m, t);
        Rect card = new Rect(Mathf.Round(x), m, size.x, size.y);

        UiDraw.Outline(card, config.achievementToastEdgeColor, config.achievementToastEdgeThickness);
        UiDraw.Fill(card, config.achievementToastColor);

        float pad = config.achievementToastPadding;
        float iconSize = size.y - 2 * pad;
        Rect iconRect = new Rect(card.x + pad, card.y + pad, iconSize, iconSize);
        Sprite icon = SpriteLibrary.Get(current.icon);
        if (icon != null) UiDraw.DrawSprite(iconRect, icon, 1f);
        else UiDraw.Fill(iconRect, config.achievementToastEdgeColor);

        float textX = iconRect.xMax + pad;
        float textWidth = card.xMax - pad - textX;
        GUI.Label(new Rect(textX, card.y + pad, textWidth, iconSize * 0.4f), Loc.T("achievements.unlocked_toast"), titleStyle);
        GUI.Label(new Rect(textX, card.y + pad + iconSize * 0.4f, textWidth, iconSize * 0.6f), current.DisplayName(Loc.Current), nameStyle);

        GUI.matrix = old;
    }

    void EnsureStyles()
    {
        if (titleStyle != null) return;
        Font font = GameFont.Get();
        titleStyle = new GUIStyle(GUI.skin.label) { font = font, fontSize = config.achievementToastTitleFontSize, alignment = TextAnchor.MiddleLeft };
        titleStyle.normal.textColor = config.achievementToastTitleColor;
        nameStyle = new GUIStyle(titleStyle) { fontSize = config.achievementToastNameFontSize, wordWrap = true };
        nameStyle.normal.textColor = config.achievementToastTextColor;
    }
}
