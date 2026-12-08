using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Sprite'lara normal map ekler (Aşama 2 "hacim"; yalnızca grafik kalitesi Yüksek'te). Normal map'ler dosya olarak çizilmez,
/// çalışma anında piksellerden hesaplanır (<see cref="NormalMapBuilder"/>): katmanlı modelin şekli (her yaratık, karakter, araç) ya da
/// düz karonun parlaklığı. Elle çizilmiş bir normal map istenirse aynı adın "_n" eki olan dosyası kullanılır
/// (ör. <c>Resources/Stacks/akrep_n.png</c>). Her doku bir kez hesaplanır ve saklanır. Yalnızca görüntüdür.
/// </summary>
public static class SurfaceNormals
{
    /// <summary>URP 2D Sprite-Lit shader'ının normal map yuvası.</summary>
    public const string NormalProperty = "_NormalMap";
    public const string OverrideSuffix = "_n";

    static readonly Dictionary<Sprite, Sprite> litSprites = new Dictionary<Sprite, Sprite>();
    static readonly Dictionary<Texture2D, Texture2D> heightNormals = new Dictionary<Texture2D, Texture2D>();

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void ResetStatics()
    {
        litSprites.Clear();
        heightNormals.Clear();
    }

    /// <summary>Normal map'ler şu an kullanılıyor mu (grafik kalitesi Yüksek)?</summary>
    public static bool Enabled => GraphicsQualityRules.NormalMaps(SettingsService.Graphics);

    /// <summary>
    /// Düz sprite'ın normal map'li kopyası (aynı doku, aynı ad); normal map kapalıysa ya da hesaplanamazsa sprite'ın kendisi.
    /// </summary>
    public static Sprite Lit(Sprite sprite)
    {
        if (sprite == null || !Enabled) return sprite;
        if (litSprites.TryGetValue(sprite, out Sprite lit) && lit != null) return lit;

        Texture2D normal = HeightNormal(sprite.texture);
        if (normal == null) { litSprites[sprite] = sprite; return sprite; }

        Rect rect = sprite.rect;
        Vector2 pivot = new Vector2(sprite.pivot.x / Mathf.Max(1f, rect.width), sprite.pivot.y / Mathf.Max(1f, rect.height));
        lit = Sprite.Create(sprite.texture, rect, pivot, sprite.pixelsPerUnit, 0, SpriteMeshType.FullRect, sprite.border, false, Secondary(normal));
        lit.name = sprite.name;
        litSprites[sprite] = lit;
        litSprites[lit] = lit; // Zaten normal map'li olan yeniden sorulursa yeni kopya üretme
        return lit;
    }

    /// <summary>
    /// Katmanlı şeridin normal map'i: varsa elle çizilmiş <paramref name="overrideTexture"/>, yoksa şeridin şeklinden hesaplanır.
    /// Normal map kapalıysa null.
    /// </summary>
    public static Texture2D StripNormal(Texture2D sheet, int sliceSize, Texture2D overrideTexture)
    {
        if (sheet == null || !Enabled) return null;
        if (overrideTexture != null) return overrideTexture;
        Color32[] pixels = TextureReader.Read(sheet);
        if (pixels == null) return null;
        return Build(NormalMapBuilder.FromStackStrip(pixels, sheet.width, sheet.height, sliceSize), sheet, "normal (şerit)");
    }

    /// <summary>Sprite.Create için ikincil doku listesi (normal map yoksa boş).</summary>
    public static SecondarySpriteTexture[] Secondary(Texture2D normal)
    {
        if (normal == null) return System.Array.Empty<SecondarySpriteTexture>();
        return new[] { new SecondarySpriteTexture { name = NormalProperty, texture = normal } };
    }

    static Texture2D HeightNormal(Texture2D texture)
    {
        if (texture == null) return null;
        if (heightNormals.TryGetValue(texture, out Texture2D normal)) return normal;

        Color32[] pixels = TextureReader.Read(texture);
        normal = pixels != null ? Build(NormalMapBuilder.FromHeight(pixels, texture.width, texture.height), texture, "normal (kabartma)") : null;
        heightNormals[texture] = normal;
        return normal;
    }

    static Texture2D Build(Color32[] normals, Texture2D like, string label)
    {
        var texture = new Texture2D(like.width, like.height, TextureFormat.RGBA32, false, true)
        {
            filterMode = FilterMode.Point, wrapMode = like.wrapMode, name = like.name + " " + label,
        };
        texture.SetPixels32(normals);
        texture.Apply(false, true);
        return texture;
    }
}
