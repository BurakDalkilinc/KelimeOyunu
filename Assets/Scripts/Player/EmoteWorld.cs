/// <summary>
/// Bütün karakterlerin bekleme/emote görüntüsünün ortak bildiği maç bilgisi (yalnızca görüntü): kazanan kim, büyük tehdit
/// uyarısı var mı, bu bilgisayardaki oyuncu hayalet mi, kaç kişi elendi. <see cref="EmoteMatchWatcher"/> her kare doldurur;
/// tek kişilikte ve ağda aynı çalışır.
/// </summary>
public static class EmoteWorld
{
    /// <summary>Kazananın kimliği; maç bitmediyse -1.</summary>
    public static int WinnerId = -1;

    /// <summary>Büyük tehdit (scope "global") sahada.</summary>
    public static bool ThreatWarning;

    /// <summary>Bu bilgisayardaki oyuncu elendi (hayalet): diğer hayaletlerin emote'larını görür.</summary>
    public static bool LocalIsGhost;

    /// <summary>Bu bilgisayardaki oyuncunun kimliği; yoksa -1.</summary>
    public static int LocalId = -1;

    /// <summary>Maçta şimdiye kadar elenen sayısı (botlar alay için değişimi izler).</summary>
    public static int Eliminations;

    /// <summary>Yazı sırası kimde (zar ve yazma aşaması); yoksa -1.</summary>
    public static int WriterId = -1;

    [UnityEngine.RuntimeInitializeOnLoadMethod(UnityEngine.RuntimeInitializeLoadType.SubsystemRegistration)]
    public static void Reset()
    {
        WinnerId = -1;
        ThreatWarning = false;
        LocalIsGhost = false;
        LocalId = -1;
        Eliminations = 0;
        WriterId = -1;
    }
}
