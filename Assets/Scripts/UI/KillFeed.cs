using UnityEngine;

/// <summary>
/// Ölüm bildirimi (kill feed): sağ üstte kısa satırlar, "Ahmet [simge] Ejderha » Ayşe". Senin öldürdüklerin sarı. Her satır
/// birkaç saniye kalır, en çok birkaç satır (<see cref="GameConfig"/> "Ölüm bildirimi"). Ayarlardan kapatılabilir.
/// <see cref="DeathEvents"/>'i dinler; tek kişilikte ve ağda aynı çalışır. Yalnızca görüntüdür.
/// </summary>
public class KillFeed : MonoBehaviour
{
    struct Entry
    {
        public string Source;
        public Sprite Icon;
        public string Middle;
        public string Victim;
        public bool Own;
    }

    const float LineGap = 6f;
    const float Pad = 10f;

    GameConfig config;
    TurnViewSource source;
    KillFeedLog<Entry> log;
    GUIStyle style;

    void Awake()
    {
        config = GameConfigLoader.Get();
        source = GetComponent<TurnViewSource>();
        log = new KillFeedLog<Entry>(config.killFeedMaxLines, config.killFeedSeconds);
    }

    void OnEnable() => DeathEvents.Died += OnDied;
    void OnDisable() => DeathEvents.Died -= OnDied;

    void OnDied(int victimId, DamageCause cause)
    {
        if (source == null) return;

        WordEntry word = FindWord(cause.WordId);
        string wordName = word != null ? word.DisplayFor(Loc.Current) : null;
        int sourceId = DeathLineText.FeedSourceId(cause, victimId);
        PlayerState local = source.LocalPlayer;

        log.Add(new Entry
        {
            Source = NameOf(sourceId) ?? string.Empty,
            Icon = word != null ? SpriteLibrary.Get(SpriteLibrary.NameFor(word)) : null,
            Middle = DeathLineText.FeedMiddle(cause, wordName, Loc.T),
            Victim = NameOf(victimId) ?? "?",
            Own = local != null && sourceId >= 0 && sourceId == local.Id,
        }, Time.unscaledTime);
    }

    WordEntry FindWord(string id)
    {
        if (string.IsNullOrEmpty(id) || source.AllWords == null) return null;
        foreach (WordEntry each in source.AllWords)
            if (each != null && each.id == id) return each;
        return null;
    }

    string NameOf(int playerId)
    {
        if (playerId < 0 || source.Players == null) return null;
        foreach (PlayerState player in source.Players)
            if (player != null && player.Id == playerId) return player.Name;
        return null;
    }

    void OnGUI()
    {
        if (!SettingsService.Current.killFeed || DeathReplayScreen.IsShowing || log == null) return;
        var lines = log.Visible(Time.unscaledTime);
        if (lines.Count == 0) return;

        EnsureStyle();
        float scale = Screen.height / config.collectionReferenceHeight;
        Matrix4x4 old = GUI.matrix;
        GUI.matrix = Matrix4x4.Scale(new Vector3(scale, scale, 1f));
        float width = Screen.width / scale;

        float lineHeight = config.killFeedFontSize + 2 * Pad * 0.6f;
        float y = config.killFeedMargin.y;
        for (int i = 0; i < lines.Count; i++)
        {
            float alpha = Mathf.Clamp01(log.LifeFraction(i, Time.unscaledTime) * 4f); // Son çeyrekte söner
            DrawLine(lines[i], width - config.killFeedMargin.x, y, lineHeight, alpha);
            y += lineHeight + LineGap;
        }

        GUI.matrix = old;
    }

    /// <summary>Satırı sağdan sola dizer: kaynak, simge, kelime/yer, », kurban.</summary>
    void DrawLine(Entry entry, float right, float y, float height, float alpha)
    {
        string head = entry.Source;
        string tail = (string.IsNullOrEmpty(entry.Middle) ? string.Empty : entry.Middle + "  ") + "»  " + entry.Victim;
        float headWidth = string.IsNullOrEmpty(head) ? 0f : style.CalcSize(new GUIContent(head)).x + 8f;
        float iconWidth = entry.Icon != null ? height - 4f : 0f;
        float tailWidth = style.CalcSize(new GUIContent(tail)).x;
        float total = headWidth + (iconWidth > 0f ? iconWidth + 6f : 0f) + tailWidth + 2 * Pad;

        Rect back = new Rect(right - total, y, total, height);
        Color backColor = config.killFeedBackColor;
        backColor.a *= alpha;
        UiDraw.Fill(back, backColor);

        Color text = entry.Own ? config.killFeedOwnColor : config.killFeedColor;
        text.a *= alpha;
        style.normal.textColor = text;

        float x = back.x + Pad;
        if (headWidth > 0f) { GUI.Label(new Rect(x, y, headWidth, height), head, style); x += headWidth; }
        if (iconWidth > 0f) { UiDraw.DrawSprite(new Rect(x, y + 2f, iconWidth, iconWidth), entry.Icon, alpha); x += iconWidth + 6f; }
        GUI.Label(new Rect(x, y, tailWidth + 4f, height), tail, style);
    }

    void EnsureStyle()
    {
        if (style != null) return;
        style = new GUIStyle(GUI.skin.label)
        {
            font = GameFont.Get(), fontSize = config.killFeedFontSize, alignment = TextAnchor.MiddleLeft, wordWrap = false, richText = false,
        };
    }
}
