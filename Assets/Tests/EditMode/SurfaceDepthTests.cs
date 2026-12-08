using System.IO;
using NUnit.Framework;
using UnityEngine;

/// <summary>Görsel derinlik Aşama 2: normal map hesabı, güneş ışığı, kaliteye göre normal map / 3/4 görünüm, 6 karelik yürüme.</summary>
public class SurfaceDepthTests
{
    static readonly Color32 Clear = new Color32(0, 0, 0, 0);
    static readonly Color32 Gray = new Color32(128, 128, 128, 255);

    GameConfig config;

    [SetUp]
    public void SetUp() => config = ScriptableObject.CreateInstance<GameConfig>();

    [TearDown]
    public void TearDown() => Object.DestroyImmediate(config);

    // --- NormalMapBuilder ---

    [Test]
    public void EncodeDecode_RoundTrips()
    {
        Vector3 n = new Vector3(0.6f, -0.3f, 0.74f).normalized;
        Vector3 back = NormalMapBuilder.Decode(NormalMapBuilder.Encode(n));
        Assert.AreEqual(n.x, back.x, 0.02f);
        Assert.AreEqual(n.y, back.y, 0.02f);
        Assert.AreEqual(n.z, back.z, 0.02f);
    }

    [Test]
    public void FlatColor_PointsAtCamera()
    {
        Vector3 n = NormalMapBuilder.Decode(NormalMapBuilder.Flat);
        Assert.Greater(n.z, 0.99f);
    }

    /// <summary>Tek dilimli şerit: 5x5 dolu kare. Ortası düz üst yüz, sol kenarı sola, sağ kenarı sağa bakar.</summary>
    [Test]
    public void StackStrip_EdgesFaceOutward_CenterFacesCamera()
    {
        const int size = 7;
        var pixels = new Color32[size * size];
        for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
                pixels[y * size + x] = (x >= 1 && x <= 5 && y >= 1 && y <= 5) ? Gray : Clear;

        Color32[] normals = NormalMapBuilder.FromStackStrip(pixels, size, size, size);

        Vector3 center = NormalMapBuilder.Decode(normals[3 * size + 3]);
        Vector3 left = NormalMapBuilder.Decode(normals[3 * size + 1]);
        Vector3 right = NormalMapBuilder.Decode(normals[3 * size + 5]);
        Vector3 top = NormalMapBuilder.Decode(normals[5 * size + 3]);

        Assert.Greater(center.z, 0.95f, "Ortası kameraya bakmalı");
        Assert.Less(left.x, -0.5f, "Sol kenar sola bakmalı");
        Assert.Greater(right.x, 0.5f, "Sağ kenar sağa bakmalı");
        Assert.Greater(top.y, 0.5f, "Üst kenar yukarı bakmalı");
        Assert.AreEqual(NormalMapBuilder.Flat, normals[0], "Saydam piksel düz kalmalı");
    }

    /// <summary>İki dolu dilim: alttakinin kenar pikseli üstü örtülü olduğu için yan yüzdür (kameraya daha az bakar).</summary>
    [Test]
    public void StackStrip_CoveredPixelIsSideFace()
    {
        const int size = 5;
        const int width = size * 2;
        var pixels = new Color32[width * size];
        for (int i = 0; i < pixels.Length; i++) pixels[i] = Gray;

        Color32[] normals = NormalMapBuilder.FromStackStrip(pixels, width, size, size);
        Vector3 covered = NormalMapBuilder.Decode(normals[2 * width + 0]);   // Alt dilimin sol kenarı
        Vector3 open = NormalMapBuilder.Decode(normals[2 * width + size]);   // En üst dilimin sol kenarı
        Assert.Less(covered.x, 0f);
        Assert.Less(covered.z, open.z, "Üstü örtülü piksel daha az kameraya bakmalı");
    }

    [Test]
    public void Height_UniformImageIsFlat_BrightSpotBulges()
    {
        const int size = 5;
        var pixels = new Color32[size * size];
        for (int i = 0; i < pixels.Length; i++) pixels[i] = Gray;

        foreach (Color32 c in NormalMapBuilder.FromHeight(pixels, size, size))
            Assert.Greater(NormalMapBuilder.Decode(c).z, 0.99f);

        pixels[2 * size + 2] = new Color32(255, 255, 255, 255);
        Color32[] bumped = NormalMapBuilder.FromHeight(pixels, size, size);
        Assert.Less(NormalMapBuilder.Decode(bumped[2 * size + 1]).x, -0.1f, "Parlak noktanın solu sola eğilmeli");
        Assert.Greater(NormalMapBuilder.Decode(bumped[2 * size + 3]).x, 0.1f, "Parlak noktanın sağı sağa eğilmeli");
    }

    [Test]
    public void Height_WrapsAroundForTiling()
    {
        const int size = 4;
        var pixels = new Color32[size * size];
        for (int i = 0; i < pixels.Length; i++) pixels[i] = Gray;
        pixels[1 * size + 0] = new Color32(255, 255, 255, 255); // Sol kenarda parlak piksel
        Color32[] normals = NormalMapBuilder.FromHeight(pixels, size, size);
        Assert.Less(NormalMapBuilder.Decode(normals[1 * size + size - 1]).x, -0.1f, "Sağ kenar, karşı kenardaki tepeden uzağa eğilmeli");
    }

    [Test]
    public void BadInput_ReturnsFlat()
    {
        var pixels = new Color32[4];
        foreach (Color32 c in NormalMapBuilder.FromStackStrip(pixels, 2, 2, 0)) Assert.AreEqual(NormalMapBuilder.Flat, c);
        foreach (Color32 c in NormalMapBuilder.FromHeight(pixels, 0, 0)) Assert.AreEqual(NormalMapBuilder.Flat, c);
    }

    // --- SunMath ---

    [Test]
    public void Sun_SitsOppositeShadows()
    {
        Vector2 offset = SunMath.Offset(new Vector2(0.8f, -0.6f), 10f);
        Assert.AreEqual(10f, offset.magnitude, 0.001f);
        Assert.Less(offset.x, 0f);
        Assert.Greater(offset.y, 0f);
        Assert.AreEqual(Vector2.up * 5f, SunMath.Offset(Vector2.zero, 5f));
    }

    [Test]
    public void Sun_FlatGroundKeepsBrightness()
    {
        float intensity = SunMath.IntensityForFlat(0.4f, 18f, 12f);
        Assert.AreEqual(0.4f, intensity * SunMath.FlatFactor(18f, 12f), 0.0001f);
        Assert.Greater(intensity, 0.4f);
        Assert.AreEqual(1f, SunMath.FlatFactor(0f, 5f), 0.0001f);
    }

    [Test]
    public void Sun_LightsTheFacingSide()
    {
        Vector2 shadow = new Vector2(1f, 0f); // Gölge sağa, güneş solda
        float toward = SunMath.Facing(Vector3.left, shadow, 18f, 12f);
        float away = SunMath.Facing(Vector3.right, shadow, 18f, 12f);
        Assert.Greater(toward, 0.5f);
        Assert.AreEqual(0f, away, 0.0001f);
    }

    // --- Kalite ---

    [Test]
    public void NormalMaps_OnMediumAndHigh_OffOnLow()
    {
        Assert.IsFalse(GraphicsQualityRules.NormalMaps(GraphicsQuality.Low));
        Assert.IsTrue(GraphicsQualityRules.NormalMaps(GraphicsQuality.Medium));
        Assert.IsTrue(GraphicsQualityRules.NormalMaps(GraphicsQuality.High));
    }

    [Test]
    public void SunShare_KeepsShadowSideReadable()
    {
        Assert.AreEqual(0.3f, SunMath.Share(0.3f, 0.65f), 0.0001f, "Sınırın altındaki pay değişmez");
        Assert.AreEqual(0.35f, SunMath.Share(0.6f, 0.65f), 0.0001f, "Gölgedeki yüz en az %65 aydınlık kalır");
        Assert.AreEqual(0f, SunMath.Share(0.4f, 1f), 0.0001f, "Alt sınır 1 = güneş yok, düz görünüm");
        Assert.AreEqual(0f, SunMath.Share(-1f, 0.5f), 0.0001f);
        config.sunShare = 0.8f;
        Assert.GreaterOrEqual(1f - SunMath.Share(config.sunShare, config.normalMapMinBrightness), config.normalMapMinBrightness - 0.0001f);
    }

    // --- Üretilmiş "_n" dosyaları ---

    [Test]
    public void NormalMapNames()
    {
        Assert.IsTrue(SurfaceNormals.IsNormalMapName("akrep_n"));
        Assert.IsFalse(SurfaceNormals.IsNormalMapName("akrep"));
        Assert.IsFalse(SurfaceNormals.IsNormalMapName("_n"));
        Assert.IsFalse(SurfaceNormals.IsNormalMapName(null));
        Assert.AreEqual("akrep", SurfaceNormals.MainNameOf("akrep_n"));
        Assert.AreEqual("akrep_b", SurfaceNormals.MainNameOf("akrep_b"));
    }

    static string ResourcesFolder(string name) => Path.Combine(Application.dataPath, "Resources", name);

    static Texture2D LoadPng(string path)
    {
        var texture = new Texture2D(2, 2, TextureFormat.RGBA32, false, true);
        texture.LoadImage(File.ReadAllBytes(path));
        return texture;
    }

    /// <summary>Her sprite'ın ve katmanlı şeridin aynı boyda "_n" normal map'i var (Tools/GeneratePixelArt.py --normals).</summary>
    [Test]
    public void EveryDrawingHasSameSizeNormalMap()
    {
        foreach (string folder in new[] { ResourcesFolder("Sprites"), ResourcesFolder("Stacks") })
        {
            foreach (string path in Directory.GetFiles(folder, "*.png"))
            {
                string name = Path.GetFileNameWithoutExtension(path);
                if (SurfaceNormals.IsNormalMapName(name)) continue;
                string normalPath = Path.Combine(folder, name + SurfaceNormals.OverrideSuffix + ".png");
                Assert.IsTrue(File.Exists(normalPath), name + " için normal map yok: python Tools/GeneratePixelArt.py --normals");
                Texture2D main = LoadPng(path), normal = LoadPng(normalPath);
                Assert.AreEqual(main.width, normal.width, name);
                Assert.AreEqual(main.height, normal.height, name);
                Object.DestroyImmediate(main);
                Object.DestroyImmediate(normal);
            }
        }
    }

    /// <summary>Üretici (Python) ve oyun içi hesap (NormalMapBuilder) aynı sonucu verir: biri değişip öbürü unutulmasın.</summary>
    [TestCase("Stacks", "aslan", true)]
    [TestCase("Stacks", "araba", true)]
    [TestCase("Stacks", "char", true)]
    [TestCase("Sprites", "aslan", false)]
    [TestCase("Sprites", "t_adobe", false)]
    public void GeneratedNormalMap_MatchesBuilder(string folder, string name, bool strip)
    {
        string path = Path.Combine(ResourcesFolder(folder), name + ".png");
        if (!File.Exists(path)) Assert.Ignore(path + " yok");
        Texture2D main = LoadPng(path);
        Texture2D file = LoadPng(Path.Combine(ResourcesFolder(folder), name + SurfaceNormals.OverrideSuffix + ".png"));
        Color32[] pixels = main.GetPixels32();
        Color32[] expected = strip
            ? NormalMapBuilder.FromStackStrip(pixels, main.width, main.height, main.height)
            : NormalMapBuilder.FromHeight(pixels, main.width, main.height);
        Color32[] actual = file.GetPixels32();
        Assert.AreEqual(expected.Length, actual.Length);
        for (int i = 0; i < expected.Length; i++)
        {
            Assert.LessOrEqual(Mathf.Abs(expected[i].r - actual[i].r), 2, name + " piksel " + i);
            Assert.LessOrEqual(Mathf.Abs(expected[i].g - actual[i].g), 2, name + " piksel " + i);
            Assert.LessOrEqual(Mathf.Abs(expected[i].b - actual[i].b), 2, name + " piksel " + i);
        }
        Object.DestroyImmediate(main);
        Object.DestroyImmediate(file);
    }

    [Test]
    public void StackTilt_OffOnLow_ClampedOtherwise()
    {
        config.stackTiltLayerScale = 1.35f;
        Assert.AreEqual(1f, GraphicsQualityRules.StackTilt(GraphicsQuality.Low, config), 0.0001f);
        Assert.AreEqual(1.35f, GraphicsQualityRules.StackTilt(GraphicsQuality.Medium, config), 0.0001f);
        Assert.AreEqual(1.35f, GraphicsQualityRules.StackTilt(GraphicsQuality.High, config), 0.0001f);
        config.stackTiltLayerScale = 0.5f;
        Assert.AreEqual(1f, GraphicsQualityRules.StackTilt(GraphicsQuality.High, config), 0.0001f);
    }

    // --- Yürüme kareleri ---

    [Test]
    public void WalkCycle_HasSixFramesInOrder()
    {
        Sprite[] frames = SpriteLibrary.GetFrames("aslan");
        Assert.AreEqual(6, frames.Length);
        Assert.AreEqual(SpriteLibrary.Get("aslan"), frames[0]);
        Assert.AreEqual(SpriteLibrary.Get("aslan_c"), frames[1]);
        Assert.AreEqual(SpriteLibrary.Get("aslan_d"), frames[2]);
        Assert.AreEqual(SpriteLibrary.Get("aslan_b"), frames[3]);
        Assert.AreEqual(SpriteLibrary.Get("aslan_e"), frames[4]);
        Assert.AreEqual(SpriteLibrary.Get("aslan_f"), frames[5]);
    }

    [Test]
    public void WalkCycle_EveryCreatureWithSecondFrameHasAllExtraFrames()
    {
        foreach (Sprite attack in Resources.LoadAll<Sprite>("Sprites"))
        {
            if (!attack.name.EndsWith(SpriteLibrary.AttackSuffix)) continue;
            string baseName = attack.name.Substring(0, attack.name.Length - SpriteLibrary.AttackSuffix.Length);
            if (SpriteLibrary.Get(baseName + "_b") == null) continue;
            foreach (string suffix in SpriteLibrary.WalkSuffixes)
                Assert.IsNotNull(SpriteLibrary.Get(baseName + suffix), baseName + suffix + " eksik");
        }
    }
}
