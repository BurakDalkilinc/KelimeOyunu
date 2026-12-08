using System.Collections.Generic;

/// <summary>
/// Bir ölümün yerel oyuncuya açtığı başarım türleri: kendi kelimesiyle elenme ("Kendi Kuyunu Kazdın"), birini lava itme
/// ("Nezaket"), maçın ilk turunda elenme ("Çok Ani"). Düz C# sınıfı, test edilebilir.
/// </summary>
public static class DeathAchievementRules
{
    /// <summary>
    /// <paramref name="kinds"/>'e bu ölümle sayılacak başarım türlerini yazar (önce temizler). <paramref name="localId"/> yerel oyuncu,
    /// <paramref name="turnNumber"/> ölüm anındaki tur (1 = ilk tur).
    /// </summary>
    public static void Collect(DamageCause cause, int victimId, int localId, int turnNumber, List<string> kinds)
    {
        kinds.Clear();
        if (localId < 0) return;

        if (victimId == localId)
        {
            if (DeathCauseRules.IsSelfInflicted(cause, victimId) && !cause.Pushed) kinds.Add(AchievementKind.SelfElimination);
            if (turnNumber >= 0 && turnNumber <= 1) kinds.Add(AchievementKind.FirstTurnElimination);
        }
        else if (cause.Pushed && cause.SourceId == localId && cause.Kind == DamageKind.Lava)
        {
            kinds.Add(AchievementKind.PushedIntoLava);
        }
    }
}
