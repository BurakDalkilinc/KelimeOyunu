using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Başarımlar ekranı (IMGUI, defterle aynı görünüm): üstte özet, ortada sayfa sayfa başarım satırları (simge, ad, açıklama,
/// ilerleme çubuğu), altta sayfa düğmeleri ve Kapat. Açılanlar renkli, kilitliler gri; gizliler açılana kadar "???".
/// Yazılar <see cref="AchievementText"/>, kurallar <see cref="AchievementBook"/> içindedir; burası yalnızca çizim ve tıklama.
/// </summary>
public class AchievementScreen : MonoBehaviour
{
    const string PageSprite = "ui_book_page";
    const string FrameSprite = "ui_card_frame";
    const string FrameLockedSprite = "ui_card_frame_locked_plain";
    const string LockIconSprite = "ui_icon_lock";

    static AchievementScreen instance;

    /// <summary>Ekran açık mı? Açıkken menüler kendilerini çizmez.</summary>
    public static bool IsOpen => instance != null && instance.isActiveAndEnabled;

    public static void Open()
    {
        if (instance == null) instance = new GameObject("AchievementScreen").AddComponent<AchievementScreen>();
        instance.gameObject.SetActive(true);
        instance.Refresh();
        GameAudio.PageTurn();
    }

    public static void Close()
    {
        if (instance != null) instance.gameObject.SetActive(false);
    }

    GameConfig config;
    AchievementBook book;
    readonly List<AchievementDefinition> ordered = new List<AchievementDefinition>();
    int page;

    GUIStyle pageStyle, frameStyle, frameLockedStyle;
    GUIStyle titleStyle, textStyle, smallStyle, rightStyle, centerStyle, buttonStyle;
    bool stylesReady;

    void OnDestroy()
    {
        if (instance == this) instance = null;
    }

    /// <summary>Açılanlar önce (dosya sırasıyla), sonra kilitliler.</summary>
    void Refresh()
    {
        config = GameConfigLoader.Get();
        book = AchievementService.Book;
        ordered.Clear();
        foreach (AchievementDefinition each in book.Definitions) if (book.IsUnlocked(each.id)) ordered.Add(each);
        foreach (AchievementDefinition each in book.Definitions) if (!book.IsUnlocked(each.id)) ordered.Add(each);
        page = CollectionPaging.ClampPage(page, ordered.Count, config.achievementRowsPerPage);
    }

    void ChangePage(int delta)
    {
        int before = page;
        page = CollectionPaging.ClampPage(page + delta, ordered.Count, config.achievementRowsPerPage);
        if (page != before) GameAudio.PageTurn();
    }

    void OnGUI()
    {
        if (book == null) Refresh();
        EnsureStyles();
        HandleKeys();

        GUI.depth = -100;
        float scale = Screen.height / config.collectionReferenceHeight;
        Matrix4x4 oldMatrix = GUI.matrix;
        GUI.matrix = Matrix4x4.Scale(new Vector3(scale, scale, 1f));
        float width = Screen.width / scale;
        float height = config.collectionReferenceHeight;

        UiDraw.Fill(new Rect(0, 0, width, height), config.collectionBackdropColor);

        float m = config.collectionMargin;
        Rect pageRect = new Rect(m, m, width - 2 * m, height - 2 * m);
        DrawFrame(pageRect, pageStyle, config.collectionPageColor);

        float p = config.collectionPadding;
        Rect inner = new Rect(pageRect.x + p, pageRect.y + p, pageRect.width - 2 * p, pageRect.height - 2 * p);
        float gap = config.collectionCardSpacing;
        float headerHeight = config.collectionHeaderHeight * 0.5f;

        Rect header = new Rect(inner.x, inner.y, inner.width, headerHeight);
        Rect footer = new Rect(inner.x, inner.yMax - config.collectionFooterHeight, inner.width, config.collectionFooterHeight);
        Rect list = new Rect(inner.x, header.yMax + gap, inner.width, footer.y - header.yMax - 2 * gap);

        GUI.Label(header, Loc.T("achievements.title"), titleStyle);
        GUI.Label(header, AchievementText.Summary(book.UnlockedCount, book.TotalCount), rightStyle);
        DrawList(list);
        DrawFooter(footer);

        GUI.matrix = oldMatrix;
    }

    void HandleKeys()
    {
        Event e = Event.current;
        // Esc'yi tek bir yer dinler (SettingsHotkey).
        if (e.type == EventType.KeyDown && e.keyCode == KeyCode.LeftArrow) { ChangePage(-1); e.Use(); }
        else if (e.type == EventType.KeyDown && e.keyCode == KeyCode.RightArrow) { ChangePage(1); e.Use(); }
        else if (e.type == EventType.ScrollWheel) { ChangePage(e.delta.y > 0 ? 1 : -1); e.Use(); }
    }

    void DrawList(Rect area)
    {
        if (ordered.Count == 0)
        {
            GUI.Label(area, Loc.T("achievements.empty"), centerStyle);
            return;
        }

        float gap = config.collectionCardSpacing;
        int perPage = config.achievementRowsPerPage;
        float rowHeight = Mathf.Min(config.achievementRowHeight, (area.height - gap * (perPage - 1)) / perPage);
        List<AchievementDefinition> rows = CollectionPaging.Slice(ordered, page, perPage);
        for (int i = 0; i < rows.Count; i++)
            DrawRow(new Rect(area.x, area.y + i * (rowHeight + gap), area.width, rowHeight), rows[i]);
    }

    void DrawRow(Rect rect, AchievementDefinition achievement)
    {
        bool unlocked = book.IsUnlocked(achievement.id);
        string language = Loc.Current;
        DrawFrame(rect, unlocked ? frameStyle : frameLockedStyle, unlocked ? config.achievementUnlockedColor : config.achievementLockedColor);

        float inset = config.collectionFrameBorder * config.collectionFramePixelScale + config.collectionCardSpacing * 0.5f;
        Rect content = new Rect(rect.x + inset, rect.y + inset * 0.5f, rect.width - 2 * inset, rect.height - inset);

        // Simge: açılmadıysa soluk; gizli ve kilitliyse kilit simgesi.
        float iconSize = Mathf.Min(config.achievementIconSize, content.height);
        Rect iconRect = new Rect(content.x, content.y + (content.height - iconSize) * 0.5f, iconSize, iconSize);
        Sprite icon = achievement.hidden && !unlocked ? SpriteLibrary.Get(LockIconSprite) : SpriteLibrary.Get(achievement.icon);
        float alpha = unlocked ? 1f : config.achievementLockedIconAlpha;
        if (icon != null) UiDraw.DrawSprite(iconRect, icon, achievement.hidden && !unlocked ? 1f : alpha);

        // Sağda ilerleme (hedef 1'den büyükse çubuk + sayı; açıldıysa "Açıldı").
        float barWidth = Mathf.Min(config.achievementBarMaxWidth, content.width * 0.3f);
        Rect right = new Rect(content.xMax - barWidth, content.y, barWidth, content.height);
        int target = AchievementBook.Target(achievement);
        int progress = book.Progress(achievement.id);
        if (unlocked)
        {
            GUI.Label(right, Loc.T("achievements.unlocked"), centerStyle);
        }
        else if (target > 1)
        {
            float barHeight = content.height * 0.22f;
            Rect bar = new Rect(right.x, right.y + content.height * 0.5f - barHeight * 0.5f, right.width, barHeight);
            UiDraw.Fill(bar, config.achievementBarBackColor);
            UiDraw.Fill(new Rect(bar.x, bar.y, bar.width * progress / target, bar.height), config.achievementBarFillColor);
            GUI.Label(new Rect(right.x, bar.yMax, right.width, content.yMax - bar.yMax), AchievementText.ProgressLabel(progress, target), smallStyle);
        }

        // Ortada ad ve açıklama.
        float textX = iconRect.xMax + config.collectionCardSpacing;
        float textWidth = right.x - config.collectionCardSpacing - textX;
        GUI.Label(new Rect(textX, content.y, textWidth, content.height * 0.5f), AchievementText.Name(achievement, unlocked, language), textStyle);
        GUI.Label(new Rect(textX, content.y + content.height * 0.5f, textWidth, content.height * 0.5f),
            AchievementText.Description(achievement, unlocked, language), smallStyle);
    }

    void DrawFooter(Rect area)
    {
        int pageCount = CollectionPaging.PageCount(ordered.Count, config.achievementRowsPerPage);
        float gap = config.collectionCardSpacing;
        float buttonWidth = (area.width - 3 * gap) / 4f;

        GUI.enabled = page > 0;
        if (GUI.Button(new Rect(area.x, area.y, buttonWidth, area.height), Loc.T("collection.previous"), buttonStyle)) ChangePage(-1);
        GUI.enabled = true;

        GUI.Label(new Rect(area.x + buttonWidth + gap, area.y, buttonWidth, area.height), CollectionText.PageLabel(page, pageCount), centerStyle);

        GUI.enabled = page < pageCount - 1;
        if (GUI.Button(new Rect(area.x + 2 * (buttonWidth + gap), area.y, buttonWidth, area.height), Loc.T("collection.next"), buttonStyle)) ChangePage(1);
        GUI.enabled = true;

        if (GUI.Button(new Rect(area.x + 3 * (buttonWidth + gap), area.y, buttonWidth, area.height), Loc.T("collection.close"), buttonStyle)) { GameAudio.Click(); Close(); }
    }

    void DrawFrame(Rect rect, GUIStyle style, Color fallback) => UiDraw.Frame(rect, style, fallback, config.collectionFramePixelScale);

    void EnsureStyles()
    {
        if (stylesReady) return;
        stylesReady = true;

        pageStyle = UiDraw.NineSlice(PageSprite, config.collectionPageBorder);
        frameStyle = UiDraw.NineSlice(FrameSprite, config.collectionFrameBorder);
        frameLockedStyle = UiDraw.NineSlice(FrameLockedSprite, config.collectionFrameBorder);

        Font font = GameFont.Get();
        textStyle = new GUIStyle(GUI.skin.label) { font = font, fontSize = config.collectionFontSize, alignment = TextAnchor.MiddleLeft, clipping = TextClipping.Clip };
        textStyle.normal.textColor = config.collectionTextColor;
        smallStyle = new GUIStyle(textStyle) { fontSize = config.collectionSmallFontSize, wordWrap = true, alignment = TextAnchor.UpperLeft };
        titleStyle = new GUIStyle(textStyle) { fontSize = config.collectionTitleFontSize };
        rightStyle = new GUIStyle(textStyle) { alignment = TextAnchor.MiddleRight };
        centerStyle = new GUIStyle(textStyle) { alignment = TextAnchor.MiddleCenter };
        buttonStyle = new GUIStyle(GUI.skin.button) { font = font, fontSize = config.collectionFontSize };
    }
}
