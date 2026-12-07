using UnityEngine;

/// <summary>
/// Karakterin başının üstünde kısa süre görünen küçük şey (yalnızca görüntü): nota, Zzz, ter damlası, gözyaşı, parıltı, "!" ya da
/// "selam!", "HAHA" gibi piksel yazı. Karakteri izler, hızıyla süzülür (gözyaşında yerçekimiyle düşer), başta "pat" diye büyür,
/// sonda söner. Karakter silinirse kendisi de silinir.
/// </summary>
public class EmoteProp : MonoBehaviour
{
    const float PopSeconds = 0.12f;
    const float PopScale = 1.35f;
    const float FadeFraction = 0.35f;
    const int Order = Gore.AirOrder + 3; // Karakterlerin ve vuruş izlerinin üstünde
    static readonly Vector2[] OutlineOffsets = { Vector2.left, Vector2.right, Vector2.up, Vector2.down };

    Transform follow;
    Vector2 offset;
    Vector2 velocity;
    float gravity;
    float age;
    float life;
    float alpha = 1f;
    float baseScale = 1f;
    SpriteRenderer sprite;
    TextMesh main;
    TextMesh[] outline;
    Color color = Color.white;

    /// <summary>
    /// <paramref name="follow"/> karakterinin <paramref name="offset"/> kadar üstünde <paramref name="spriteName"/> resmini gösterir.
    /// Resim yoksa bir şey yapmaz.
    /// </summary>
    public static EmoteProp Image(Transform follow, Vector2 offset, string spriteName, float size, float life, Vector2 velocity,
                                  float gravity = 0f, float alpha = 1f)
    {
        Sprite image = SpriteLibrary.Get(spriteName);
        if (image == null || follow == null) return null;

        EmoteProp prop = Create(follow, offset, life, velocity, gravity, alpha, "Emote resmi " + spriteName);
        prop.sprite = prop.gameObject.AddComponent<SpriteRenderer>();
        prop.sprite.sprite = image;
        prop.sprite.sortingOrder = Order;
        float width = image.rect.width / image.pixelsPerUnit;
        prop.baseScale = size / Mathf.Max(0.001f, width);
        prop.Apply();
        return prop;
    }

    /// <summary>Başın üstünde 1 piksel kenarlı piksel yazı ("selam!", "HAHA", "!").</summary>
    public static EmoteProp Text(Transform follow, Vector2 offset, string text, Color color, float life, Vector2 velocity, float alpha = 1f)
    {
        if (string.IsNullOrEmpty(text) || follow == null) return null;
        GameConfig config = GameConfigLoader.Get();

        EmoteProp prop = Create(follow, offset, life, velocity, 0f, alpha, "Emote yazısı " + text);
        prop.color = color;
        prop.outline = new TextMesh[OutlineOffsets.Length];
        for (int i = 0; i < OutlineOffsets.Length; i++)
            prop.outline[i] = prop.CreateText(text, OutlineOffsets[i] * config.damageNumberPixelSize, Order - 1, config);
        prop.main = prop.CreateText(text, Vector2.zero, Order, config);
        prop.Apply();
        return prop;
    }

    static EmoteProp Create(Transform follow, Vector2 offset, float life, Vector2 velocity, float gravity, float alpha, string name)
    {
        var go = new GameObject(name);
        var prop = go.AddComponent<EmoteProp>();
        prop.follow = follow;
        prop.offset = offset;
        prop.life = Mathf.Max(0.05f, life);
        prop.velocity = velocity;
        prop.gravity = gravity;
        prop.alpha = Mathf.Clamp01(alpha);
        return prop;
    }

    void Update()
    {
        age += Time.deltaTime;
        if (age >= life || follow == null)
        {
            Destroy(gameObject);
            return;
        }
        Apply();
    }

    void Apply()
    {
        Vector2 drift = velocity * age + Vector2.down * (0.5f * gravity * age * age);
        Vector2 at = (Vector2)(follow != null ? follow.position : transform.position) + offset + drift;
        transform.position = new Vector3(at.x, at.y, 0f);

        float pop = age < PopSeconds ? Mathf.Lerp(PopScale, 1f, age / PopSeconds) : 1f;
        transform.localScale = Vector3.one * (baseScale * pop);

        float fadeStart = life * (1f - FadeFraction);
        float a = alpha * (age <= fadeStart ? 1f : 1f - (age - fadeStart) / Mathf.Max(0.001f, life - fadeStart));
        if (sprite != null) sprite.color = new Color(1f, 1f, 1f, a);
        if (main != null)
        {
            Color c = color;
            c.a *= a;
            main.color = c;
            Color edge = GameConfigLoader.Get().nameTagOutlineColor;
            edge.a *= a;
            foreach (TextMesh each in outline) each.color = edge;
        }
    }

    TextMesh CreateText(string text, Vector2 at, int order, GameConfig config)
    {
        Font font = GameFont.Get();
        var go = new GameObject("yazı");
        go.transform.SetParent(transform, false);
        go.transform.localPosition = at;

        var mesh = go.AddComponent<TextMesh>();
        mesh.font = font;
        mesh.text = text;
        mesh.fontSize = config.damageNumberFontSize;
        mesh.characterSize = config.damageNumberPixelSize * 10f * GameFont.PixelGrid / Mathf.Max(1, config.damageNumberFontSize);
        mesh.anchor = TextAnchor.LowerCenter;
        mesh.alignment = TextAlignment.Center;

        var meshRenderer = go.GetComponent<MeshRenderer>();
        meshRenderer.sharedMaterial = DamageNumber.PixelMaterial(font);
        meshRenderer.sortingOrder = order;
        return mesh;
    }
}
