using UnityEngine;

/// <summary>
/// Çözüm alanının simgesi. Bazı türlerin birkaç çizimi vardır (eşya: kanepe "furniture", masa "furniture_1",
/// sandalye "furniture_2"); hangisinin çizileceği alanın yerinden seçilir, böylece host ve istemci aynı alana aynı eşyayı çizer.
/// </summary>
public static class ZoneIcon
{
    const int MaxVariants = 8;

    /// <summary>Alanın simgesi; tür için çizim yoksa null.</summary>
    public static Sprite For(string type, Vector2 position)
    {
        if (string.IsNullOrEmpty(type)) return null;

        int variants = 1;
        while (variants < MaxVariants && SpriteLibrary.Get(type + "_" + variants) != null) variants++;
        return SpriteLibrary.Get(VariantName(type, position, variants));
    }

    /// <summary>
    /// Yerden seçilen çizim adı: 0 → "tür", k → "tür_k". Konum santimlere yuvarlanır (ağdan gelen sayı küçük kaysa da aynı sonuç).
    /// </summary>
    public static string VariantName(string type, Vector2 position, int variantCount)
    {
        if (variantCount <= 1) return type;

        // Uzamsal karma (büyük asal çarpanlar): yakın alanlar da farklı eşya alır.
        uint hash = unchecked((uint)Mathf.RoundToInt(position.x * 10f) * 73856093u ^ (uint)Mathf.RoundToInt(position.y * 10f) * 19349663u);
        hash ^= hash >> 13;
        int index = (int)(hash % (uint)variantCount);
        return index == 0 ? type : type + "_" + index;
    }
}
