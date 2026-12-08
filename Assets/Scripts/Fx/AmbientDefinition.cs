using System;

/// <summary>
/// lights.json'daki ortam havası: bir haritanın (<see cref="id"/> = tema kimliği, ör. "koy") ya da büyük tehdit temasının
/// (<see cref="id"/> = words.json "fx" alanı, ör. "night") global ışığı ve renk tonu. Kelimeye değil temaya bağlıdır.
/// </summary>
[Serializable]
public class AmbientDefinition
{
    public string id;

    /// <summary>Global ışığın rengi ("#RRGGBB") ve parlaklığı (1 = gündüz).</summary>
    public string color = "#FFFFFF";
    public float intensity = 1f;

    /// <summary>Renk düzeltme: renk filtresi ("#RRGGBB"), doygunluk ve kontrast (-100..100).</summary>
    public string filter = "#FFFFFF";
    public float saturation;
    public float contrast;

    /// <summary>Vinyet şiddeti (0..1).</summary>
    public float vignette = 0.2f;

    /// <summary>Bloom çarpanı (1 = normal).</summary>
    public float bloom = 1f;

    /// <summary>Floresan titremesi: saniyede kaç kez global ışık bir an kararır (0 = yok).</summary>
    public float flicker;

    /// <summary>Etki anında global ışığın parladığı renk ("#RRGGBB") ve parlaklık artışı (0 = parlamaz).</summary>
    public string flash = "#FFFFFF";
    public float flashIntensity;
}
