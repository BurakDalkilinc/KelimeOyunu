using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Kırmızı ışık yarışını ekranda gösterir: harita gizlenir, yerine stadyum zemini ve arenanın ortasında soldan sağa kiremit rengi
/// koşu pisti (kulvar çizgileri, beyaz başlangıç çizgisi, damalı bitiş çizgisi) çizilir; bitişin ötesinde dev lamba-robot
/// (yeşilde arkası dönük, sarı/kırmızıda yüzü oyunculara dönük, başının arkasında ışığın renginde parlama) durur.
/// Ekranın kenarı ışığın renginde parlar, ortada "KOŞ!" / "DUR!" yazar; ışık değişince ses çalar.
/// Kural işletmez: tek kişilikte <see cref="ThreatDirector"/> etkiden, ağda <see cref="NetThreatRenderer"/> host'un
/// fotoğrafından besler (<see cref="Show"/>). Pistin şekli ayarlardan gelir (<see cref="RaceTrack"/>).
/// </summary>
public class RedLightView : MonoBehaviour
{
    const float LineThickness = 1f;
    const float BorderPixels = 14f;
    const int LaneLines = 5;
    const int BackOrder = -6;     // Gizlenen haritanın yerinde, oyuncuların ve duvarların altında
    const int TrackOrder = -5;
    const int MarkOrder = -4;

    ArenaBounds arena;
    float robotScale = 3f;
    readonly List<SpriteRenderer> pieces = new List<SpriteRenderer>();
    SpriteRenderer background, track, startLine, line, robot, glow;
    readonly List<SpriteRenderer> lanes = new List<SpriteRenderer>();
    LightPhase phase = LightPhase.None;
    LightEmitter lampLight;
    bool visible;
    GUIStyle textStyle;
    Texture2D white;

    /// <summary>Görünümü kurar (başta gizli).</summary>
    public static RedLightView Create(Transform parent, ArenaBounds arena, GameConfig config)
    {
        var go = new GameObject("Kırmızı ışık yarışı");
        go.transform.SetParent(parent, false);
        var view = go.AddComponent<RedLightView>();
        view.arena = arena;
        if (config != null) view.robotScale = config.redLightRobotScale;
        view.Build();
        return view;
    }

    void Build()
    {
        background = Piece("Stadyum", SpriteFactory.Square(), BackOrder, new Color(0.24f, 0.46f, 0.27f));
        track = Piece("Pist", SpriteFactory.Square(), TrackOrder, new Color(0.74f, 0.32f, 0.24f));
        for (int i = 0; i < LaneLines; i++) lanes.Add(Piece("Kulvar " + (i + 1), SpriteFactory.Square(), MarkOrder, new Color(1f, 1f, 1f, 0.55f)));
        startLine = Piece("Başlangıç çizgisi", SpriteFactory.Square(), MarkOrder, Color.white);

        Sprite tile = SpriteLibrary.Get("finish_line");
        line = Piece("Bitiş çizgisi", tile != null ? tile : SpriteFactory.Square(), MarkOrder, Color.white);
        if (tile != null) line.drawMode = SpriteDrawMode.Tiled;

        glow = Piece("Lamba ışığı", SpriteFactory.Circle(), 14, Color.clear);
        lampLight = LightEmitter.AttachEvent(glow.gameObject, "red_light"); // Lamba yeşil/sarı/kırmızı yansır
        if (lampLight != null) lampLight.enabled = false;
        robot = Piece("Lamba-robot", SpriteFactory.Square(), 15, Color.white);

        white = new Texture2D(1, 1);
        white.SetPixel(0, 0, Color.white);
        white.Apply();

        SetVisible(false);
    }

    SpriteRenderer Piece(string pieceName, Sprite sprite, int order, Color color)
    {
        var go = new GameObject(pieceName);
        go.transform.SetParent(transform, false);
        var sr = go.AddComponent<SpriteRenderer>();
        sr.sprite = sprite;
        sr.sortingOrder = order;
        sr.color = color;
        pieces.Add(sr);
        return sr;
    }

    void OnDestroy()
    {
        if (visible) TerrainView.Active?.SetHidden(false);
        if (white != null) Destroy(white);
    }

    /// <summary>Yarışı gösterir; <paramref name="light"/> <see cref="LightPhase.None"/> ise gizler. Işık değişince ses çalar.</summary>
    public void Show(LightPhase light, RaceTrack raceTrack)
    {
        if (light != phase) PlayChange(light);
        phase = light;

        if (light == LightPhase.None || arena == null || raceTrack == null)
        {
            SetVisible(false);
            return;
        }
        SetVisible(true);
        Place(raceTrack);

        robot.sprite = SpriteLibrary.Get(light == LightPhase.Green ? "kirmizi_isik_back" : "kirmizi_isik") ?? SpriteFactory.Square();
        Color color = ColorOf(light);
        float pulse = 0.75f + 0.25f * Mathf.Sin(Time.time * (light == LightPhase.Yellow ? 30f : 6f));
        glow.color = new Color(color.r, color.g, color.b, 0.45f * pulse);
        if (lampLight != null) lampLight.ColorOverride = color;
    }

    void SetVisible(bool show)
    {
        if (show != visible) TerrainView.Active?.SetHidden(show); // Pist açıkken harita görünmez
        visible = show;
        foreach (SpriteRenderer piece in pieces) piece.enabled = show;
        if (lampLight != null) lampLight.enabled = show;
    }

    void Place(RaceTrack raceTrack)
    {
        Vector2 size = arena.HalfSize * 2f;
        float height = raceTrack.HalfHeight * 2f;

        Stretch(background, Vector2.zero, size);
        Stretch(track, Vector2.zero, new Vector2(size.x, height));
        for (int i = 0; i < lanes.Count; i++)
        {
            float y = -raceTrack.HalfHeight + height * (i + 1) / (lanes.Count + 1);
            Stretch(lanes[i], new Vector2(0f, y), new Vector2(size.x, 0.06f));
        }
        Stretch(startLine, new Vector2(raceTrack.StartX, 0f), new Vector2(0.25f, height));

        FinishLine finish = raceTrack.Finish;
        line.transform.position = finish.Direction * (finish.Offset + LineThickness * 0.5f);
        Vector2 lineSize = new Vector2(LineThickness, height);
        if (line.drawMode == SpriteDrawMode.Tiled) line.size = lineSize;
        else line.transform.localScale = new Vector3(lineSize.x, lineSize.y, 1f);

        // Robot bitiş çizgisiyle sağ kenar arasındaki şeridin ortasında, pistin hizasında durur.
        Vector2 robotAt = finish.Direction * ((finish.Offset + LineThickness + arena.HalfSize.x) * 0.5f);
        robot.transform.position = robotAt;
        robot.transform.localScale = Vector3.one * robotScale;
        glow.transform.position = robotAt + Vector2.up * robotScale * 0.35f;
        glow.transform.localScale = Vector3.one * robotScale * 1.2f;
    }

    static void Stretch(SpriteRenderer piece, Vector2 center, Vector2 size)
    {
        piece.transform.position = center;
        piece.transform.localScale = new Vector3(size.x, size.y, 1f);
    }

    static Color ColorOf(LightPhase light)
    {
        switch (light)
        {
            case LightPhase.Green: return new Color(0.3f, 1f, 0.4f);
            case LightPhase.Yellow: return new Color(1f, 0.85f, 0.2f);
            case LightPhase.Red: return new Color(1f, 0.2f, 0.2f);
            default: return Color.clear;
        }
    }

    static void PlayChange(LightPhase light)
    {
        switch (light)
        {
            case LightPhase.Green: GameAudio.Play(SoundId.RedLightTick, 0.8f); break;   // Tik-tak: koş
            case LightPhase.Yellow: GameAudio.Play(SoundId.RedLightTurn, 0.9f); break;  // Robot dönüyor
            case LightPhase.Red: GameAudio.Play(SoundId.RedLightScan, 0.9f); break;     // Göz tarıyor
        }
    }

    void OnGUI()
    {
        if (phase == LightPhase.None || white == null) return;

        // Ekranın kenarı ışığın renginde parlar.
        Color color = ColorOf(phase);
        float pulse = phase == LightPhase.Red ? 0.55f + 0.2f * Mathf.Sin(Time.time * 8f) : 0.4f;
        Color previous = GUI.color;
        GUI.color = new Color(color.r, color.g, color.b, pulse);
        float w = Screen.width, h = Screen.height, b = BorderPixels;
        GUI.DrawTexture(new Rect(0, 0, w, b), white);
        GUI.DrawTexture(new Rect(0, h - b, w, b), white);
        GUI.DrawTexture(new Rect(0, b, b, h - 2 * b), white);
        GUI.DrawTexture(new Rect(w - b, b, b, h - 2 * b), white);
        GUI.color = previous;

        if (textStyle == null)
            textStyle = new GUIStyle(GUI.skin.label) { font = GameFont.Get(), fontSize = 44, alignment = TextAnchor.MiddleCenter };
        textStyle.normal.textColor = color;
        string text = phase == LightPhase.Green ? Loc.T("redlight.go") : Loc.T("redlight.stop");
        GUI.Label(new Rect(0, h * 0.27f, w, 60), text, textStyle);
    }
}
