#if UNITY_EDITOR
/// <summary>Bir fragman sahnesinin maç ayarları: harita teması, tohum ve bot sayısı.</summary>
public class TrailerShotSettings
{
    public string Theme;
    public int Seed;
    public int BotCount = 19; // Sen + 19 bot = 20 oyuncu

    /// <summary>true ise ilk zar "Sen"i seçer (yazı kutusu açılır); değilse zar hep bir botu seçer.</summary>
    public bool HeroWritesFirst;

    public TrailerShotSettings(string theme, int seed)
    {
        Theme = theme;
        Seed = seed;
    }
}
#endif
