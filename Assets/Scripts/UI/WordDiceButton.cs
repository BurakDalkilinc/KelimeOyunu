using System;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Kelime zarı: yazı kutusunun sağındaki ayrı zar (sıra zarlarından farklı). Sıra sendeyken tıklayınca kısa döner ve
/// kutuya bu maçta kullanılmamış rastgele bir kelime harf harf yazılır; o kadar. Kelimeyi oyuncu gönderir, değiştirir ya da siler.
/// İstediğin kadar atabilirsin; süre harcamaz, ceza yok. Seçim istemcide yapılır (<see cref="WordDicePicker"/>),
/// host gönderilen kelimeyi her zamanki gibi doğrular. IMGUI ile kodla çizilir; <see cref="TypingBoxDisplay"/> ekler.
/// </summary>
public class WordDiceButton : MonoBehaviour
{
    GameConfig config;
    TurnViewSource runner;
    TypingBoxView view;
    TypingBoxDisplay display;

    readonly System.Random random = new System.Random(Environment.TickCount);
    readonly HashSet<string> usedIds = new HashSet<string>();
    float rollingUntil = -1f;
    float rolledAt = -1000f;
    int face = 1;
    bool hover;

    public void Bind(GameConfig gameConfig, TurnViewSource source, TypingBoxView boxView, TypingBoxDisplay boxDisplay)
    {
        config = gameConfig;
        runner = source;
        view = boxView;
        display = boxDisplay;
    }

    bool Ready => config != null && runner != null && view != null && display != null;

    /// <summary>Zar şu an tıklanabilir mi (kutu açık, ayarlar/defter kapalı)?</summary>
    bool Clickable => Ready && display.IsOpen && !UiInputBlock.IsBlocked && view.LastBoxRect.width > 0f;

    void Update()
    {
        if (!Ready) return;
        if (!display.IsOpen) rollingUntil = -1f; // Sıra bitti: yarım atış iptal

        if (rollingUntil > 0f && Time.unscaledTime >= rollingUntil)
        {
            rollingUntil = -1f;
            rolledAt = Time.unscaledTime;
            Land();
        }
    }

    /// <summary>Zar durdu: kelimeyi seçip kutuya yazdırır.</summary>
    void Land()
    {
        usedIds.Clear();
        foreach (WordEntry used in runner.UsedWords)
            if (used != null) usedIds.Add(used.id);

        WordEntry word = WordDicePicker.Pick(runner.AllWords, usedIds.Contains, config.wordDiceIncludeGlobal, random, display.DiceWord);
        if (word == null) return;

        face = random.Next(6) + 1;
        GameAudio.Play(SoundId.DiceLand);
        display.FillFromDice(word);
    }

    void Roll()
    {
        if (rollingUntil > 0f) return; // Zaten dönüyor
        rollingUntil = Time.unscaledTime + config.wordDiceRollSeconds;
        GameAudio.Play(SoundId.DiceRoll);
        if (config.wordDiceRollSeconds <= 0f) Update();
    }

    /// <summary>Zarın ekrandaki yeri: kutunun sağ kenarının yanında, dikeyde ortalı.</summary>
    Rect DieRect()
    {
        Rect box = view.LastBoxRect;
        float u = view.LastUnit;
        float d = config.wordDiceSizePixels * u;
        return new Rect(box.xMax + config.wordDiceGapPixels * u, box.center.y - d * 0.5f, d, d);
    }

    void OnGUI()
    {
        if (!Clickable) { hover = false; return; }
        GUI.depth = 5;

        Rect r = DieRect();
        Event e = Event.current;
        if (e.type == EventType.MouseMove || e.type == EventType.Repaint) hover = r.Contains(e.mousePosition);

        if (e.type == EventType.MouseDown && e.button == 0 && r.Contains(e.mousePosition))
        {
            Roll();
            e.Use();
            return;
        }

        if (e.type != EventType.Repaint) return;
        Draw(r, Time.unscaledTime);
    }

    void Draw(Rect r, float now)
    {
        bool rolling = rollingUntil > 0f;
        float angle = 0f;
        Sprite sprite;
        if (rolling)
        {
            float fps = Mathf.Max(1f, config.typeBoxDieRollFps);
            sprite = UiSprites.FrameAt("ui_die_roll", now, 1f / fps, true);
            if (sprite == null) sprite = DieFaces.SpriteFor(Mathf.FloorToInt(now * fps) % 6 + 1, config.uiDiceColor, config.uiDicePipColor);
            angle = Mathf.Sin(now * 22f) * 25f;
            r.y -= Mathf.Abs(Mathf.Sin(now * 14f)) * 3f * view.LastUnit; // Zıplayarak döner
        }
        else
        {
            sprite = DieFaces.SpriteFor(face, config.uiDiceColor, config.uiDicePipColor);
            float bump = UiTween.Bump(now - rolledAt, config.typeBoxDieLandSeconds, config.typeBoxDieLandBump);
            float grow = hover ? 1.12f : 1f;
            r = UiDraw.Shrink(r, bump * grow); // Shrink 1'den büyük katta büyütür
            angle = hover ? Mathf.Sin(now * 6f) * 6f : 0f;
        }

        UiSprites.Draw(r, sprite, Color.white, angle);
    }
}
