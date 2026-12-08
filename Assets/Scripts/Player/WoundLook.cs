/// <summary>
/// Bir yara seviyesinin kan ayarına göre görünüşü (<see cref="WoundRules.Look"/> hesaplar, <see cref="WoundVisual"/> çizer).
/// </summary>
public struct WoundLook
{
    /// <summary>Gövdenin üstüne binen katmanlı yara resmi (Resources/Stacks); null ise yara katmanı yok.</summary>
    public string Overlay;

    /// <summary>Eşik geçilince kan sıçrar (Tam) ya da yıldız saçılır (Çizgi film); Kapalı'da ikisi de yok.</summary>
    public bool TearBurst;

    /// <summary>Yürürken arada yere kan damlar.</summary>
    public bool Drips;

    /// <summary>Yürürken arkada kan izi kalır.</summary>
    public bool Trail;

    /// <summary>Başında sinekler döner.</summary>
    public bool Flies;

    /// <summary>Sol kol sarkar (kötü yaralı; parçalanınca kol zaten kopmuştur).</summary>
    public bool HangingArm;

    /// <summary>Kopmuş kol sayısı: 0, 1 (sol) ya da 2 (iki kol); yerinde güdük kalır.</summary>
    public int SeveredArms;

    /// <summary>Güdükten nabız gibi kan fışkırır (yalnızca Tam).</summary>
    public bool Spurts;

    /// <summary>Topallama: yürürken gövdenin yana yatma açısı (derece); 0 ise topallamaz.</summary>
    public float LimpDegrees;

    /// <summary>Bekleme nefesinin katı (1 = normal).</summary>
    public float BreathScale;

    /// <summary>Karakter renginin kararma oranı (0-1; yalnızca "Kapalı" ayarında).</summary>
    public float Darken;
}
