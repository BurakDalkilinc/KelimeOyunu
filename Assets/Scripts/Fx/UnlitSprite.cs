using UnityEngine;

/// <summary>
/// Işıktan etkilenmeyen sprite malzemesi (URP Sprite-Unlit-Default). Oynanış için okunması gereken işaretler (tehlike alanı, sığınak,
/// uyarı halkası, nişan çizgisi) ve ekran tonu bununla çizilir: gece kararması ya da renkli ışık onları hiçbir zaman örtmez.
/// Malzeme yoksa sprite olduğu gibi kalır.
/// </summary>
public static class UnlitSprite
{
    const string MaterialPath = "Materials/SpriteUnlit";

    static Material material;
    static bool loaded;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void ResetStatics()
    {
        material = null;
        loaded = false;
    }

    /// <summary>Paylaşılan ışıksız malzeme; bulunamazsa null.</summary>
    public static Material Material
    {
        get
        {
            if (!loaded)
            {
                loaded = true;
                material = Resources.Load<Material>(MaterialPath);
            }
            return material;
        }
    }

    /// <summary>Sprite'ı ışıktan bağımsız çizer.</summary>
    public static void Apply(SpriteRenderer renderer)
    {
        Material unlit = Material;
        if (renderer != null && unlit != null) renderer.sharedMaterial = unlit;
    }
}
