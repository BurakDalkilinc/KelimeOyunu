using UnityEngine;

/// <summary>
/// Karakterin üstündeki yaralar (yalnızca görüntü; can ekranda yazmaz, ne kadar yaralı olduğun buradan anlaşılır). Canı
/// <see cref="EmotePlayer.Health"/>'ten okur (oyuncu, bot ve ağ karakteri onu zaten her kare yazar; ağda can her istemciye gelir,
/// ek mesaj yok). Seviyeyi ve görünüşü <see cref="WoundRules"/> hesaplar; burada çizilir: katmanlı gövdenin üstüne yara katmanı
/// (<see cref="SpriteStack.SetOverlay"/>, yeri oyuncu kimliğinden), eşik geçilince yırtılma (ses + kan ya da yıldız), kötü
/// yaralıyken yere kan damlası, parçalanmışken kan izi, başında dönen sinekler, sarkan kol, ağır nefes; topallama ve "Kapalı"
/// ayarındaki kararma <see cref="CharacterStackVisual"/>'de uygulanır. İyileşince bir süre sargı görünür, sonra yara kapanır.
/// Hayalet temizdir. Yaratıklara eklenmez.
/// </summary>
public class WoundVisual : MonoBehaviour
{
    const float FeetOffset = 0.32f;   // Damlanın yere değdiği yer: gövde merkezinin biraz altı (birim)
    const float FlyHeadroom = 0.2f;   // Sinekler gövdenin tepesinin bu kadar üstünde döner (birim)
    const float FlySize = 0.06f;
    const float MoveEpsilon = 0.000004f;

    static readonly Color FlyColor = new Color(0.08f, 0.08f, 0.1f, 1f);

    GameConfig config;
    SpriteStack stack;
    EmotePlayer mood;
    CharacterArmsVisual arms;
    SpriteRenderer body;
    SpriteRenderer[] flies;

    WoundLevel level = WoundLevel.None;
    bool known;
    string shownOverlay;
    int shownSeed = int.MinValue;
    float bandageLeft;
    float dripClock;
    Vector3 lastPosition;
    float flyPhase;

    /// <summary>Şu anki yara seviyesi.</summary>
    public WoundLevel Level => level;

    /// <summary>Şu anki görünüş (seviye + kan ayarı).</summary>
    public WoundLook Look { get; private set; } = new WoundLook { BreathScale = 1f };

    public static WoundVisual Attach(GameObject target)
    {
        var visual = target.GetComponent<WoundVisual>();
        if (visual == null) visual = target.AddComponent<WoundVisual>();
        return visual;
    }

    /// <summary>Gövdeye bağlar (<see cref="CharacterStackVisual"/> kurulunca çağırır).</summary>
    public void Build(SpriteStack bodyStack, EmotePlayer emote, CharacterArmsVisual bodyArms)
    {
        stack = bodyStack;
        mood = emote;
        arms = bodyArms;
        body = GetComponent<SpriteRenderer>();
        config = GameConfigLoader.Get();
        lastPosition = transform.position;
    }

    /// <summary>Gövde rengi, "Kapalı" ayarında yara seviyesine göre karartılmış.</summary>
    public Color Tinted(Color color)
    {
        float darken = Look.Darken;
        if (darken <= 0f) return color;
        float keep = 1f - darken;
        return new Color(color.r * keep, color.g * keep, color.b * keep, color.a);
    }

    /// <summary>Topallamanın o anki yana yatma açısı (derece).</summary>
    public float Limp(float walkPhase, float moving)
    {
        return config == null ? 0f : WoundRules.LimpTilt(walkPhase, config.woundLimpSpeed, Look.LimpDegrees, moving);
    }

    void Update()
    {
        if (stack == null || mood == null || config == null) return;

        int health = mood.Alive ? mood.Health : 0;
        WoundLevel next = WoundRules.Level(health, config);
        BloodMode mode = SettingsService.Blood;
        WoundLook look = WoundRules.Look(next, mode, config);

        if (known && WoundRules.Worsened(level, next)) Tear(next - level, look);
        if (known && WoundRules.Healed(level, next, health)) bandageLeft = config.woundBandageSeconds;
        if (next == WoundLevel.None && health <= 0) bandageLeft = 0f; // Hayalet temiz
        level = next;
        known = true;
        Look = look;

        if (bandageLeft > 0f) bandageLeft -= Time.deltaTime;
        string overlay = look.Overlay;
        if (bandageLeft > 0f && mode != BloodMode.Off) overlay = WoundRules.BandageOverlay; // Sargı görünür, sonra kaybolur
        ShowOverlay(overlay);

        mood.BreathScale = look.BreathScale;
        if (arms != null) arms.DroopArm = look.HangingArm;

        bool visible = stack.gameObject.activeInHierarchy && (body == null || body.color.a > 0.5f);
        Vector3 moved = transform.position - lastPosition;
        lastPosition = transform.position;
        bool moving = moved.sqrMagnitude > MoveEpsilon && Time.deltaTime > 0f;
        UpdateDrips(look, visible && moving);
        UpdateFlies(look.Flies && visible);
    }

    void ShowOverlay(string name)
    {
        int seed = mood.PlayerId;
        if (name == shownOverlay && seed == shownSeed) return;
        shownOverlay = name;
        shownSeed = seed;
        Sprite[] slices = string.IsNullOrEmpty(name) ? null : StackLibrary.Get(name);
        stack.SetOverlay(slices, WoundRules.SeedAngle(seed), WoundRules.SeedFlip(seed));
    }

    /// <summary>Eşik geçildi: yırtılma sesi ve kan (ya da yıldız) sıçraması, kötüleşen seviye başına.</summary>
    void Tear(int steps, WoundLook look)
    {
        if (!string.IsNullOrEmpty(config.woundTearSound)) GameAudio.Play(config.woundTearSound, config.woundTearVolume);
        if (!look.TearBurst || stack == null || !stack.gameObject.activeInHierarchy) return;
        Gore.Splash(transform.position, config.woundTearDrops * Mathf.Max(1, steps), 0.8f); // Kan ayarına uyar (yıldız / hiç)
    }

    void UpdateDrips(WoundLook look, bool moving)
    {
        float interval = look.Trail ? config.woundTrailSeconds : look.Drips ? config.woundDripSeconds : 0f;
        if (interval <= 0f || !moving)
        {
            dripClock = Mathf.Min(dripClock, 0f);
            return;
        }
        dripClock += Time.deltaTime;
        if (dripClock < interval) return;
        dripClock -= interval;

        Vector2 feet = (Vector2)transform.position + Vector2.down * FeetOffset + Random.insideUnitCircle * 0.08f;
        if (look.Trail) BloodDrop.Spawn(feet, Vector2.zero, 0.02f, 0f, Random.Range(0.1f, 0.18f)); // Arkada kalan iz
        else BloodDrop.Spawn(feet, Random.insideUnitCircle * 0.3f, 0.35f, 0f);                     // Arada bir damla
    }

    void UpdateFlies(bool show)
    {
        int count = config.woundFlyCount;
        if (!show || count <= 0)
        {
            if (flies != null) foreach (SpriteRenderer fly in flies) fly.enabled = false;
            return;
        }
        if (flies == null || flies.Length != count) BuildFlies(count);

        flyPhase += Time.deltaTime * config.woundFlySpeed * Mathf.PI * 2f;
        float top = stack.Height + FlyHeadroom;
        int order = body != null ? body.sortingOrder + 1 : Gore.AirOrder;
        for (int i = 0; i < flies.Length; i++)
        {
            float a = flyPhase * (1f + i * 0.23f) + i * Mathf.PI * 2f / flies.Length;
            float buzz = Mathf.Sin(flyPhase * 7.3f + i * 1.7f) * 0.03f; // Vızıldarken titrer
            var offset = new Vector3(Mathf.Cos(a) * config.woundFlyRadius, top + Mathf.Sin(a * 1.6f) * 0.06f + buzz, 0f);
            Transform t = flies[i].transform;
            t.position = transform.position + offset;
            flies[i].sortingOrder = order;
            flies[i].enabled = true;
        }
    }

    void BuildFlies(int count)
    {
        if (flies != null) foreach (SpriteRenderer fly in flies) if (fly != null) Destroy(fly.gameObject);
        flies = new SpriteRenderer[count];
        for (int i = 0; i < count; i++)
        {
            var go = new GameObject("Sinek " + i);
            go.transform.SetParent(transform, false);
            go.transform.localScale = Vector3.one * FlySize / Mathf.Max(0.01f, transform.lossyScale.x);
            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = Gore.Pixel;
            sr.color = FlyColor;
            sr.enabled = false;
            flies[i] = sr;
        }
    }

    void OnDisable()
    {
        if (flies != null) foreach (SpriteRenderer fly in flies) if (fly != null) fly.enabled = false;
    }
}
