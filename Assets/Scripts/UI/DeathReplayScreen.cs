using UnityEngine;
using UnityEngine.InputSystem;

/// <summary>
/// Ölüm tekrarı: yerel oyuncu elenince ekran kısa bir an kararır, son saniyeler (<see cref="ReplayRecorder"/>'ın halkasından)
/// tekrar oynar, son kısmı ağır çekimdir; kenarlarda film şeridi ve eski TV çizgileri, köşede kırmızı "TEKRAR" yazısı.
/// Sonunda ölüm karesi donar, öldürenin üstünde ok çıkar ve hafifçe yakınlaşır. Altta ölüm kartı: komik cümle
/// (<see cref="DeathLineText"/>), kelimenin simgesi, yazanın adı. Oyun arkada sürer (çok oyunculu); Boşluk/Esc/tıkla geçilir,
/// bitince hayalet olarak devam edilir. Botlarda ve ayar kapalıyken yok. Yalnızca görüntüdür.
/// </summary>
public class DeathReplayScreen : MonoBehaviour
{
    enum State { Idle, Fade, Play, Freeze }

    const float SkipGraceSeconds = 0.25f;
    const float FreezeZoomSeconds = 0.4f;
    const float ArrowSize = 46f;

    static DeathReplayScreen showing;

    GameConfig config;
    TurnViewSource source;
    ReplayRecorder recorder;
    ReplayTimeline timeline;

    State state;
    float stateTime;
    float totalTime;
    int windowFrames;
    RenderTexture frame;

    bool sawDead; // Ağda eleme mesajı can senkronundan önce gelebilir: "yeniden doğdu" ancak ölü görüldükten sonra sayılır
    bool hasFocus;
    Vector2 focus; // Görüntü (viewport) koordinatı, 0..1
    string sentence;
    string byLine;
    Sprite icon;

    GUIStyle sentenceStyle, smallStyle, tagStyle;
    Texture2D scanlines, arrow, disc;

    /// <summary>Şu an bir tekrar gösteriliyor mu? (Esc bu sırada ayarları açmaz, tekrarı geçer.)</summary>
    public static bool IsShowing => showing != null && showing.state != State.Idle;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void ResetStatics() => showing = null;

    /// <summary>Gösterilen tekrarı bitirir (Esc).</summary>
    public static void SkipActive()
    {
        if (showing != null) showing.Finish();
    }

    void Awake()
    {
        config = GameConfigLoader.Get();
        source = GetComponent<TurnViewSource>();
        recorder = GetComponent<ReplayRecorder>();
    }

    void OnEnable() => DeathEvents.Died += OnDied;

    void OnDisable()
    {
        DeathEvents.Died -= OnDied;
        Finish();
    }

    void OnDestroy()
    {
        if (scanlines != null) Destroy(scanlines);
        if (arrow != null) Destroy(arrow);
        if (disc != null) Destroy(disc);
    }

    void OnDied(int victimId, DamageCause cause)
    {
        if (!SettingsService.Current.deathReplay || source == null || recorder == null) return;
        PlayerState local = source.LocalPlayer;
        if (local == null || local.IsBot || local.Id != victimId) return;
        if (recorder.Ring == null || recorder.Ring.Count == 0) return;

        timeline = new ReplayTimeline(config.replayShowSeconds, config.replaySlowMotionSeconds, config.replaySlowMotionSpeed);
        windowFrames = recorder.Ring.WindowLength(ReplayRing.FramesFor(config.replayShowSeconds, recorder.FramesPerSecond));
        recorder.Paused = true; // Halka tekrar bitene kadar değişmesin

        hasFocus = false;
        Camera camera = Camera.main;
        if (camera != null && DeathFocusFinder.TryFind(cause, victimId, out Vector2 world))
        {
            Vector3 viewport = camera.WorldToViewportPoint(world);
            focus = new Vector2(viewport.x, viewport.y);
            hasFocus = focus.x > 0.02f && focus.x < 0.98f && focus.y > 0.02f && focus.y < 0.98f;
        }

        BuildCard(cause, victimId);
        showing = this;
        Enter(State.Fade);
    }

    void BuildCard(DamageCause cause, int victimId)
    {
        WordEntry word = FindWord(cause.WordId);
        string wordName = word != null ? word.DisplayFor(Loc.Current) : null;
        string sourceName = NameOf(DeathLineText.FeedSourceId(cause, victimId));
        if (cause.HasSource && cause.SourceId == victimId) sourceName = NameOf(victimId);

        string highlight = "#" + ColorUtility.ToHtmlStringRGB(config.killFeedOwnColor);
        sentence = DeathLineText.Sentence(cause, victimId, sourceName, wordName, Random.Range(0, DeathLineText.Variants), Loc.T,
                                          text => "<b><color=" + highlight + ">" + text + "</color></b>");
        icon = word != null ? SpriteLibrary.Get(SpriteLibrary.NameFor(word)) : null;

        bool showAuthor = word != null && !string.IsNullOrEmpty(sourceName) && !cause.Pushed && cause.SourceId != victimId;
        byLine = showAuthor ? Loc.F("replay.by", sourceName) : string.Empty;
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

    void Enter(State next)
    {
        state = next;
        stateTime = 0f;
        if (next == State.Fade) { totalTime = 0f; sawDead = false; }
    }

    void Finish()
    {
        if (state == State.Idle) return;
        state = State.Idle;
        frame = null;
        if (recorder != null) recorder.Paused = false;
        if (showing == this) showing = null;
    }

    void Update()
    {
        if (state == State.Idle) return;

        float dt = Time.unscaledDeltaTime;
        stateTime += dt;
        totalTime += dt;

        PlayerState local = source != null ? source.LocalPlayer : null;
        if (local != null && !local.IsAlive) sawDead = true;
        bool revived = local != null && local.IsAlive && (sawDead || totalTime > 2f);
        if (local == null || revived) { Finish(); return; } // Yeniden doğdu ya da maç sıfırlandı

        if (totalTime > SkipGraceSeconds && SkipPressed()) { Finish(); return; }

        switch (state)
        {
            case State.Fade:
                if (stateTime >= config.replayFadeSeconds) Enter(State.Play);
                break;
            case State.Play:
                frame = FrameAt(timeline.SourceTime(stateTime));
                if (stateTime >= timeline.PlaybackSeconds) Enter(State.Freeze);
                break;
            case State.Freeze:
                frame = FrameAt(timeline.ShowSeconds);
                if (stateTime >= config.replayFreezeSeconds) Finish();
                break;
        }
    }

    static bool SkipPressed()
    {
        if (UiInputBlock.IsBlocked) return false;
        Keyboard keyboard = Keyboard.current;
        Mouse mouse = Mouse.current;
        return (keyboard != null && keyboard.spaceKey.wasPressedThisFrame) || (mouse != null && mouse.leftButton.wasPressedThisFrame);
    }

    RenderTexture FrameAt(float sourceTime)
    {
        if (recorder == null || recorder.Ring == null) return null;
        int index = timeline.FrameIndex(sourceTime, windowFrames, recorder.FramesPerSecond);
        return recorder.FrameAt(recorder.Ring.SlotInWindow(windowFrames, index));
    }

    // ---- Çizim ----

    void OnGUI()
    {
        if (state == State.Idle) return;
        EnsureStyles();
        GUI.depth = -100; // Ayarların altında, oyunun ve HUD'un üstünde

        float scale = Screen.height / config.collectionReferenceHeight;
        Matrix4x4 old = GUI.matrix;
        GUI.matrix = Matrix4x4.Scale(new Vector3(scale, scale, 1f));
        float width = Screen.width / scale;
        float height = config.collectionReferenceHeight;
        Rect screen = new Rect(0f, 0f, width, height);

        if (state == State.Fade)
        {
            float a = config.replayFadeSeconds > 0f ? Mathf.Clamp01(stateTime / config.replayFadeSeconds) : 1f;
            UiDraw.Fill(screen, new Color(0f, 0f, 0f, a));
            GUI.matrix = old;
            return;
        }

        UiDraw.Fill(screen, Color.black);
        Rect uv = ViewRect();
        if (frame != null)
        {
            Color tint = GUI.color;
            GUI.color = new Color(1f, 0.95f, 0.85f, 1f); // Hafif eski film tonu
            GUI.DrawTextureWithTexCoords(screen, frame, uv);
            GUI.color = tint;
        }
        DrawTv(screen);
        if (state == State.Freeze) DrawArrow(screen, uv);
        DrawTags(screen);
        DrawCard(screen);

        GUI.matrix = old;
    }

    /// <summary>Görüntünün gösterilen kısmı: donmada öldürene doğru hafifçe yakınlaşır.</summary>
    Rect ViewRect()
    {
        if (state != State.Freeze) return new Rect(0f, 0f, 1f, 1f);

        float t = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(stateTime / FreezeZoomSeconds));
        float zoom = Mathf.Lerp(1f, config.replayFreezeZoom, t);
        float size = 1f / zoom;
        Vector2 target = hasFocus ? Vector2.Lerp(new Vector2(0.5f, 0.5f), focus, 0.5f) : new Vector2(0.5f, 0.5f);
        float x = Mathf.Clamp(target.x - size * 0.5f, 0f, 1f - size);
        float y = Mathf.Clamp(target.y - size * 0.5f, 0f, 1f - size);
        return new Rect(x, y, size, size);
    }

    void DrawTv(Rect screen)
    {
        // Film şeridi: üstte ve altta siyah bant, aralarında eski TV çizgileri.
        float band = screen.height * 0.07f;
        UiDraw.Fill(new Rect(0f, 0f, screen.width, band), Color.black);
        UiDraw.Fill(new Rect(0f, screen.height - band, screen.width, band), Color.black);
        float hole = band * 0.32f;
        for (float x = hole; x < screen.width; x += hole * 2.6f)
        {
            UiDraw.Fill(new Rect(x, (band - hole) * 0.5f, hole * 1.3f, hole), new Color(0.85f, 0.85f, 0.8f, 0.5f));
            UiDraw.Fill(new Rect(x, screen.height - band + (band - hole) * 0.5f, hole * 1.3f, hole), new Color(0.85f, 0.85f, 0.8f, 0.5f));
        }

        if (scanlines != null)
            GUI.DrawTextureWithTexCoords(new Rect(0f, band, screen.width, screen.height - 2 * band), scanlines,
                                         new Rect(0f, 0f, 1f, (screen.height - 2 * band) / 4f));

        // Kenar kararması (köşelere doğru).
        float edge = screen.width * 0.04f;
        for (int i = 0; i < 4; i++)
        {
            float a = 0.18f * (4 - i) / 4f;
            float inset = edge * i / 4f;
            UiDraw.Fill(new Rect(inset, band, edge / 4f, screen.height - 2 * band), new Color(0f, 0f, 0f, a));
            UiDraw.Fill(new Rect(screen.width - inset - edge / 4f, band, edge / 4f, screen.height - 2 * band), new Color(0f, 0f, 0f, a));
        }
    }

    void DrawTags(Rect screen)
    {
        float band = screen.height * 0.07f;
        bool blink = Mathf.Repeat(totalTime, 1f) < 0.65f;
        if (blink)
        {
            float dot = 26f;
            Rect light = new Rect(screen.width * 0.03f, band + 16f + (60f - dot) * 0.5f, dot, dot);
            Color before = GUI.color;
            GUI.color = config.replayTagColor;
            GUI.DrawTexture(light, disc);
            GUI.color = before;
            ShadowLabel(new Rect(light.xMax + 12f, band + 16f, 400f, 60f), Loc.T("replay.tag"), tagStyle);
        }

        if (state == State.Play && timeline.IsSlow(stateTime))
            ShadowLabel(new Rect(screen.width * 0.03f, band + 72f, 600f, 40f), Loc.T("replay.slow"), smallStyle);

        ShadowLabel(new Rect(screen.width - 520f, screen.height - band - 44f, 500f, 36f), Loc.T("replay.skip"), smallStyle,
                    TextAnchor.MiddleRight);
    }

    void DrawArrow(Rect screen, Rect uv)
    {
        if (!hasFocus) return;
        Vector2 inView = new Vector2((focus.x - uv.x) / uv.width, (focus.y - uv.y) / uv.height);
        if (inView.x < 0f || inView.x > 1f || inView.y < 0f || inView.y > 1f) return;

        float bob = Mathf.Sin(stateTime * 8f) * 6f;
        float x = inView.x * screen.width;
        float y = (1f - inView.y) * screen.height; // Görüntüde y yukarı, ekranda aşağı
        Rect box = new Rect(x - ArrowSize * 0.5f, y - ArrowSize * 1.9f + bob, ArrowSize, ArrowSize);
        Color before = GUI.color;
        GUI.color = new Color(0f, 0f, 0f, 0.8f);
        GUI.DrawTexture(new Rect(box.x + 3f, box.y + 3f, box.width, box.height), arrow);
        GUI.color = config.replayTagColor;
        GUI.DrawTexture(box, arrow);
        GUI.color = before;
    }

    void DrawCard(Rect screen)
    {
        float band = screen.height * 0.07f;
        float cardWidth = Mathf.Min(1200f, screen.width - 80f);
        float cardHeight = 150f;
        Rect card = new Rect((screen.width - cardWidth) * 0.5f, screen.height - band - cardHeight - 60f, cardWidth, cardHeight);
        UiDraw.Fill(card, config.replayCardColor);
        UiDraw.Outline(card, new Color(1f, 1f, 1f, 0.25f), 2f);

        float pad = 20f;
        float iconSize = icon != null ? cardHeight - 2 * pad : 0f;
        if (icon != null) UiDraw.DrawSprite(new Rect(card.x + pad, card.y + pad, iconSize, iconSize), icon, 1f);

        float textX = card.x + pad + (icon != null ? iconSize + pad : 0f);
        float textWidth = card.xMax - pad - textX;
        bool hasBy = !string.IsNullOrEmpty(byLine);
        Rect line = new Rect(textX, card.y + pad, textWidth, cardHeight - 2 * pad - (hasBy ? 36f : 0f));
        ShadowLabel(line, sentence, sentenceStyle);
        if (hasBy) ShadowLabel(new Rect(textX, card.yMax - pad - 34f, textWidth, 34f), byLine, smallStyle);
    }

    static void ShadowLabel(Rect rect, string text, GUIStyle style, TextAnchor? anchor = null)
    {
        TextAnchor before = style.alignment;
        if (anchor.HasValue) style.alignment = anchor.Value;
        Color color = style.normal.textColor;
        style.normal.textColor = new Color(0f, 0f, 0f, 0.8f);
        GUI.Label(new Rect(rect.x + 2f, rect.y + 2f, rect.width, rect.height), StripColor(text), style);
        style.normal.textColor = color;
        GUI.Label(rect, text, style);
        style.alignment = before;
    }

    /// <summary>Gölge için renk etiketlerini çıkarır (gölge düz siyah olsun).</summary>
    static string StripColor(string text)
    {
        if (string.IsNullOrEmpty(text) || text.IndexOf("<color", System.StringComparison.Ordinal) < 0) return text;
        return System.Text.RegularExpressions.Regex.Replace(text, "</?color[^>]*>", string.Empty);
    }

    void EnsureStyles()
    {
        if (sentenceStyle != null) return;
        Font font = GameFont.Get();
        sentenceStyle = new GUIStyle(GUI.skin.label)
        {
            font = font, fontSize = config.replayCardFontSize, alignment = TextAnchor.MiddleLeft, wordWrap = true, richText = true,
        };
        sentenceStyle.normal.textColor = Color.white;
        smallStyle = new GUIStyle(sentenceStyle) { fontSize = Mathf.Max(10, config.replayCardFontSize * 2 / 3), wordWrap = false };
        smallStyle.normal.textColor = new Color(1f, 1f, 1f, 0.8f);
        tagStyle = new GUIStyle(sentenceStyle) { fontSize = config.replayCardFontSize + 12, fontStyle = FontStyle.Bold, wordWrap = false };
        tagStyle.normal.textColor = config.replayTagColor;

        scanlines = new Texture2D(1, 4, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Repeat, filterMode = FilterMode.Point };
        scanlines.SetPixels(new[] { new Color(0f, 0f, 0f, 0.28f), Color.clear, Color.clear, new Color(1f, 1f, 1f, 0.03f) });
        scanlines.Apply();
        arrow = MakeShape(32, (x, y) => y >= Mathf.Abs(x - 15.5f) * 2f - 1f); // Aşağı bakan üçgen (doku y'si aşağıdan yukarı)
        disc = MakeShape(32, (x, y) => (x - 15.5f) * (x - 15.5f) + (y - 15.5f) * (y - 15.5f) <= 15.5f * 15.5f);
    }

    /// <summary>Beyaz bir şekil dokusu (renk çizerken GUI.color ile verilir).</summary>
    static Texture2D MakeShape(int size, System.Func<float, float, bool> inside)
    {
        var texture = new Texture2D(size, size, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp };
        var pixels = new Color[size * size];
        for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
                pixels[y * size + x] = inside(x, y) ? Color.white : Color.clear;
        texture.SetPixels(pixels);
        texture.Apply();
        return texture;
    }
}
