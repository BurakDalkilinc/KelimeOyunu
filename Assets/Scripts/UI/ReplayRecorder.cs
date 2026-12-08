using System.Collections;
using UnityEngine;

/// <summary>
/// Ölüm tekrarı için ekran kaydı halkası: yerel oyuncu yaşarken oyunun görüntüsü düşük çözünürlükte (ekranın ~1/3'ü) ve
/// saniyede ~20 kare olarak son birkaç saniye boyunca belleğe (RenderTexture dizisi) kopyalanır. Hiçbir oyun sistemine
/// dokunmadan her şeyi (yaratık, mermi, efekt) yakalar. Tekrar oynarken (<see cref="Paused"/>) ve ayar kapalıyken kayıt yapmaz.
/// Tur kaynağının yanına <see cref="DeathMatchWatcher"/> ekler. Süreler <see cref="GameConfig"/>'te ("Ölüm tekrarı").
/// </summary>
public class ReplayRecorder : MonoBehaviour
{
    static readonly WaitForEndOfFrame EndOfFrame = new WaitForEndOfFrame();

    GameConfig config;
    TurnViewSource source;
    RenderTexture[] frames;
    Coroutine loop;
    float nextCaptureAt;
    bool wasAlive;

    /// <summary>Kayıt durduruldu mu? (Tekrar oynarken halka değişmesin.)</summary>
    public bool Paused { get; set; }

    /// <summary>Halkanın sayaçları; henüz kayıt yoksa null.</summary>
    public ReplayRing Ring { get; private set; }

    /// <summary>Saniyedeki kare sayısı.</summary>
    public int FramesPerSecond => config != null ? Mathf.Max(1, config.replayFramesPerSecond) : 20;

    /// <summary>Yuvadaki kare; yoksa null.</summary>
    public RenderTexture FrameAt(int slot) => frames != null && slot >= 0 && slot < frames.Length ? frames[slot] : null;

    void Awake()
    {
        config = GameConfigLoader.Get();
        source = GetComponent<TurnViewSource>();
    }

    void OnEnable() => loop = StartCoroutine(Record());

    void OnDisable()
    {
        if (loop != null) StopCoroutine(loop);
        loop = null;
        Release();
    }

    IEnumerator Record()
    {
        while (true)
        {
            yield return EndOfFrame;

            PlayerState local = source != null ? source.LocalPlayer : null;
            bool alive = local != null && local.IsAlive;
            if (alive && !wasAlive) Ring?.Clear(); // Yeniden doğdu ya da yeni maç: eski kareler tekrarda görünmesin
            wasAlive = alive;

            if (Paused || !alive || !SettingsService.Current.deathReplay) continue;
            if (Time.unscaledTime < nextCaptureAt) continue;

            nextCaptureAt = Time.unscaledTime + 1f / FramesPerSecond;
            Capture();
        }
    }

    void Capture()
    {
        if (Screen.width < 16 || Screen.height < 16) return;
        EnsureBuffers();

        RenderTexture full = RenderTexture.GetTemporary(Screen.width, Screen.height, 0);
        ScreenCapture.CaptureScreenshotIntoRenderTexture(full);
        int slot = Ring.Push();
        // Bazı grafik arayüzlerinde (Direct3D) ekran görüntüsü ters gelir.
        if (SystemInfo.graphicsUVStartsAtTop) Graphics.Blit(full, frames[slot], new Vector2(1f, -1f), new Vector2(0f, 1f));
        else Graphics.Blit(full, frames[slot]);
        RenderTexture.ReleaseTemporary(full);
    }

    /// <summary>Ekran boyu ya da ayarlar değiştiyse halkayı yeniden kurar.</summary>
    void EnsureBuffers()
    {
        int width = Mathf.Max(16, Mathf.RoundToInt(Screen.width * config.replayResolutionScale));
        int height = Mathf.Max(16, Mathf.RoundToInt(Screen.height * config.replayResolutionScale));
        int capacity = ReplayRing.FramesFor(config.replayBufferSeconds, FramesPerSecond);
        if (frames != null && frames.Length == capacity && frames[0] != null && frames[0].width == width && frames[0].height == height) return;

        Release();
        RenderTextureFormat format = SystemInfo.SupportsRenderTextureFormat(RenderTextureFormat.RGB565)
            ? RenderTextureFormat.RGB565 : RenderTextureFormat.ARGB32; // 16 bit: bellek yarıya iner
        frames = new RenderTexture[capacity];
        for (int i = 0; i < capacity; i++)
        {
            frames[i] = new RenderTexture(width, height, 0, format) { name = "ReplayFrame" + i, filterMode = FilterMode.Bilinear };
            frames[i].Create();
        }
        Ring = new ReplayRing(capacity);
    }

    void Release()
    {
        if (frames != null)
            foreach (RenderTexture frame in frames)
                if (frame != null) { frame.Release(); Destroy(frame); }
        frames = null;
        Ring = null;
    }
}
