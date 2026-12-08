using UnityEditor;
using UnityEngine;

/// <summary>
/// Assets/Resources/Sprites içindeki PNG'lere piksel sanat ayarlarını otomatik uygular:
/// Sprite, 16 piksel = 1 birim, Point filtre, sıkıştırma yok, mipmap yok.
/// Yeni bir PNG eklediğinde elle ayar yapman gerekmez.
/// "_n" ekli dosyalar normal map'tir (Görsel derinlik Aşama 2a): sprite değil, doğrusal (sRGB kapalı) doku olarak alınır;
/// ana sprite'a ikincil doku olarak <see cref="NormalMapLinker"/> bağlar.
/// </summary>
public class PixelArtImporter : AssetPostprocessor
{
    const string Folder = "Assets/Resources/Sprites/";

    /// <summary>Katmanlı (sprite stacking) nesnelerin dilim şeritleri; aynı piksel ayarlarıyla alınır, dilimler kodda kesilir.</summary>
    const string StackFolder = "Assets/Resources/Stacks/";
    const float PixelsPerUnit = 16f;

    /// <summary>Bu yol piksel sanat klasörlerinden birinde mi?</summary>
    public static bool IsPixelArt(string path) => path.StartsWith(Folder) || path.StartsWith(StackFolder);

    /// <summary>Bu yol sprite'lar klasöründe mi (normal map'i sprite'a bağlanacak olanlar)?</summary>
    public static bool IsSpriteFolder(string path) => path.StartsWith(Folder);

    void OnPreprocessTexture()
    {
        if (!IsPixelArt(assetPath)) return;

        var importer = (TextureImporter)assetImporter;
        importer.filterMode = FilterMode.Point;
        importer.textureCompression = TextureImporterCompression.Uncompressed;
        importer.mipmapEnabled = false;
        importer.wrapMode = TextureWrapMode.Repeat; // Zemin/duvar karoları döşenebilsin

        if (SurfaceNormals.IsNormalMapName(System.IO.Path.GetFileNameWithoutExtension(assetPath)))
        {
            // Normal map: renk değil yön taşır; sRGB dönüşümü yönleri bozar.
            importer.textureType = TextureImporterType.Default;
            importer.sRGBTexture = false;
            importer.alphaIsTransparency = false;
            return;
        }

        importer.textureType = TextureImporterType.Sprite;
        importer.spriteImportMode = SpriteImportMode.Single;
        importer.spritePixelsPerUnit = PixelsPerUnit;
        importer.alphaIsTransparency = true;

        var settings = new TextureImporterSettings();
        importer.ReadTextureSettings(settings);
        settings.spriteMeshType = SpriteMeshType.FullRect;
        settings.spriteAlignment = (int)SpriteAlignment.Center;
        importer.SetTextureSettings(settings);
    }
}
