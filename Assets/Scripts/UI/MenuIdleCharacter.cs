using UnityEngine;

/// <summary>
/// Ana menüde düğmelerin yanında duran karakter (IMGUI, yalnızca görüntü): oyundaki bekleme animasyonunun aynısını yapar
/// (<see cref="IdleAnimator"/>, <see cref="CharacterPoses"/>): nefes alır, sıkılınca ıslık çalar ya da esner, uzun süre dokunulmazsa
/// uyuklar (Zzz). Üstüne tıklanınca irkilip uyanır.
/// </summary>
public class MenuIdleCharacter
{
    const string BodySprite = "char";
    const string NoteSprite = "emote_note";
    const string SleepSprite = "emote_zzz";

    readonly GameConfig config;
    readonly IdleAnimator idle = new IdleAnimator(0);
    float breath;
    float lastTime = -1f;

    public MenuIdleCharacter(GameConfig config)
    {
        this.config = config;
    }

    /// <summary><paramref name="box"/> içine (GUI koordinatı) çizer; tıklamayı da dinler. Her OnGUI olayında çağrılabilir.</summary>
    public void Draw(Rect box, float time)
    {
        float dt = lastTime < 0f ? 0f : Mathf.Clamp(time - lastTime, 0f, 0.1f);
        lastTime = time;
        breath += dt;
        idle.Configure(config.idleBoredSeconds, config.idleSleepSeconds, config.idleFidgetSeconds,
                       config.idleFidgetGapMin, config.idleFidgetGapMax, config.idleStartleSeconds);
        IdleMove move = idle.Tick(dt, default);

        Event e = Event.current;
        if (e.type == EventType.MouseDown && box.Contains(e.mousePosition)) idle.Hurt(); // Dürtüldü: irkilir

        if (e.type != EventType.Repaint) return;
        CharacterPose pose = CharacterPoses.Idle(move, idle.MoveTime, breath, config.idleBreathSpeed, config.idleBreathAmount,
                                                 config.idleFidgetSeconds, config.emoteBeatSeconds);
        float w = box.width * pose.Scale.x, h = box.height * pose.Scale.y;
        Rect body = new Rect(box.center.x - w * 0.5f + pose.Shift * box.width, box.yMax - h - pose.Lift * box.height, w, h);
        UiSprites.Draw(body, SpriteLibrary.Get(BodySprite), PlayerColors.For(0), -pose.Tilt); // GUI'de açı saat yönünde

        string prop = move == IdleMove.Whistle ? NoteSprite : move == IdleMove.Sleep ? SleepSprite : null;
        if (prop == null) return;
        float rise = (idle.MoveTime % 1f) * box.height * 0.3f;
        Rect at = new Rect(box.center.x + box.width * 0.2f, box.y - box.height * 0.2f - rise, box.width * 0.35f, box.height * 0.35f);
        UiSprites.Draw(at, SpriteLibrary.Get(prop), new Color(1f, 1f, 1f, 1f - (idle.MoveTime % 1f)));
    }
}
