using System;
using UnityEngine;

/// <summary>
/// Ölüm bildirimi: bir oyuncu elenince (elenenin numarası, nedeni) ile çağrılır. Tek kişilik sahnede maç kurucusu
/// (<see cref="MatchBootstrap"/>), ağda istemci (host'un eleme mesajı gelince) çağırır. Ölüm tekrarı ve ölüm bildirimi
/// (kill feed) dinler. Kural değiştirmez, yalnızca gösterim içindir.
/// </summary>
public static class DeathEvents
{
    public static event Action<int, DamageCause> Died;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void ResetStatics() => Died = null;

    public static void Raise(int victimId, DamageCause cause) => Died?.Invoke(victimId, cause);
}
