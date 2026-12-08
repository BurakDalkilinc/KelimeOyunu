using UnityEngine;

/// <summary>
/// Karakterin ya da yaratığın altında yerde yumuşak kenarlı gölge: ışık yönüne (<see cref="AtmosphereDirector.ShadowDirection"/>)
/// göre hafifçe uzar, gece kısalıp soluklaşır. Sahibinin düz resmi gizliyse (araçta, ölü bot, hayalet saydamlığı) ona uyar; uçarken
/// çizilmez (uçuş gölgesi ayrıdır). Grafik kalitesi Düşük'te yoktur. Gölge sahibinin çocuğu değildir (ölçeğinden etkilenmesin);
/// sahibi yok olunca o da kalkar. Yalnızca görüntüdür.
/// </summary>
[DefaultExecutionOrder(10010)]
public class SoftShadow : MonoBehaviour
{
    const int Order = Gore.StainOrder + 3; // Lekelerin ve disko ışıklarının üstünde, karakterlerin altında
    const int TextureSize = 32;

    static Sprite blob;

    SpriteRenderer source;
    SpriteRenderer shadow;
    FlightVisual flight;
    GameConfig config;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void ResetStatics() => blob = null;

    /// <summary><paramref name="target"/>'in altına gölge ekler (varsa olanı döner). Boyu hedefin SpriteRenderer'ından ölçülür.</summary>
    public static SoftShadow Attach(GameObject target)
    {
        if (target == null) return null;
        var soft = target.GetComponent<SoftShadow>();
        if (soft == null) soft = target.AddComponent<SoftShadow>();
        return soft;
    }

    void Start()
    {
        source = GetComponent<SpriteRenderer>();
        config = GameConfigLoader.Get();

        var go = new GameObject("Yumuşak gölge");
        shadow = go.AddComponent<SpriteRenderer>();
        shadow.sprite = Blob();
        shadow.sortingOrder = Order;
        shadow.color = Color.clear;
        shadow.enabled = false;
    }

    void LateUpdate()
    {
        if (shadow == null || source == null || config == null) return;
        if (flight == null) flight = GetComponentInParent<FlightVisual>(); // Uçuş görüntüsü sonradan eklenir

        bool flying = flight != null && flight.Flying;
        bool show = GraphicsQualityRules.SoftShadows(SettingsService.Graphics) && source.enabled && !flying && source.sprite != null;
        if (!show)
        {
            if (shadow.enabled) shadow.enabled = false;
            return;
        }

        Bounds bounds = source.bounds;
        float darkness = AtmosphereDirector.Darkness;
        Vector2 direction = AtmosphereDirector.ShadowDirection;
        float length = config.softShadowLength * (1f - 0.5f * darkness);
        float width = Mathf.Max(0.2f, bounds.size.x * config.softShadowWidthRatio);

        Vector2 foot = new Vector2(bounds.center.x, bounds.min.y + width * 0.12f);
        Vector2 offset = direction * length * 0.5f;
        shadow.transform.position = new Vector3(foot.x + offset.x, foot.y + offset.y, 0f);
        shadow.transform.localScale = new Vector3(width + Mathf.Abs(direction.x) * length, width * 0.4f + Mathf.Abs(direction.y) * length * 0.5f, 1f);

        float alpha = config.softShadowAlpha * (1f - 0.6f * darkness) * source.color.a;
        shadow.color = new Color(0f, 0f, 0f, alpha);
        shadow.enabled = alpha > 0.01f;
    }

    void OnDisable()
    {
        if (shadow != null) shadow.enabled = false;
    }

    void OnDestroy()
    {
        if (shadow != null) Destroy(shadow.gameObject);
    }

    /// <summary>Ortası koyu, kenarı saydama yumuşakça inen 1 birimlik daire.</summary>
    static Sprite Blob()
    {
        if (blob != null) return blob;
        var texture = new Texture2D(TextureSize, TextureSize, TextureFormat.RGBA32, false)
        {
            filterMode = FilterMode.Bilinear, wrapMode = TextureWrapMode.Clamp, name = "Yumuşak gölge",
        };
        float half = TextureSize * 0.5f;
        for (int y = 0; y < TextureSize; y++)
        {
            for (int x = 0; x < TextureSize; x++)
            {
                float dx = (x + 0.5f - half) / half;
                float dy = (y + 0.5f - half) / half;
                float d = Mathf.Sqrt(dx * dx + dy * dy);
                float a = 1f - Mathf.SmoothStep(0.35f, 1f, d);
                texture.SetPixel(x, y, new Color(1f, 1f, 1f, a));
            }
        }
        texture.Apply();
        blob = Sprite.Create(texture, new Rect(0, 0, TextureSize, TextureSize), new Vector2(0.5f, 0.5f), TextureSize);
        blob.name = "Yumuşak gölge";
        return blob;
    }
}
