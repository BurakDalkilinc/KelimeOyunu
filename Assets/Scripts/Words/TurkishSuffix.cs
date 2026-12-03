using System.Globalization;

/// <summary>
/// Türkçe ek uyumu: "Ejderha mı", "Zombi mi", "Kurt mu", "Köpekbalığı mı", "Üzüm mü". Düz C# sınıfı.
/// </summary>
public static class TurkishSuffix
{
    static readonly CultureInfo Turkish = new CultureInfo("tr-TR");

    /// <summary>Kelimenin son ünlüsüne göre soru eki (mı/mi/mu/mü). Ünlü yoksa "mi".</summary>
    public static string QuestionParticle(string word)
    {
        if (string.IsNullOrEmpty(word)) return "mi";
        string lower = word.ToLower(Turkish);
        for (int i = lower.Length - 1; i >= 0; i--)
        {
            switch (lower[i])
            {
                case 'a': case 'ı': case 'â': return "mı";
                case 'e': case 'i': case 'î': return "mi";
                case 'o': case 'u': case 'û': return "mu";
                case 'ö': case 'ü': return "mü";
            }
        }
        return "mi";
    }
}
