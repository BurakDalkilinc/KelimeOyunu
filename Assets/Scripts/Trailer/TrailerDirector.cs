#if UNITY_EDITOR
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using UnityEditor;
using UnityEngine;

/// <summary>
/// Fragman sahnesini oynatır ve kaydeder (yalnızca Unity Editor'da; <see cref="TrailerSession"/> ekler).
/// Oyun saati sabit adımla ilerler (<see cref="Fps"/>), her kare Game görünümünden JPG olarak
/// <c>Recordings/Trailer/&lt;sahne&gt;/</c> klasörüne yazılır; bu yüzden kayıt ağır olsa da görüntü takılmaz.
/// Sahnenin akışı <see cref="TrailerShots"/>'tadır; burası kamera, otomatik pilot, yazma ve kayıt araçlarını verir.
/// </summary>
[DefaultExecutionOrder(-300)] // Oyuncudan önce: otomatik pilotun bastığı tuşlar aynı karede okunur.
public class TrailerDirector : MonoBehaviour
{
    public const int Fps = 30;
    const int JpgQuality = 93;

    public MatchRunner Runner { get; private set; }
    public MatchBootstrap Bootstrap { get; private set; }
    public PlayerController Hero { get; private set; }
    public GameConfig Config { get; private set; }

    /// <summary>true ise "Sen" karakteri kendi kendine kaçar.</summary>
    public bool AutopilotOn { get; set; }

    /// <summary>true ise kamera tüm arenayı gösterir.</summary>
    public bool ForceOverview { get; set; }

    TrailerAutopilot autopilot;
    IRefugeProvider refuge;
    CameraFollow follow;
    string outDir;
    int frame;
    bool recording;

    void Awake()
    {
        Time.captureFramerate = Fps;
        Runner = FindAnyObjectByType<MatchRunner>();
        Bootstrap = FindAnyObjectByType<MatchBootstrap>();
        Hero = FindAnyObjectByType<PlayerController>();
        Config = GameConfigLoader.Get();
        if (Runner == null || Bootstrap == null || Hero == null || Runner.Turns == null)
        {
            Fail("Arena sahnesi açık değil (MatchRunner/MatchBootstrap/PlayerController yok).");
            return;
        }

        autopilot = new TrailerAutopilot(Config, 7);
        refuge = FindAnyObjectByType<ThreatDirector>();
        outDir = Path.Combine(Directory.GetCurrentDirectory(), "Recordings", "Trailer", TrailerSession.Shot);
        if (Directory.Exists(outDir)) Directory.Delete(outDir, true);
        Directory.CreateDirectory(outDir);

        Hero.State.MakeInvulnerable(); // Kamera onu izler; fragman boyunca elenmez
        // İlk zar maç Start'ında atılır: zorunlu yazan burada (Awake) ayarlanmalı. Sahne aksi demedikçe hep bir bot (yazı kutusu açılmasın).
        TrailerShotSettings settings = TrailerShots.SettingsFor(TrailerSession.Shot);
        Runner.Turns.DebugForcedWriter = settings != null && settings.HeroWritesFirst ? Hero.State : FirstBot();
        BotTypist typist = FindAnyObjectByType<BotTypist>();
        if (typist != null) typist.enabled = false; // Kelimeleri sahne seçer
    }

    IEnumerator Start()
    {
        Loc.SetLanguage(TrailerShots.Language); // Ayarlar dili sahne yüklenirken geri almış olabilir

        follow = FindAnyObjectByType<CameraFollow>();
        if (follow != null)
        {
            System.Func<bool> original = follow.OverviewWanted;
            follow.OverviewWanted = () => ForceOverview || (original != null && original());
        }

        if (Screen.width != 1920 || Screen.height != 1080)
            Debug.LogWarning($"Fragman: Game görünümü {Screen.width}x{Screen.height}; 1920x1080 olmalı.");

        yield return TrailerShots.Run(TrailerSession.Shot, this);
        Finish();
    }

    void Update()
    {
        // Deneme paneli ("F1: Deneme paneli" yazısı) fragmanda görünmesin.
        DebugPanel panel = FindAnyObjectByType<DebugPanel>();
        if (panel != null && panel.enabled) panel.enabled = false;

        if (autopilot == null || Hero == null) return;
        if (AutopilotOn && Hero.State.IsAlive && Hero.CanMove)
            autopilot.Drive(Time.deltaTime, Hero.State, Hero.transform.position, Bootstrap.Dangers as IReadOnlyList<DangerZone>, refuge);
        else
            autopilot.Release();
    }

    // ---- Sahne araçları ----

    /// <summary>Kareleri kaydetmeye başlar (sahnenin "çekim" kısmı).</summary>
    public void StartRecording()
    {
        if (recording) return;
        recording = true;
        StartCoroutine(CaptureLoop());
    }

    /// <summary>Oyun saatiyle bekler (kayıt sırasında kare sayısıyla birebir).</summary>
    public object Wait(float seconds) => new WaitForSeconds(seconds);

    /// <summary>Kelimeyi, sırayı beklemeden <paramref name="writer"/> yazmış gibi oynatır.</summary>
    public bool Play(string wordId, PlayerState writer)
    {
        WordEntry word = Runner.Words.FindById(wordId);
        if (word == null) { Debug.LogError("Fragman: kelime yok: " + wordId); return false; }
        return Runner.Turns.DebugPlay(writer, word);
    }

    /// <summary>Kameraya yakın, hayatta bir bot (kelimeyi o yazmış görünür).</summary>
    public PlayerState NearbyBot(ICollection<PlayerState> except = null)
    {
        PlayerState best = null;
        float bestDistance = float.MaxValue;
        Vector2 hero = Hero.transform.position;
        foreach (PlayerState player in Runner.Players)
        {
            if (!player.IsBot || !player.IsAlive || (except != null && except.Contains(player))) continue;
            if (!Bootstrap.TryGetPosition(player.Id, out Vector2 at)) continue;
            float distance = (at - hero).sqrMagnitude;
            if (distance < bestDistance) { bestDistance = distance; best = player; }
        }
        return best;
    }

    /// <summary>Hayattaki ilk bot.</summary>
    public PlayerState FirstBot()
    {
        foreach (PlayerState player in Runner.Players)
            if (player.IsBot && player.IsAlive) return player;
        return null;
    }

    /// <summary>
    /// Yazı kutusuna harf harf yazar ve Enter'a basar (oyuncunun klavyeden yazdığı yol: aynı ses ve efektler).
    /// Kutu açık değilse bir şey yapmaz.
    /// </summary>
    public IEnumerator Type(string text, float secondsPerLetter)
    {
        TypingBoxDisplay box = FindAnyObjectByType<TypingBoxDisplay>();
        if (box == null) { Debug.LogError("Fragman: yazı kutusu yok."); yield break; }

        MethodInfo input = typeof(TypingBoxDisplay).GetMethod("OnTextInput", BindingFlags.Instance | BindingFlags.NonPublic);
        MethodInfo submit = typeof(TypingBoxDisplay).GetMethod("Submit", BindingFlags.Instance | BindingFlags.NonPublic);
        if (input == null || submit == null) { Debug.LogError("Fragman: yazı kutusu metotları bulunamadı."); yield break; }

        foreach (char c in text)
        {
            input.Invoke(box, new object[] { c });
            yield return Wait(secondsPerLetter);
        }
        yield return Wait(secondsPerLetter * 2f);
        submit.Invoke(box, null);
    }

    /// <summary>Oyuncuyu hemen eler (hayalet olur).</summary>
    public void Eliminate(PlayerState player)
    {
        if (player != null && player.IsAlive) player.TakeDamage(999);
    }

    // ---- Kayıt ----

    IEnumerator CaptureLoop()
    {
        var endOfFrame = new WaitForEndOfFrame();
        while (recording)
        {
            yield return endOfFrame;
            if (!recording) break;
            Texture2D shot = ScreenCapture.CaptureScreenshotAsTexture();
            File.WriteAllBytes(Path.Combine(outDir, $"f{frame:00000}.jpg"), shot.EncodeToJPG(JpgQuality));
            Destroy(shot);
            frame++;
        }
    }

    void Finish()
    {
        recording = false;
        autopilot?.Release();
        SessionState.SetString(TrailerSession.StatusKey, "done:" + frame);
        Debug.Log($"Fragman: '{TrailerSession.Shot}' bitti, {frame} kare → {outDir}");
        EditorApplication.isPlaying = false;
    }

    void Fail(string message)
    {
        Debug.LogError("Fragman: " + message);
        SessionState.SetString(TrailerSession.StatusKey, "error:" + message);
        enabled = false;
        EditorApplication.isPlaying = false;
    }

    void OnDestroy()
    {
        Time.captureFramerate = 0;
    }
}
#endif
