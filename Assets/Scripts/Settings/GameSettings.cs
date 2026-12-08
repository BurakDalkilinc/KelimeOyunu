using System;
using UnityEngine;

/// <summary>
/// Oyuncunun kendi bilgisayarındaki tercihleri (ses düzeyleri, ekran, isim etiketleri, dil). Düz veri; JSON'a aynen yazılır.
/// Maç kurallarını değiştirmez, sunucuya gitmez. Varsayılan değerler aşağıdaki alanlardadır (ilk açılış).
/// </summary>
[Serializable]
public class GameSettings
{
    public const int CurrentVersion = 1;
    public const string DefaultLanguage = Language.Turkish;

    /// <summary>
    /// Kayıt biçiminin sürümü. Yeni nesnede 0'dır, kaydederken <see cref="Clamp"/> yazar; böylece sürümsüz bir JSON
    /// (başka bir dosya) okunursa tanınır ve varsayılanlara dönülür.
    /// </summary>
    public int version;

    [Range(0f, 1f)] public float masterVolume = 0.8f;
    [Range(0f, 1f)] public float musicVolume = 0.7f;
    [Range(0f, 1f)] public float sfxVolume = 0.8f;

    public bool fullscreen = true;

    /// <summary>Çözünürlük genişliği/yüksekliği; 0 ise ekranın kendi çözünürlüğü.</summary>
    public int resolutionWidth;
    public int resolutionHeight;

    public bool vSync = true;
    public bool showNameTags = true;

    /// <summary>Ekran sarsıntısı (kamera titremesi ve itmesi) açık mı? Kapalıyken ekran parlamaları da yumuşar (erişilebilirlik).</summary>
    public bool screenShake = true;

    /// <summary>Ekran sarsıntısının şiddeti (0..1).</summary>
    [Range(0f, 1f)] public float screenShakeStrength = 1f;

    /// <summary>
    /// Fareyle nişan: açıkken silahı olan karakter fareye döner, sol tık ateş eder, Boşluk her zaman itiştir. Kapalıyken (yalnızca
    /// klavye) Boşluk baktığın yöne ateş eder.
    /// </summary>
    public bool mouseAim = true;

    /// <summary>Emote sesleri (dans müziği, "na na na", gülme...) açık mı?</summary>
    public bool emoteSounds = true;

    /// <summary>Emote çarkını açan tuşun adı (Input System <c>Key</c> adı, ör. "T"). Tanınmıyorsa T.</summary>
    public string emoteWheelKey = DefaultEmoteWheelKey;

    public const string DefaultEmoteWheelKey = "T";

    /// <summary>Elenince son saniyelerin ağır çekim tekrarı ve ölüm kartı gösterilsin mi? (Kapalıyken ekran kaydı da yapılmaz.)</summary>
    public bool deathReplay = true;

    /// <summary>Sağ üstteki ölüm bildirimleri (kim kimi neyle eledi) gösterilsin mi?</summary>
    public bool killFeed = true;

    /// <summary>"Kan ve yaralar" (<see cref="BloodMode"/>: 0 Tam, 1 Çizgi film, 2 Kapalı). Yayıncılar için kısılabilir.</summary>
    public int bloodMode = (int)BloodMode.Full;

    /// <summary>
    /// Grafik kalitesi (<see cref="GraphicsQuality"/>: 0 Düşük, 1 Orta, 2 Yüksek). -1 = henüz seçilmedi: ilk açılışta ekran kartına göre
    /// otomatik seçilir (<see cref="GraphicsQualityRules.AutoPick"/>).
    /// </summary>
    public int graphicsQuality = GraphicsQualityRules.Unset;

    /// <summary>Parlama (bloom) açık mı? Yalnızca Yüksek kalitede etkilidir.</summary>
    public bool bloom = true;

    /// <summary>Dil kodu: "tr" ya da "en" (bkz. <see cref="Language"/>). İlk açılışta sistem dilinden seçilir.</summary>
    public string language = DefaultLanguage;

    /// <summary>Değerleri geçerli aralığa çeker: ses düzeyleri 0..1, çözünürlük negatif olamaz, dil boş ya da tanınmıyorsa Türkçe.</summary>
    public void Clamp()
    {
        masterVolume = ClampVolume(masterVolume);
        musicVolume = ClampVolume(musicVolume);
        sfxVolume = ClampVolume(sfxVolume);
        if (resolutionWidth <= 0 || resolutionHeight <= 0) { resolutionWidth = 0; resolutionHeight = 0; }
        language = Language.Normalize(language) ?? DefaultLanguage;
        screenShakeStrength = ClampVolume(screenShakeStrength);
        if (!EmoteInput.IsValidWheelKey(emoteWheelKey)) emoteWheelKey = DefaultEmoteWheelKey;
        bloodMode = (int)WoundRules.ModeFrom(bloodMode);
        if (graphicsQuality < GraphicsQualityRules.Unset || graphicsQuality > (int)GraphicsQuality.High) graphicsQuality = GraphicsQualityRules.Unset;
        version = CurrentVersion;
    }

    /// <summary>Ses düzeyini 0..1 aralığına çeker; sayı değilse (NaN) 0.</summary>
    public static float ClampVolume(float value)
    {
        if (float.IsNaN(value)) return 0f;
        return Mathf.Clamp01(value);
    }

    /// <summary>Bağımsız bir kopya (taslak düzenleme için).</summary>
    public GameSettings Clone() => (GameSettings)MemberwiseClone();
}
