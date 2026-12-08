using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Bir ışık kaynağı isteği (yaratık, lav karosu, alev, patlama flaşı...): kendisi ışık çizmez, yalnızca "burada şu ışık yanmalı" der.
/// Gerçek <c>Light2D</c>'leri <see cref="DynamicLightPool"/> en yakın/parlak kaynaklara sınırlı sayıda dağıtır. Tanım lights.json'dan
/// gelir (<see cref="LightCatalog"/>). Flaş tanımlı ışık (<see cref="LightDefinition.seconds"/>) süresi dolunca kendini kaldırır.
/// Yalnızca görüntüdür.
/// </summary>
public class LightEmitter : MonoBehaviour
{
    static readonly List<LightEmitter> active = new List<LightEmitter>();

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void ResetStatics() => active.Clear();

    /// <summary>Şu an etkin bütün kaynaklar.</summary>
    public static IReadOnlyList<LightEmitter> Active => active;

    LightDefinition definition;
    Color baseColor = Color.white;
    float born;
    bool ownsObject;

    /// <summary>Işığın tanımı.</summary>
    public LightDefinition Definition
    {
        get => definition;
        set
        {
            definition = value;
            baseColor = value != null ? LightRules.ParseColor(value.color, Color.white) : Color.white;
        }
    }

    /// <summary>Verilirse tanımdaki rengin yerine bu renk (ör. kırmızı ışık lambası: yeşil/sarı/kırmızı).</summary>
    public Color? ColorOverride { get; set; }

    /// <summary>Yarıçap çarpanı (büyük patlama daha geniş aydınlatır).</summary>
    public float RadiusScale { get; set; } = 1f;

    /// <summary>Parlaklık çarpanı.</summary>
    public float IntensityScale { get; set; } = 1f;

    /// <summary>Her kaynağa ayrı titreme deseni.</summary>
    public float Seed { get; private set; }

    /// <summary>Kaynağın yaşı (sn; flaş sönmesi için).</summary>
    public float Age => Time.time - born;

    /// <summary>Şu anki renk.</summary>
    public Color CurrentColor => ColorOverride ?? baseColor;

    /// <summary>
    /// <paramref name="target"/>'e ışık kaynağı ekler (varsa tanımını günceller). Tanım null ise eklemez, var olanı kaldırır; null döner.
    /// </summary>
    public static LightEmitter Attach(GameObject target, LightDefinition light)
    {
        if (target == null) return null;
        var emitter = target.GetComponent<LightEmitter>();
        if (light == null)
        {
            if (emitter != null) Destroy(emitter);
            return null;
        }
        if (emitter == null) emitter = target.AddComponent<LightEmitter>();
        emitter.Definition = light;
        return emitter;
    }

    /// <summary>Kelimenin etiketlerine göre ışık (ateş yaratığı turuncu yanar...); ışıksız kelimede null.</summary>
    public static LightEmitter AttachForWord(GameObject target, WordEntry word) => Attach(target, LightCatalog.Rules.ForWord(word));

    /// <summary>Olay ışığını (lights.json "events") <paramref name="target"/>'e ekler; tanımsızsa null.</summary>
    public static LightEmitter AttachEvent(GameObject target, string eventId) => Attach(target, LightCatalog.Rules.Event(eventId));

    /// <summary>
    /// Anlık ışık flaşı (patlama, namlu alevi, büyü): tanımı olaydan gelir, süresi dolunca kendini kaldırır. Işıklar kapalıysa
    /// (Düşük ayar) hiçbir şey kurmaz.
    /// </summary>
    public static void Flash(Vector2 at, string eventId, float radiusScale = 1f)
    {
        if (DynamicLightPool.Budget <= 0) return;
        LightDefinition light = LightCatalog.Rules.Event(eventId);
        if (light == null) return;

        var go = new GameObject("Işık flaşı " + eventId);
        go.transform.position = at;
        var emitter = go.AddComponent<LightEmitter>();
        emitter.Definition = light;
        emitter.RadiusScale = Mathf.Max(0.1f, radiusScale);
        emitter.ownsObject = true;
    }

    void Awake()
    {
        born = Time.time;
        Seed = Random.value * 100f;
    }

    void OnEnable()
    {
        if (!active.Contains(this)) active.Add(this);
    }

    void OnDisable() => active.Remove(this);

    void Update()
    {
        if (!LightRules.Expired(definition, Age)) return;
        if (ownsObject) Destroy(gameObject);
        else Destroy(this);
    }
}
