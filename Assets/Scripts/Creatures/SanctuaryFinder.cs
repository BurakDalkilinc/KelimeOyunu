using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Botlar için sığınak yaratığı (kapibara) arayıcı: büyük tehdidin çözüm alanı yoksa bot en yakın kapibaranın yanına koşar
/// ve güvenli alana girince orada kalır (herkes ona koşar, itişme çıkar). Düz hesap, test edilebilir.
/// </summary>
public static class SanctuaryFinder
{
    /// <summary>
    /// En yakın yaşayan sığınak yaratığının yeri. <paramref name="inside"/>: oyuncu şu an onun güvenli alanında mı.
    /// Sığınak yoksa false.
    /// </summary>
    public static bool TryGetSanctuary(IEnumerable<CreatureModel> creatures, Vector2 position, out Vector2 point, out bool inside)
    {
        point = Vector2.zero;
        inside = false;
        if (creatures == null) return false;

        float best = float.MaxValue;
        bool found = false;
        foreach (CreatureModel creature in creatures)
        {
            if (creature == null || !creature.IsSanctuary || creature.IsFinished) continue;

            float distance = (creature.Position - position).magnitude;
            if (distance >= best) continue;

            best = distance;
            point = creature.Position;
            inside = distance <= creature.SanctuaryRadius;
            found = true;
        }
        return found;
    }
}
