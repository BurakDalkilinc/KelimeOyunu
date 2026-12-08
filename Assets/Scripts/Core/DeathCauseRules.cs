/// <summary>
/// Ölüm nedeninin kuralları (host'ta): itilerek ölünce ölüm iten oyuncuya yazılır, kendi kelimesiyle ölme tanınır.
/// Düz C# sınıfı, test edilebilir.
/// </summary>
public static class DeathCauseRules
{
    /// <summary>
    /// Bu türde bir ölümde itiş kredisi geçer mi? (Lav, uçurum, yanan/hasarlı zemin, kaktüs, büyük tehdit: "Mehmet seni lava itti".)
    /// Yaratık, mermi gibi kendi sahibi olan hasarlar geçmez.
    /// </summary>
    public static bool IsEnvironmental(DamageKind kind)
    {
        switch (kind)
        {
            case DamageKind.Lava:
            case DamageKind.Chasm:
            case DamageKind.Fire:
            case DamageKind.Ground:
            case DamageKind.Cactus:
            case DamageKind.Threat:
                return true;
            default:
                return false;
        }
    }

    /// <summary>
    /// Ölümün kesin nedenini verir: <paramref name="incoming"/> çevresel bir hasarsa ve oyuncu yakın zamanda başkası tarafından
    /// itildiyse (<paramref name="pushCredit"/> geçerli) ölüm iten oyuncuya yazılır. Kendini itme sayılmaz.
    /// </summary>
    public static DamageCause Resolve(DamageCause incoming, DamageCause? pushCredit, int victimId)
    {
        if (!pushCredit.HasValue || !IsEnvironmental(incoming.Kind)) return incoming;

        DamageCause push = pushCredit.Value;
        if (!push.HasSource || push.SourceId == victimId) return incoming;

        return new DamageCause(incoming.Kind, push.WordId, push.SourceId, pushed: true);
    }

    /// <summary>Oyuncu kendi kelimesiyle/silahıyla/aracıyla mı öldü? ("Kendi Bomba'n seni buldu".)</summary>
    public static bool IsSelfInflicted(DamageCause cause, int victimId) => cause.HasSource && cause.SourceId == victimId;
}
