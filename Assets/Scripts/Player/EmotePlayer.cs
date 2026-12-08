using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Karakterin bekleme animasyonu ve emote'larının görüntüsü (ağda ek mesaj yok, her istemci kendisi hesaplar). Hangi bekleme
/// hareketi <see cref="IdleAnimator"/>'dan, emote <see cref="Source"/>'tan (karakterin <see cref="EmoteState"/>'i) gelir; poz
/// <see cref="CharacterPoses"/>'ta hesaplanır, gövdeye ve kollara <see cref="CharacterStackVisual"/> uygular (her kare
/// <see cref="Evaluate"/>'i çağırır). Başın üstündeki nota, Zzz, ter, gözyaşı, "selam!" gibi şeyleri ve emote sesini de bu çıkarır.
/// Ortak dansı (<see cref="DanceSync"/>) bütün karakterler için karede bir kez çözer. Sahibi (oyuncu, bot, ağ karakteri) her kare
/// durumu doldurur.
/// </summary>
public class EmotePlayer : MonoBehaviour
{
    const string NoteProp = "emote_note";
    const string SleepProp = "emote_zzz";
    const string SweatProp = "emote_sweat";
    const string TearProp = "emote_tear";
    const string ScratchSound = SoundId.RecordScratch;
    const float HeadFraction = 1.05f;       // Baş üstü: karakter boyunun bu katı yukarıda
    const float TearInterval = 0.12f;
    const float TearSpeed = 1.1f;
    const float TearGravity = 5f;
    const float BubbleRise = 0.25f;
    const float PropRise = 0.45f;

    static readonly List<EmotePlayer> Everyone = new List<EmotePlayer>();
    static readonly List<EmotePlayer> dancers = new List<EmotePlayer>();
    static readonly List<Vector2> dancerPositions = new List<Vector2>();
    static readonly List<float> dancerStarts = new List<float>();
    static readonly List<int> danceGroups = new List<int>();
    static readonly List<float> danceOrigins = new List<float>();
    static int solvedFrame = -1;

    IdleAnimator idle;
    PlayDeadWatch playDeadWatch;
    GameConfig config;
    DiscoLights disco;
    int seenSequence = -1;
    int lastHealth = int.MinValue;
    float emoteStartTime;
    float breath;
    float propTimer;
    float tearTimer;
    IdleMove lastIdle = IdleMove.None;
    bool shownThisFrame;
    bool wasInGroup;
    bool hurtThisFrame;

    /// <summary>Karakterin emote durumu (tek kişilikte oyuncu durumu, ağda host'un yayınından kurulan kopya).</summary>
    public EmoteState Source { get; set; }

    /// <summary>Oyuncu kimliği: rastgelelik bundan tohumlanır, kazanan bununla bulunur.</summary>
    public int PlayerId { get; set; } = -1;

    /// <summary>Şu anki can (azalınca uyuyan irkilir; düşük can eşiğindeyse terler ve titrer).</summary>
    public int Health { get; set; } = int.MaxValue;

    /// <summary>Bekleme nefesinin katı (1 = normal; parçalanmış karakter ağır nefes alır, <see cref="WoundVisual"/>).</summary>
    public float BreathScale { get; set; } = 1f;

    /// <summary>Hayatta mı? Hayalet terlemez, yazmaz, zafer dansı yapmaz.</summary>
    public bool Alive { get; set; } = true;

    /// <summary>Yazı sırası onda (kalemle karalar).</summary>
    public bool Typing { get; set; }

    /// <summary>Araç, düşme gibi bekleme hareketini engelleyen bir şey sürüyor.</summary>
    public bool Busy { get; set; }

    /// <summary>Bu bilgisayardaki oyuncu mu (başarım olayları yalnızca onun için)?</summary>
    public bool IsLocal { get; set; }

    /// <summary>Şu anki bekleme hareketi (deneme ve menü için).</summary>
    public IdleMove CurrentIdle => idle != null ? idle.Current : IdleMove.None;

    /// <summary>Ortak dansta mı (deneme için)?</summary>
    public bool InDanceGroup { get; private set; }

    /// <summary>Dans ritminin başladığı an (ortak dansta grubun ilk başlayanı).</summary>
    public float BeatOrigin { get; private set; }

    public static EmotePlayer Attach(GameObject target)
    {
        var player = target.GetComponent<EmotePlayer>();
        if (player == null) player = target.AddComponent<EmotePlayer>();
        return player;
    }

    void OnEnable() => Everyone.Add(this);

    void OnDisable()
    {
        Everyone.Remove(this);
        if (disco != null) disco.Active = false;
    }

    void EnsureSetup()
    {
        if (config == null) config = GameConfigLoader.Get();
        if (idle == null) idle = new IdleAnimator(PlayerId >= 0 ? PlayerId : (gameObject.name.GetHashCode() & 0x7fff));
        if (playDeadWatch == null) playDeadWatch = new PlayDeadWatch(config.playDeadNearRadius, config.playDeadLeaveRadius);
        idle.Configure(config.idleBoredSeconds, config.idleSleepSeconds, config.idleFidgetSeconds,
                       config.idleFidgetGapMin, config.idleFidgetGapMax, config.idleStartleSeconds);
    }

    /// <summary>Karakter görünmüyor (araçta, kılıkta, başkasının hayaleti): emote değişiklikleri sessizce kabul edilir.</summary>
    public void Hidden()
    {
        if (Source != null) seenSequence = Source.Sequence;
        shownThisFrame = false;
        InDanceGroup = false;
        if (disco != null) disco.Active = false;
    }

    /// <summary>
    /// Bu karenin pozu. <paramref name="moving"/> karakter yürüyor mu, <paramref name="alpha"/> gövdenin saydamlığı (hayalet soluk).
    /// Gövde her kare çağırır (yalnızca görünürken).
    /// </summary>
    public CharacterPose Evaluate(bool moving, float dt, float alpha)
    {
        EnsureSetup();
        shownThisFrame = true;
        breath += dt;
        DetectHurt();
        CheckEmoteChange(alpha);
        SolveDances();

        CharacterPose pose;
        EmoteDefinition emote = Source != null ? Source.Current : null;
        if (emote != null)
        {
            float t = Source.Elapsed;
            pose = CharacterPoses.Emote(emote.style, t, Time.time - BeatOrigin, config.emoteBeatSeconds);
            EmoteEffects(emote, dt, alpha);
            idle.Tick(dt, new IdleInput { Busy = true });
        }
        else
        {
            var input = new IdleInput
            {
                Moving = moving,
                Busy = Busy,
                Typing = Typing && Alive,
                Panic = EmoteWorld.ThreatWarning && Alive,
                Won = Alive && PlayerId >= 0 && EmoteWorld.WinnerId == PlayerId,
            };
            IdleMove move = idle.Tick(dt, input);
            pose = CharacterPoses.Idle(move, idle.MoveTime, breath, config.idleBreathSpeed, config.idleBreathAmount * BreathScale,
                                       config.idleFidgetSeconds, config.emoteBeatSeconds);
            IdleEffects(move, dt, alpha);
        }

        if (Alive && Health > 0 && Health <= config.lowHealthThreshold && emote == null) // Düşük can: ter ve titreme
        {
            pose = CharacterPoses.Shiver(pose, breath);
            Every(ref propTimer, dt, config.idlePropInterval * 1.4f, () => Image(SweatProp, new Vector2(Side(0.3f), -0.15f), new Vector2(0f, -0.4f), alpha));
        }

        UpdateDisco(emote);
        WatchPlayDead(emote);
        return pose;
    }

    // ---- Emote başlangıcı ve bitişi ----

    void CheckEmoteChange(float alpha)
    {
        if (Source == null || Source.Sequence == seenSequence) return;
        seenSequence = Source.Sequence;

        EmoteDefinition emote = Source.Current;
        if (emote == null)
        {
            if (Source.LastStopScratched) PlaySound(ScratchSound);
            return;
        }

        emoteStartTime = Time.time - Source.Elapsed;
        BeatOrigin = emoteStartTime;
        propTimer = 0f;
        tearTimer = 0f;
        PlaySound(emote.sound);
        if (!string.IsNullOrEmpty(emote.prop)) Image(emote.prop, Vector2.zero, Vector2.up * PropRise, alpha, 1.4f);
        if (!string.IsNullOrEmpty(emote.bubbleKey))
            EmoteProp.Text(transform, Head(0.1f), Loc.T(emote.bubbleKey), Color.white, config.idlePropSeconds * 1.4f, Vector2.up * BubbleRise, alpha);
        if (emote.style == CharacterPoses.Taunt) FaceNearestRival();
        if (IsLocal) EmoteEvents.RaiseEmoteStarted(emote.id);
    }

    void EmoteEffects(EmoteDefinition emote, float dt, float alpha)
    {
        switch (emote.style)
        {
            case CharacterPoses.Cry: // Gözyaşı fıskiyesi: iki yana fışkırıp düşer
                Every(ref tearTimer, dt, TearInterval, () =>
                {
                    float side = Random.value < 0.5f ? -1f : 1f;
                    EmoteProp.Image(transform, Head(-0.45f) + Vector2.right * (0.18f * side), TearProp, config.idlePropSize * 0.5f,
                                    config.idlePropSeconds * 0.6f, new Vector2(TearSpeed * side, TearSpeed * 0.8f), TearGravity, alpha);
                });
                break;
            case CharacterPoses.Dance:
            case CharacterPoses.Robot:
                Every(ref propTimer, dt, config.emoteBeatSeconds * 2f, () => Image(NoteProp, new Vector2(Side(0.25f), 0f), new Vector2(Side(0.2f), PropRise), alpha));
                break;
            case CharacterPoses.Laugh:
                Every(ref propTimer, dt, config.idlePropInterval * 1.2f, () =>
                    EmoteProp.Text(transform, Head(0f) + Vector2.right * Side(0.25f), Loc.T("emote.bubble.laugh"), Color.white,
                                   config.idlePropSeconds, Vector2.up * BubbleRise, alpha));
                break;
        }
    }

    // ---- Bekleme ----

    void IdleEffects(IdleMove move, float dt, float alpha)
    {
        if (move != lastIdle)
        {
            propTimer = 0f;
            if (move == IdleMove.Startle)
                EmoteProp.Text(transform, Head(0.05f), "!", new Color(1f, 0.85f, 0.3f), config.idlePropSeconds * 0.6f, Vector2.up * BubbleRise, alpha);
            lastIdle = move;
        }

        if (move == IdleMove.Whistle)
            Every(ref propTimer, dt, config.idlePropInterval, () => Image(NoteProp, new Vector2(0.15f, 0f), new Vector2(0.2f, PropRise), alpha));
        else if (move == IdleMove.Sleep)
            Every(ref propTimer, dt, config.idlePropInterval * 1.5f, () => Image(SleepProp, new Vector2(0.2f, 0f), new Vector2(0.15f, PropRise * 0.7f), alpha));
    }

    void DetectHurt()
    {
        hurtThisFrame = lastHealth != int.MinValue && Health < lastHealth;
        if (hurtThisFrame) idle.Hurt();
        lastHealth = Health;
    }

    // ---- Ortak dans ----

    /// <summary>Karede bir kez: görünen bütün dansçıları gruplar, yakın olanların ritmini eşler.</summary>
    static void SolveDances()
    {
        if (solvedFrame == Time.frameCount) return;
        solvedFrame = Time.frameCount;

        dancers.Clear();
        dancerPositions.Clear();
        dancerStarts.Clear();
        foreach (EmotePlayer each in Everyone)
        {
            each.InDanceGroup = false;
            EmoteDefinition emote = each.Source != null ? each.Source.Current : null;
            if (emote == null || !emote.groupDance || !each.shownThisFrame) continue;
            dancers.Add(each);
            dancerPositions.Add(each.transform.position);
            dancerStarts.Add(each.emoteStartTime);
        }
        if (dancers.Count == 0) return;

        DanceSync.Solve(dancerPositions, dancerStarts, GameConfigLoader.Get().emoteGroupDanceRadius, danceGroups, danceOrigins);
        for (int i = 0; i < dancers.Count; i++)
        {
            dancers[i].InDanceGroup = danceGroups[i] >= 0;
            dancers[i].BeatOrigin = danceOrigins[i];
        }
    }

    void UpdateDisco(EmoteDefinition emote)
    {
        bool on = emote != null && InDanceGroup;
        if (on && disco == null) disco = DiscoLights.Attach(gameObject);
        if (disco != null)
        {
            disco.Active = on;
            disco.BeatOrigin = BeatOrigin;
        }
        if (on && !wasInGroup && IsLocal) EmoteEvents.RaiseGroupDance();
        wasInGroup = on;
    }

    // ---- Ölü taklidi başarımı ----

    void WatchPlayDead(EmoteDefinition emote)
    {
        if (!IsLocal) return;
        bool playingDead = Alive && emote != null && emote.style == CharacterPoses.PlayDead;
        float nearest = playingDead ? DangerVignette.NearestHarmfulDistance(transform.position) : float.MaxValue;
        if (playDeadWatch.Tick(playingDead, nearest, hurtThisFrame)) EmoteEvents.RaisePlayDeadFooled();
    }

    // ---- Yardımcılar ----

    /// <summary>Alay ederken en yakın görünen rakibe döner.</summary>
    void FaceNearestRival()
    {
        EmotePlayer best = null;
        float bestDistance = float.MaxValue;
        foreach (EmotePlayer each in Everyone)
        {
            if (each == this || !each.shownThisFrame) continue;
            float d = (each.transform.position - transform.position).sqrMagnitude;
            if (d < bestDistance) { bestDistance = d; best = each; }
        }
        if (best == null) return;
        var body = GetComponent<CharacterStackVisual>();
        if (body != null) body.Face(best.transform.position - transform.position);
    }

    /// <summary>
    /// Emote sesi: Ayarlar'da kapalıysa çalmaz; dinleyiciye (kameraya) yakın olan yüksek, uzak olan kısık duyulur.
    /// </summary>
    void PlaySound(string sound)
    {
        if (string.IsNullOrEmpty(sound) || !SettingsService.Current.emoteSounds) return;
        Camera cam = Camera.main;
        float distance = cam != null ? Vector2.Distance(cam.transform.position, transform.position) : 0f;
        float far = Mathf.InverseLerp(config.emoteSoundFullDistance, Mathf.Max(config.emoteSoundFullDistance + 0.01f, config.emoteSoundFarDistance), distance);
        GameAudio.Play(sound, config.emoteSoundVolume * Mathf.Lerp(1f, config.emoteSoundFarVolume, far), 0.05f);
    }

    void Image(string sprite, Vector2 extra, Vector2 velocity, float alpha, float sizeScale = 1f)
    {
        EmoteProp.Image(transform, Head(0f) + extra, sprite, config.idlePropSize * sizeScale, config.idlePropSeconds, velocity, 0f, alpha);
    }

    /// <summary>Başın üstü (karakter merkezine göre, birim) + <paramref name="up"/>.</summary>
    Vector2 Head(float up) => Vector2.up * (transform.lossyScale.y * HeadFraction * 0.5f + config.idlePropSize * 0.5f + up);

    float Side(float amount) => Random.value < 0.5f ? -amount : amount;

    static void Every(ref float timer, float dt, float interval, System.Action action)
    {
        timer -= dt;
        if (timer > 0f) return;
        timer = Mathf.Max(0.02f, interval);
        action();
    }
}
