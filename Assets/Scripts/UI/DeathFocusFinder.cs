using UnityEngine;

/// <summary>
/// Ölüm tekrarında okun gösterdiği yer: öldüren oyuncu (atan, iten, sürücü) ya da öldüren yaratık (kurbana en yakın, aynı kelimeden).
/// Tek kişilik sahnede <see cref="MatchBootstrap"/> ve <see cref="CreatureView"/>'lardan, ağda <see cref="NetworkPlayer"/> ve
/// yaratık anlık görüntülerinden bakar. Yalnızca görüntü içindir.
/// </summary>
public static class DeathFocusFinder
{
    /// <summary>Öldürenin dünyadaki yeri; bulunamazsa false.</summary>
    public static bool TryFind(DamageCause cause, int victimId, out Vector2 position)
    {
        position = Vector2.zero;
        bool hasVictim = TryPlayerPosition(victimId, out Vector2 victim);

        bool creatureKill = !cause.Pushed && (cause.Kind == DamageKind.Creature || cause.Kind == DamageKind.Threat);
        if (creatureKill && cause.HasWord && hasVictim && TryNearestCreature(cause.WordId, victim, out position)) return true;

        if (cause.Kind == DamageKind.Threat && !cause.Pushed) return false; // Tehdidi yazan uzakta: ok onu göstermesin
        int source = DeathLineText.FeedSourceId(cause, victimId);
        return source >= 0 && TryPlayerPosition(source, out position);
    }

    static bool TryPlayerPosition(int playerId, out Vector2 position)
    {
        MatchBootstrap bootstrap = Object.FindAnyObjectByType<MatchBootstrap>();
        if (bootstrap != null && bootstrap.Match != null) return bootstrap.TryGetPosition(playerId, out position);

        foreach (NetworkPlayer avatar in NetworkPlayer.All)
        {
            if (avatar == null || avatar.PlayerId != playerId) continue;
            position = avatar.transform.position;
            return true;
        }
        position = Vector2.zero;
        return false;
    }

    static bool TryNearestCreature(string wordId, Vector2 near, out Vector2 position)
    {
        position = Vector2.zero;
        float best = float.MaxValue;

        foreach (CreatureView view in Object.FindObjectsByType<CreatureView>(FindObjectsSortMode.None))
        {
            if (view == null || view.Model == null || view.Model.Word == null || view.Model.Word.id != wordId) continue;
            Consider(view.transform.position, near, ref best, ref position);
        }

        NetTurnChannel channel = Object.FindAnyObjectByType<NetTurnChannel>();
        if (channel != null && channel.LatestCreatures != null)
            foreach (CreatureSnapshot snapshot in channel.LatestCreatures)
                if (snapshot.WordId == wordId) Consider(new Vector2(snapshot.X, snapshot.Y), near, ref best, ref position);

        return best < float.MaxValue;
    }

    static void Consider(Vector2 candidate, Vector2 near, ref float best, ref Vector2 position)
    {
        float distance = (candidate - near).sqrMagnitude;
        if (distance >= best) return;
        best = distance;
        position = candidate;
    }
}
