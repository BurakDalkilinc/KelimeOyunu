using UnityEngine;

/// <summary>
/// Piksel sanattan normal map hesabı (düz C#, test edilebilir; Aşama 2 "hacim"). Işık kaynağına bakan yüzler aydınlanır, arkası gölgede kalır.
/// - Katmanlı model (sprite stacking şeridi): her dilimin kenar pikselleri dışarı (yana) bakar; üstündeki dilim aynı pikseli örtmüyorsa
///   o piksel üst yüzdür (kameraya bakar). Böylece voxel modelin gerçek şekli ışıkta görünür; elle çizim gerekmez.
/// - Düz resim (zemin, duvar karosu): parlaklık yükseklik sayılır (tahta oyukları, taş çatlakları hafif çukur görünür).
/// Aynı hesap <c>Tools/GeneratePixelArt.py</c> içinde de vardır ("_n.png" dosyalarını üretir); biri değişirse öbürü de değişmeli
/// (SurfaceDepthTests ikisini karşılaştırır). Normaller doku uzayındadır (+x sağ, +y yukarı, +z kameraya) ve RGB olarak 0..255'e kodlanır.
/// </summary>
public static class NormalMapBuilder
{
    /// <summary>Düz (kameraya bakan) normalin kodlanmış rengi.</summary>
    public static readonly Color32 Flat = new Color32(128, 128, 255, 255);

    /// <summary>Birim normali renge çevirir (n * 0,5 + 0,5).</summary>
    public static Color32 Encode(Vector3 normal)
    {
        Vector3 n = normal.sqrMagnitude > 0.000001f ? normal.normalized : Vector3.forward;
        return new Color32(ToByte(n.x), ToByte(n.y), ToByte(n.z), 255);
    }

    /// <summary>Renkten normale (test ve hata ayıklama için).</summary>
    public static Vector3 Decode(Color32 color) => new Vector3(color.r / 255f * 2f - 1f, color.g / 255f * 2f - 1f, color.b / 255f * 2f - 1f);

    static byte ToByte(float v) => (byte)Mathf.Clamp(Mathf.RoundToInt((v * 0.5f + 0.5f) * 255f), 0, 255);

    /// <summary>
    /// Yatay dilim şeridinin (soldan sağa en alttan en üste, her dilim <paramref name="sliceSize"/> kare) normal map'i. Pikseller
    /// Unity sırasındadır (satır satır, alttan üste). <paramref name="sideStrength"/> kenarların ne kadar yana döneceği,
    /// <paramref name="coveredUp"/> üstü örtülü (yan yüz) pikselin kameraya ne kadar baktığı.
    /// </summary>
    public static Color32[] FromStackStrip(Color32[] pixels, int width, int height, int sliceSize, float sideStrength = 1.4f, float coveredUp = 0.35f)
    {
        var result = Fill(new Color32[pixels.Length]); // Dilime düşmeyen artık sütunlar da düz kalır
        if (sliceSize <= 0 || height <= 0) return result;
        int count = width / sliceSize;

        for (int slice = 0; slice < count; slice++)
        {
            int ox = slice * sliceSize;
            for (int y = 0; y < height; y++)
            {
                for (int x = 0; x < sliceSize; x++)
                {
                    int index = y * width + ox + x;
                    if (index >= pixels.Length) continue;
                    if (pixels[index].a == 0) { result[index] = Flat; continue; }

                    // Sobel: dolu komşulardan uzağa bakan yön = dışarısı.
                    float gx = 0f, gy = 0f;
                    for (int dy = -1; dy <= 1; dy++)
                    {
                        for (int dx = -1; dx <= 1; dx++)
                        {
                            if (dx == 0 && dy == 0) continue;
                            float a = Solid(pixels, width, height, ox, sliceSize, x + dx, y + dy) ? 1f : 0f;
                            float weight = (dx == 0 || dy == 0) ? 2f : 1f;
                            gx -= dx * a * weight;
                            gy -= dy * a * weight;
                        }
                    }

                    bool covered = slice + 1 < count && Solid(pixels, width, height, ox + sliceSize, sliceSize, x, y);
                    float up = covered ? coveredUp : 1f;
                    var side = new Vector2(gx, gy);
                    if (side.sqrMagnitude > 0.0001f) side = side.normalized * sideStrength;
                    else if (!covered) side = Vector2.zero; // İçeride, üstü açık: düz üst yüz
                    result[index] = Encode(new Vector3(side.x, side.y, up));
                }
            }
        }
        return result;
    }

    /// <summary>
    /// Düz resmin normal map'i: parlaklık yükseklik sayılır, eğimden normal çıkar. Karo döşendiği için kenarlar karşı kenara sarar.
    /// Saydam pikseller düz kalır. <paramref name="strength"/> büyüdükçe kabartma belirginleşir.
    /// </summary>
    public static Color32[] FromHeight(Color32[] pixels, int width, int height, float strength = 1.5f)
    {
        var result = new Color32[pixels.Length];
        if (width <= 0 || height <= 0 || pixels.Length < width * height) return Fill(result);

        for (int y = 0; y < height; y++)
        {
            for (int x = 0; x < width; x++)
            {
                int index = y * width + x;
                if (pixels[index].a == 0) { result[index] = Flat; continue; }
                float left = Luminance(pixels[y * width + (x - 1 + width) % width]);
                float right = Luminance(pixels[y * width + (x + 1) % width]);
                float down = Luminance(pixels[((y - 1 + height) % height) * width + x]);
                float upper = Luminance(pixels[((y + 1) % height) * width + x]);
                result[index] = Encode(new Vector3((left - right) * strength, (down - upper) * strength, 1f));
            }
        }
        return result;
    }

    /// <summary>Algılanan parlaklık (0..1); saydam piksel 0.</summary>
    public static float Luminance(Color32 c) => c.a == 0 ? 0f : (0.299f * c.r + 0.587f * c.g + 0.114f * c.b) / 255f;

    static bool Solid(Color32[] pixels, int width, int height, int ox, int sliceSize, int x, int y)
    {
        if (x < 0 || y < 0 || x >= sliceSize || y >= height) return false;
        int index = y * width + ox + x;
        return index >= 0 && index < pixels.Length && pixels[index].a > 0;
    }

    static Color32[] Fill(Color32[] result)
    {
        for (int i = 0; i < result.Length; i++) result[i] = Flat;
        return result;
    }
}
