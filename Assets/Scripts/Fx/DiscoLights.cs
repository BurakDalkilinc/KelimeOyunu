using UnityEngine;

/// <summary>
/// Ortak dansta karakterin çevresinde yerde yanıp sönen renkli disko ışıkları (yalnızca görüntü). <see cref="Active"/> açıkken
/// görünür; renkler ritimle (<see cref="GameConfig.emoteDiscoSwapSeconds"/>) yer değiştirir. Karakterin üstüne eklenir.
/// </summary>
public class DiscoLights : MonoBehaviour
{
    const int Order = Gore.StainOrder + 1; // Yerde: kan lekelerinin üstünde, karakterlerin altında
    const float LightAlpha = 0.55f;
    const float RingFraction = 0.75f;

    static readonly Color[] Palette =
    {
        new Color(1f, 0.3f, 0.45f), new Color(0.3f, 0.75f, 1f), new Color(1f, 0.9f, 0.3f),
        new Color(0.45f, 1f, 0.45f), new Color(0.85f, 0.45f, 1f), new Color(1f, 0.6f, 0.2f),
    };

    SpriteRenderer[] lights;
    float clock;
    int shift;

    /// <summary>Işıklar yansın mı (ortak dans sürüyor)?</summary>
    public bool Active { get; set; }

    /// <summary>Ritmin başladığı an (ortak dansta herkes aynı; renkler birlikte değişir).</summary>
    public float BeatOrigin { get; set; }

    public static DiscoLights Attach(GameObject target)
    {
        var lights = target.GetComponent<DiscoLights>();
        if (lights == null) lights = target.AddComponent<DiscoLights>();
        return lights;
    }

    void LateUpdate()
    {
        if (!Active)
        {
            if (lights != null && lights[0].gameObject.activeSelf) foreach (SpriteRenderer each in lights) each.gameObject.SetActive(false);
            return;
        }

        GameConfig config = GameConfigLoader.Get();
        if (lights == null || lights.Length != config.emoteDiscoLights) Build(config);

        clock = Time.time - BeatOrigin;
        int step = Mathf.FloorToInt(clock / Mathf.Max(0.05f, config.emoteDiscoSwapSeconds));
        if (step != shift) shift = step;

        float parentScale = Mathf.Max(0.01f, transform.lossyScale.x);
        float ring = config.emoteGroupDanceRadius * 0.5f * RingFraction;
        for (int i = 0; i < lights.Length; i++)
        {
            SpriteRenderer light = lights[i];
            if (!light.gameObject.activeSelf) light.gameObject.SetActive(true);
            float angle = (i / (float)lights.Length) * Mathf.PI * 2f + clock * 0.6f;
            Vector2 at = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle) * 0.6f) * ring;
            light.transform.localPosition = new Vector3(at.x / parentScale, at.y / parentScale, 0f);
            light.transform.localScale = Vector3.one * (config.emoteDiscoLightSize / parentScale);
            Color c = Palette[(i + shift) % Palette.Length];
            c.a = LightAlpha * (0.7f + 0.3f * Mathf.Abs(Mathf.Sin(clock * 6f + i)));
            light.color = c;
        }
    }

    void Build(GameConfig config)
    {
        if (lights != null) foreach (SpriteRenderer each in lights) if (each != null) Destroy(each.gameObject);
        lights = new SpriteRenderer[Mathf.Max(1, config.emoteDiscoLights)];
        for (int i = 0; i < lights.Length; i++)
        {
            var go = new GameObject("Disko ışığı " + i);
            go.transform.SetParent(transform, false);
            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = SpriteLibrary.Get("emote_disco") ?? SpriteFactory.Circle();
            sr.sortingOrder = Order;
            lights[i] = sr;
        }
    }

    void OnDisable()
    {
        if (lights != null) foreach (SpriteRenderer each in lights) if (each != null) each.gameObject.SetActive(false);
    }
}
