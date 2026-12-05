using UnityEngine;

/// <summary>
/// Kurucu yaratığın (bober) kuralı: hedefinin yakınındaysa, bekleme süresi dolunca hedefin önüne (kurucudan hedefe doğru,
/// hedefin ilerisine) ona dik bir kütük duvar diker. Duvar itişle kırılabilir (<see cref="WallBreakRules"/>).
/// Tek kişilik sahne ve ağ simülasyonu aynı kuralı kullanır. Düz C# sınıfı.
/// </summary>
public static class BuilderRules
{
    /// <summary>Kütük duvarın görünüm adı (<see cref="WallSegment.Style"/>).</summary>
    public const string LogStyle = "log";

    /// <summary>Bir kare ilerletir; duvar diktiyse onu döndürür, yoksa null.</summary>
    public static WallSegment Tick(CreatureModel builder, float deltaSeconds, IPlayerLocator world, GameConfig config)
    {
        if (builder == null || !builder.IsBuilder || builder.IsFinished || builder.IsLeaving || config == null) return null;

        builder.BuildCooldownLeft -= Mathf.Max(0f, deltaSeconds);
        if (builder.BuildCooldownLeft > 0f || builder.WallSink == null || builder.Target == null || world == null) return null;
        if (!builder.Target.IsAlive || !world.TryGetPosition(builder.Target.Id, out Vector2 targetAt)) return null;

        Vector2 toTarget = targetAt - builder.Position;
        if (toTarget.magnitude > config.builderRange) return null; // Yetişmeden dikmez

        WallSegment wall = MakeWall(builder.Position, targetAt, config);
        builder.WallSink.Add(wall);
        builder.WallsBuilt++;
        builder.BuildCooldownLeft = config.builderIntervalSeconds;
        return wall;
    }

    /// <summary>
    /// Hedefin önüne konacak duvar: kurucudan hedefe giden yönde, hedefin <see cref="GameConfig.builderWallAhead"/> ilerisinde,
    /// o yöne dik. Arenanın içinde kalır.
    /// </summary>
    public static WallSegment MakeWall(Vector2 builderAt, Vector2 targetAt, GameConfig config)
    {
        Vector2 forward = targetAt - builderAt;
        forward = forward.sqrMagnitude > 0.0001f ? forward.normalized : Vector2.up;
        Vector2 along = new Vector2(-forward.y, forward.x);

        Vector2 center = new ArenaBounds(config.arenaSize).Clamp(targetAt + forward * config.builderWallAhead, 0.5f);
        return new WallSegment(center, along, config.builderWallLength, config.builderWallThickness, config.builderWallSeconds)
        {
            Style = LogStyle,
            HitPoints = config.builderWallHits,
        };
    }
}
