using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Kan kaybı (sunucuda/host'ta işler, istemci yalnızca canı görür): canı <see cref="GameConfig.woundBleedOutHealth"/> ve altında olan
/// canlı oyuncunun canı her <see cref="GameConfig.woundBleedOutSeconds"/>'te <see cref="GameConfig.woundBleedOutDamage"/> azalır;
/// iyileşmezse kan kaybından ölür (<see cref="DamageKind.Bleed"/>). Kalkan durduramaz (<see cref="PlayerState.Bleed"/>).
/// Can eşiğin üstüne çıkınca sayaç sıfırlanır. Düz C# sınıfı: tek kişilik maç (<see cref="MatchBootstrap"/>) ve ağ maçı
/// (<see cref="NetMatchSim"/>) her kare çağırır, test edilebilir.
/// </summary>
public class BleedOut
{
    readonly GameConfig config;
    readonly Dictionary<int, float> clocks = new Dictionary<int, float>();

    public BleedOut(GameConfig config)
    {
        this.config = config;
    }

    /// <summary>Bu can kan kaybettirir mi?</summary>
    public static bool IsBleeding(int health, GameConfig config)
    {
        return config != null && config.woundBleedOutHealth > 0 && health > 0 && health <= config.woundBleedOutHealth;
    }

    /// <summary>Zamanı ilerletir; kan kaybından düşen toplam canı döndürür.</summary>
    public int Tick(float deltaSeconds, IReadOnlyList<PlayerState> players)
    {
        if (config == null || players == null) return 0;
        float interval = Mathf.Max(0.05f, config.woundBleedOutSeconds);
        int lost = 0;
        foreach (PlayerState player in players)
        {
            if (player == null) continue;
            if (!player.IsAlive || !IsBleeding(player.Health.Current, config))
            {
                clocks.Remove(player.Id);
                continue;
            }
            clocks.TryGetValue(player.Id, out float clock);
            clock += Mathf.Max(0f, deltaSeconds);
            while (clock >= interval && player.IsAlive)
            {
                clock -= interval;
                lost += player.Bleed(config.woundBleedOutDamage);
            }
            clocks[player.Id] = clock;
        }
        return lost;
    }
}
