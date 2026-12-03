/// <summary>Biten bir maçın yerel oyuncu açısından sonucu (başarımlar için).</summary>
public struct MatchOutcome
{
    /// <summary>Yerel oyuncu kazandı mı?</summary>
    public bool Won;

    /// <summary>Maç sonunda yerel oyuncunun canı.</summary>
    public int FinalHealth;

    /// <summary>Maç boyunca hiç can kaybetti mi?</summary>
    public bool LostLife;

    /// <summary>Maçtaki oyuncu sayısı (botlar dahil).</summary>
    public int PlayerCount;
}
