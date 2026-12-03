/// <summary>
/// Başarım türleri: ilerlemenin hangi olaydan sayılacağını söyler. Hangi kelimenin/etiketin sayılacağı türde değil,
/// <see cref="AchievementDefinition"/> içindeki alanlardadır (etiketler, süre, oyuncu sayısı...).
/// </summary>
public static class AchievementKind
{
    /// <summary>Yerel oyuncunun yazdığı (kabul edilen) her kelime +1. İsteğe bağlı: etiketler, en fazla yazma süresi.</summary>
    public const string WordsWritten = "words_written";

    /// <summary>Biten her maç +1. İsteğe bağlı: en az oyuncu sayısı.</summary>
    public const string MatchesPlayed = "matches_played";

    /// <summary>Kazanılan her maç +1. İsteğe bağlı: maç sonunda en fazla can, hiç can kaybetmeden.</summary>
    public const string Wins = "wins";

    /// <summary>Sağ çıkılan her küresel tehdit +1; <c>perMatch</c> ise bir maçta sağ çıkılan en çok tehdit.</summary>
    public const string ThreatsSurvived = "threats_survived";

    /// <summary>Elendikten sonra yeniden canlanma +1.</summary>
    public const string Revived = "revived";

    /// <summary>Defterde keşfedilen kelime sayısı (en yüksek değer).</summary>
    public const string CollectionDiscovered = "collection_discovered";

    /// <summary>Bilinen bütün türler (dosya doğrulaması için).</summary>
    public static readonly string[] All =
    {
        WordsWritten, MatchesPlayed, Wins, ThreatsSurvived, Revived, CollectionDiscovered,
    };

    public static bool IsKnown(string kind) => System.Array.IndexOf(All, kind) >= 0;
}
