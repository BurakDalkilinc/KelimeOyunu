using System;

/// <summary>
/// Bir başarımın tanımı (Resources/Data/achievements.json içindeki bir satır). Yeni başarım = dosyaya satır, kod değişikliği değil.
/// </summary>
[Serializable]
public class AchievementDefinition
{
    public string id;
    public string name;
    public string nameEn;
    public string description;
    public string descriptionEn;

    /// <summary>Resources/Sprites içindeki simge adı; yoksa düz kutu çizilir.</summary>
    public string icon;

    /// <summary>Gizli başarım: açılana kadar adı ve açıklaması "???" görünür.</summary>
    public bool hidden;

    /// <summary>Tür (<see cref="AchievementKind"/>).</summary>
    public string kind;

    /// <summary>Açılması için gereken sayı (en az 1).</summary>
    public int target = 1;

    /// <summary>
    /// <see cref="AchievementKind.WordsWritten"/>: yazılan kelimede, <see cref="AchievementKind.ThreatsSurvived"/>: sağ çıkılan
    /// tehdidin kelimesinde bu etiketlerin hepsi olmalı (boşsa her kelime).
    /// </summary>
    public string[] tags;

    /// <summary><see cref="AchievementKind.WordsWritten"/>: 0'dan büyükse kelime en fazla bu kadar saniyede yazılmış olmalı.</summary>
    public float maxSeconds;

    /// <summary><see cref="AchievementKind.MatchesPlayed"/>/<see cref="AchievementKind.Wins"/>: maçta en az bu kadar oyuncu (0 = sınır yok).</summary>
    public int minPlayers;

    /// <summary><see cref="AchievementKind.Wins"/>: 0'dan büyükse maç sonunda can en fazla bu kadar olmalı.</summary>
    public int maxHealth;

    /// <summary><see cref="AchievementKind.Wins"/>: maç boyunca hiç can kaybedilmemiş olmalı.</summary>
    public bool flawless;

    /// <summary><see cref="AchievementKind.ThreatsSurvived"/>: toplam değil, tek maçtaki en yüksek sayı.</summary>
    public bool perMatch;

    /// <summary><see cref="AchievementKind.ThreatsSurvived"/>: tehdit sürerken hiç can kaybedilmemiş olmalı (lavda yanmadan, kapıyı bularak).</summary>
    public bool unharmed;

    /// <summary>Verilen dildeki ad: İngilizce'de <see cref="nameEn"/>, yoksa Türkçe ad, o da yoksa id.</summary>
    public string DisplayName(string language)
    {
        if (Language.Normalize(language) == Language.English && !string.IsNullOrWhiteSpace(nameEn)) return nameEn;
        return string.IsNullOrWhiteSpace(name) ? id : name;
    }

    /// <summary>Verilen dildeki açıklama.</summary>
    public string Description(string language)
    {
        if (Language.Normalize(language) == Language.English && !string.IsNullOrWhiteSpace(descriptionEn)) return descriptionEn;
        return description ?? "";
    }

    /// <summary>Kelime bu başarımın etiket şartını sağlıyor mu?</summary>
    public bool MatchesTags(WordEntry word)
    {
        if (tags == null || tags.Length == 0) return true;
        if (word == null) return false;
        foreach (string tag in tags)
            if (!string.IsNullOrEmpty(tag) && !word.HasTag(tag)) return false;
        return true;
    }
}
