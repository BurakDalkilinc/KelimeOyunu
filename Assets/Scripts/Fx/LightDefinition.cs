using System;

/// <summary>
/// lights.json'daki tek ışık tanımı. "tags" listesinde <see cref="id"/> bir etikettir (o etiketi taşıyan yaratık bu ışığı yayar),
/// "events" listesinde bir olay adıdır (patlama, namlu alevi, lav karosu...). Yeni ışık = JSON'a satır, kod değişikliği değil.
/// </summary>
[Serializable]
public class LightDefinition
{
    /// <summary>Etiket ("fire") ya da olay adı ("explosion").</summary>
    public string id;

    /// <summary>Renk, "#RRGGBB" biçiminde.</summary>
    public string color = "#FFFFFF";

    /// <summary>Işığın dış yarıçapı (birim).</summary>
    public float radius = 2f;

    /// <summary>Parlaklık (1 = normal).</summary>
    public float intensity = 1f;

    /// <summary>Rastgele titreme payı (0..1; ateş için 0,3 gibi).</summary>
    public float flicker;

    /// <summary>Nabız gibi atma sıklığı (Hz; 0 = atmaz).</summary>
    public float pulse;

    /// <summary>0'dan büyükse anlık flaştır: bu kadar saniyede söner ve kendini kaldırır.</summary>
    public float seconds;

    /// <summary>Ortam kıvılcımı: bu kaynak görünürken saniyede kaç kıvılcım yükselir (lav, alev; 0 = yok).</summary>
    public float sparks;

    /// <summary>true ise yalnızca ortam karanlıkken yanar (gece olaylarında oyuncuların çevresindeki ışık).</summary>
    public bool onlyInDark;
}
