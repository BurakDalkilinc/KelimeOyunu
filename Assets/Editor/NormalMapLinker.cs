using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;

/// <summary>
/// Görsel derinlik Aşama 2a: <c>Resources/Sprites/&lt;ad&gt;_n.png</c> normal map'ini <c>&lt;ad&gt;.png</c> sprite'ının ikincil dokusu
/// (<c>_NormalMap</c>) olarak otomatik bağlar. Normal map ya da sprite içe aktarıldığında çalışır; elle ayar gerekmez.
/// Katmanlı şeritlerin (<c>Resources/Stacks</c>) "_n" eşleri kodda bağlanır (<see cref="StackLibrary"/>), burada değil.
/// </summary>
public class NormalMapLinker : AssetPostprocessor
{
    static void OnPostprocessAllAssets(string[] imported, string[] deleted, string[] moved, string[] movedFrom)
    {
        var mains = new HashSet<string>();
        foreach (string path in imported)
        {
            if (!PixelArtImporter.IsSpriteFolder(path) || !path.EndsWith(".png")) continue;
            string name = Path.GetFileNameWithoutExtension(path);
            string folder = Path.GetDirectoryName(path).Replace('\\', '/') + "/";
            mains.Add(SurfaceNormals.IsNormalMapName(name)
                ? folder + SurfaceNormals.MainNameOf(name) + ".png"
                : path);
        }
        foreach (string main in mains) Link(main);
    }

    /// <summary>Sprite'a "_n" eşini bağlar (zaten bağlıysa ya da eşi yoksa dokunmaz).</summary>
    static void Link(string mainPath)
    {
        string normalPath = mainPath.Substring(0, mainPath.Length - 4) + SurfaceNormals.OverrideSuffix + ".png";
        if (!File.Exists(mainPath) || !File.Exists(normalPath)) return;
        var importer = AssetImporter.GetAtPath(mainPath) as TextureImporter;
        var normal = AssetDatabase.LoadAssetAtPath<Texture2D>(normalPath);
        if (importer == null || normal == null) return;

        SecondarySpriteTexture[] current = importer.secondarySpriteTextures;
        if (current != null)
            foreach (SecondarySpriteTexture entry in current)
                if (entry.name == SurfaceNormals.NormalProperty && entry.texture == normal) return;

        var list = new List<SecondarySpriteTexture>();
        if (current != null)
            foreach (SecondarySpriteTexture entry in current)
                if (entry.name != SurfaceNormals.NormalProperty) list.Add(entry);
        list.Add(new SecondarySpriteTexture { name = SurfaceNormals.NormalProperty, texture = normal });
        importer.secondarySpriteTextures = list.ToArray();
        importer.SaveAndReimport();
    }
}
