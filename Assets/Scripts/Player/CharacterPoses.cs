using UnityEngine;

/// <summary>
/// Bekleme ve emote pozlarının hesabı (yalnızca görüntü, düz hesap, test edilebilir): zamana göre gövdeyi zıplatır, ezer, döndürür,
/// yatırır ve kolları yerleştirir. Hareketin biçimi emote satırındaki "style"dan gelir; yeni bir emote aynı biçimlerden birini
/// kullanabilir. Kol konumları <see cref="CharacterArmsVisual"/>'ın birimlerindedir (gövde ~1,1 birim çapında).
/// </summary>
public static class CharacterPoses
{
    public const string Dance = "dance";
    public const string Robot = "robot";
    public const string Taunt = "taunt";
    public const string Wave = "wave";
    public const string Flex = "flex";
    public const string Cry = "cry";
    public const string Laugh = "laugh";
    public const string PlayDead = "play_dead";

    /// <summary>Bilinen bütün biçimler (veri doğrulaması için).</summary>
    public static readonly string[] AllStyles = { Dance, Robot, Taunt, Wave, Flex, Cry, Laugh, PlayDead };

    // Kolların duruş yerleri (birim).
    const float ArmUpLift = 0.42f;
    const float ArmOutSide = 0.46f;
    const float HeadLift = 0.46f;

    // Biçimlerin genlikleri.
    const float DanceHop = 0.16f;
    const float DanceTurn = 35f;
    const float RobotStep = 45f;
    const float TauntWiggle = 14f;
    const float LaughShake = 0.05f;
    const float PlayDeadTilt = 90f;
    const float PlayDeadFallSeconds = 0.25f;
    const float FlexSwell = 0.14f;
    const float LookTurn = 55f;
    const float PanicTurn = 70f;
    const float YawnStretch = 0.12f;
    const float SleepSquash = 0.1f;
    const float StartleHop = 0.22f;
    const float ShiverShift = 0.012f;

    /// <summary>
    /// Bekleme pozu. <paramref name="t"/> hareket başlayalı geçen süre, <paramref name="breath"/> sürekli işleyen nefes zamanı (sn),
    /// <paramref name="breathSpeed"/> nefes hızı (rad/sn), <paramref name="breathAmount"/> nefesin büyüklüğü, <paramref name="fidgetSeconds"/>
    /// sıkılma hareketinin süresi, <paramref name="beatSeconds"/> zafer dansının vuruşu.
    /// </summary>
    public static CharacterPose Idle(IdleMove move, float t, float breath, float breathSpeed, float breathAmount,
                                     float fidgetSeconds, float beatSeconds)
    {
        CharacterPose pose = CharacterPose.Neutral;
        float b = Mathf.Sin(breath * breathSpeed);
        float k = Mathf.Clamp01(t / Mathf.Max(0.1f, fidgetSeconds));
        float bell = Mathf.Sin(k * Mathf.PI); // 0 → 1 → 0

        switch (move)
        {
            case IdleMove.None:
                return pose;
            case IdleMove.Breathe:
                Breathe(ref pose, b, breathAmount);
                return pose;
            case IdleMove.LookAround:
                Breathe(ref pose, b, breathAmount);
                pose.Turn = Mathf.Sin(k * Mathf.PI * 2f) * LookTurn * bell;
                return pose;
            case IdleMove.Yawn:
                pose.Scale = new Vector2(1f - YawnStretch * 0.5f * bell, 1f + YawnStretch * bell);
                pose.Left = ArmPose.At(0f, ArmOutSide * 0.8f, ArmUpLift * bell);
                pose.Right = pose.Left;
                return pose;
            case IdleMove.TapFoot:
                Breathe(ref pose, b, breathAmount);
                pose.Lift = Mathf.Abs(Mathf.Sin(t * 12f)) * 0.03f;
                return pose;
            case IdleMove.ScratchHead:
                Breathe(ref pose, b, breathAmount);
                pose.Right = ArmPose.At(0.05f, 0.22f + Mathf.Sin(t * 30f) * 0.03f, HeadLift * bell);
                return pose;
            case IdleMove.Whistle:
                Breathe(ref pose, b, breathAmount);
                pose.Shift = Mathf.Sin(t * 4f) * 0.02f;
                pose.Tilt = Mathf.Sin(t * 4f) * 4f;
                return pose;
            case IdleMove.Sleep:
                float slow = Mathf.Sin(breath * breathSpeed * 0.5f);
                pose.Scale = new Vector2(1f + SleepSquash, 1f - SleepSquash + slow * breathAmount * 2f);
                pose.Lift = -0.06f;
                pose.Tilt = 6f + slow * 3f; // Başı yana düşer
                pose.Left = ArmPose.At(0.12f, 0.36f, -0.06f);
                pose.Right = pose.Left;
                return pose;
            case IdleMove.Startle:
                float s = Mathf.Sin(Mathf.Clamp01(t / 0.4f) * Mathf.PI);
                pose.Lift = StartleHop * s;
                pose.Scale = new Vector2(1f - 0.08f * s, 1f + 0.12f * s);
                pose.Left = ArmPose.At(0f, ArmOutSide, ArmUpLift * s);
                pose.Right = pose.Left;
                return pose;
            case IdleMove.Panic:
                pose.Turn = Mathf.Sin(t * 14f) * PanicTurn;
                pose.Shift = Mathf.Sin(t * 37f) * 0.015f;
                pose.Left = ArmPose.At(0.05f, ArmOutSide, ArmUpLift * 0.8f + Mathf.Sin(t * 20f) * 0.05f);
                pose.Right = ArmPose.At(0.05f, ArmOutSide, ArmUpLift * 0.8f - Mathf.Sin(t * 20f) * 0.05f);
                return pose;
            case IdleMove.Victory:
                return Emote(Dance, t, t, beatSeconds);
            case IdleMove.Scribble:
                Breathe(ref pose, b, breathAmount);
                pose.Right = ArmPose.At(0.34f, 0.14f + Mathf.Sin(t * 25f) * 0.04f, -0.02f + Mathf.Abs(Mathf.Sin(t * 9f)) * 0.03f);
                pose.Left = ArmPose.At(0.3f, 0.26f, -0.03f); // Kâğıdı tutar
                return pose;
        }
        return pose;
    }

    /// <summary>Canı azken terleyip titreme: verilen poza küçük bir sarsıntı ekler.</summary>
    public static CharacterPose Shiver(CharacterPose pose, float time)
    {
        pose.Shift += Mathf.Sin(time * 45f) * ShiverShift;
        return pose;
    }

    /// <summary>
    /// Emote pozu. <paramref name="t"/> emote başlayalı geçen süre, <paramref name="beat"/> dans ritminin zamanı (ortak dansta herkes
    /// aynı), <paramref name="beatSeconds"/> bir vuruşun süresi. Bilinmeyen biçimde gövde yalnızca zıplar.
    /// </summary>
    public static CharacterPose Emote(string style, float t, float beat, float beatSeconds)
    {
        CharacterPose pose = CharacterPose.Neutral;
        float b = beat / Mathf.Max(0.05f, beatSeconds); // Kaçıncı vuruş (kesirli)

        switch (style)
        {
            case Dance:
                pose.Lift = Mathf.Abs(Mathf.Sin(b * Mathf.PI)) * DanceHop;
                pose.Turn = Mathf.Sin(b * Mathf.PI * 0.5f) * DanceTurn;
                pose.Scale = new Vector2(1f + 0.06f * Mathf.Cos(b * Mathf.PI * 2f), 1f - 0.06f * Mathf.Cos(b * Mathf.PI * 2f));
                float wave = Mathf.Sin(b * Mathf.PI);
                pose.Left = ArmPose.At(0.05f, ArmOutSide, ArmUpLift * (0.6f + 0.4f * wave));
                pose.Right = ArmPose.At(0.05f, ArmOutSide, ArmUpLift * (0.6f - 0.4f * wave));
                return pose;
            case Robot:
                int step = Mathf.FloorToInt(b * 2f);
                pose.Turn = (step % 4 == 1 ? 1 : step % 4 == 3 ? -1 : 0) * RobotStep;
                bool up = step % 2 == 0;
                pose.Left = ArmPose.At(up ? 0.38f : 0.1f, 0.34f, up ? 0f : ArmUpLift);
                pose.Right = ArmPose.At(up ? 0.1f : 0.38f, 0.34f, up ? ArmUpLift : 0f);
                pose.Lift = step % 2 == 0 ? 0.02f : 0f;
                return pose;
            case Taunt:
                pose.Tilt = Mathf.Sin(t * 10f) * TauntWiggle;
                pose.Shift = Mathf.Sin(t * 10f) * 0.04f;
                pose.Left = ArmPose.At(-0.05f, 0.48f, 0.02f); // Eller belde
                pose.Right = pose.Left;
                return pose;
            case Wave:
                pose.Tilt = Mathf.Sin(t * 3f) * 4f;
                pose.Right = ArmPose.At(0.05f + Mathf.Sin(t * 14f) * 0.15f, ArmOutSide, ArmUpLift);
                return pose;
            case Flex:
                float swell = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(t / 0.35f)) * (1f + 0.25f * Mathf.Sin(t * 12f) * 0.3f);
                pose.Scale = Vector2.one * (1f + FlexSwell * swell);
                pose.Left = ArmPose.At(0.05f, ArmOutSide + 0.04f, ArmUpLift * 0.6f * swell);
                pose.Right = pose.Left;
                return pose;
            case Cry:
                float sob = Mathf.Max(0f, Mathf.Sin(t * 9f));
                pose.Scale = new Vector2(1f + 0.03f * sob, 0.95f - 0.03f * sob);
                pose.Shift = Mathf.Sin(t * 30f) * 0.01f * sob;
                pose.Left = ArmPose.At(0.26f, 0.16f, 0.26f); // Eller yüzde
                pose.Right = pose.Left;
                return pose;
            case Laugh:
                pose.Lift = Mathf.Abs(Mathf.Sin(t * 20f)) * LaughShake;
                pose.Tilt = Mathf.Sin(t * 3f) * 8f;
                pose.Scale = new Vector2(1f + 0.04f * Mathf.Sin(t * 20f), 1f - 0.04f * Mathf.Sin(t * 20f));
                pose.Left = ArmPose.At(0.18f, 0.32f, -0.02f); // Eller karında
                pose.Right = pose.Left;
                return pose;
            case PlayDead:
                float fall = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(t / PlayDeadFallSeconds));
                pose.Tilt = PlayDeadTilt * fall;
                pose.Lift = -0.08f * fall;
                pose.Scale = new Vector2(1f, 1f - 0.05f * fall);
                pose.Left = ArmPose.At(0f, ArmOutSide, 0f);
                pose.Right = pose.Left;
                return pose;
            default:
                pose.Lift = Mathf.Abs(Mathf.Sin(t * 8f)) * 0.08f;
                return pose;
        }
    }

    static void Breathe(ref CharacterPose pose, float b, float amount)
    {
        pose.Scale = new Vector2(1f + amount * 0.5f * b, 1f + amount * b);
    }
}
