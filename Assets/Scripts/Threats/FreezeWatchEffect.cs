using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Kırmızı ışık yarışı ("freeze_watch"): uyarı bitince harita yerine yatay bir koşu pisti (<see cref="RaceTrack"/>) açılır.
/// Arazi askıya alınır (evler, lav, uçurum işlemez), hayattaki herkes pistin solundaki başlangıca ışınlanır, sağda bitiş çizgisi
/// ve lamba-robot vardır. Lamba yeşil → sarı → kırmızı döner (<see cref="RedLightCycle"/>); kırmızıda (kısa bir pay geçtikten sonra)
/// kımıldayan ("kırmızıda geçen"), çizgiyi henüz geçmemiş oyuncu "stats.damage" kadar hasar alır ve başlangıç çizgisinin gerisine
/// geri ışınlanır (en baştan başlar), bir kırmızıda en fazla bir kez.
/// İtilen de kımıldamış sayılır. Herkes çizgiyi geçince ya da süre ("stats.duration", yazmıyorsa
/// <see cref="GameConfig.redLightDefaultSeconds"/>) bitince yarış biter: çizgiyi ilk geçen (kimse geçmediyse çizgiye en yakın)
/// rastgele bir menzilli silah alır, sonuncu (geçemeyenlerden çizgiye en uzak; herkes geçtiyse en son geçen) elenir.
/// Sonra pist kalkar, arazi geri gelir, herkes yarıştan önceki yerine döner.
/// Hareket, iki kare arasındaki yer farkından ölçülür (yerler sunucudadır). Botlara yolu <see cref="IGoalHint"/> söyler.
/// Düz C# sınıfı, test edilebilir; çizimi <see cref="RedLightView"/>'dadır.
/// </summary>
public class FreezeWatchEffect : IThreatEffect, IGoalHint
{
    /// <summary>Botun çizginin ne kadar ötesine koştuğu (çizginin üstünde durmasın).</summary>
    const float GoalBeyond = 1.5f;

    readonly Dictionary<int, Vector2> lastPositions = new Dictionary<int, Vector2>();
    readonly Dictionary<int, Vector2> homes = new Dictionary<int, Vector2>();
    readonly List<int> finishOrder = new List<int>();
    readonly HashSet<int> caughtThisRed = new HashSet<int>();
    readonly HashSet<int> lateBots = new HashSet<int>();
    readonly HashSet<int> everCaught = new HashSet<int>();
    readonly List<WallSegment> walls = new List<WallSegment>();
    ThreatContext context;
    float timeLeft;
    int damage;

    public bool IsFinished { get; private set; }

    /// <summary>Oyunculara hazırlanma süresi verilir (robot dönmeden önce tik-tak).</summary>
    public bool NeedsWarning => true;

    /// <summary>Yarış başladı ve sürüyor mu?</summary>
    public bool IsActive => Cycle != null && !IsFinished;

    /// <summary>Lambanın zamanlaması (başlamadıysa null).</summary>
    public RedLightCycle Cycle { get; private set; }

    /// <summary>Lambanın şu anki durumu (yarış yoksa <see cref="LightPhase.None"/>).</summary>
    public LightPhase Light => IsActive ? Cycle.Phase : LightPhase.None;

    /// <summary>Koşu pisti (yarış başlayınca kurulur).</summary>
    public RaceTrack Track { get; private set; }

    /// <summary>Bitiş çizgisi.</summary>
    public FinishLine Finish => Track != null ? Track.Finish : default;

    /// <summary>Yarışın bitmesine kalan süre (sn).</summary>
    public float TimeLeft => IsActive ? Mathf.Max(0f, timeLeft) : 0f;

    /// <summary>Kırmızıda kımıldarken yakalanma sayısı (toplam).</summary>
    public int Caught { get; private set; }

    /// <summary>Çizgiyi geçenler, geçiş sırasıyla.</summary>
    public IReadOnlyList<int> FinishOrder => finishOrder;

    /// <summary>Birinci (silahı alan) oyuncunun numarası; yarış bitmediyse ya da kimse yoksa -1.</summary>
    public int WinnerId { get; private set; } = -1;

    /// <summary>Sonuncu (elenen) oyuncunun numarası; yarış bitmediyse ya da tek kişi kaldıysa -1.</summary>
    public int LoserId { get; private set; } = -1;

    /// <summary>Birinciye verilen silahın kelimesi (silah yoksa null).</summary>
    public WordEntry Reward { get; private set; }

    /// <summary>Pistin duvarları.</summary>
    public IReadOnlyList<WallSegment> Walls => walls;

    /// <summary>Oyuncu çizgiyi geçti mi?</summary>
    public bool HasCrossed(int playerId) => finishOrder.Contains(playerId);

    /// <summary>Oyuncu bu yarışta hiç kırmızıda yakalandı mı?</summary>
    public bool WasCaught(int playerId) => everCaught.Contains(playerId);

    public bool IsGuiding => IsActive;

    public void Begin(ThreatContext context)
    {
        this.context = context;
        GameConfig config = context.Config;
        WordStats stats = context.Word?.stats;

        timeLeft = stats != null && stats.duration > 0f ? stats.duration : config.redLightDefaultSeconds;
        damage = stats != null ? Mathf.Max(1, Mathf.RoundToInt(stats.damage)) : 1;

        Track = RaceTrack.Build(context.Arena, config);
        context.SuspendTerrain?.Invoke(true); // Pist açıkken evler, lav, uçurum işlemez

        walls.AddRange(Track.BuildWalls(config.redLightTrackWallThickness, timeLeft + config.mazeWallSpareSeconds));
        if (context.Walls != null)
            foreach (WallSegment wall in walls) context.Walls.Add(wall);

        LineUp();
        Cycle = new RedLightCycle(config, context.Random);
        RememberPositions();
    }

    /// <summary>Hayattakiler rastgele sırayla başlangıç yerlerine ışınlanır; yarıştan önceki yerleri saklanır.</summary>
    void LineUp()
    {
        var racers = new List<PlayerState>();
        foreach (PlayerState player in context.World.Players)
        {
            if (!player.IsAlive || !context.World.TryGetPosition(player.Id, out Vector2 at)) continue;
            racers.Add(player);
            homes[player.Id] = at;
        }

        for (int i = racers.Count - 1; i > 0; i--) // Karıştır: başlangıç sırası şansa kalsın
        {
            int j = context.Random.Next(i + 1);
            (racers[i], racers[j]) = (racers[j], racers[i]);
        }

        List<Vector2> slots = Track.StartSlots(racers.Count, context.Config.redLightGridSpacing, context.Config.playerRadius);
        for (int i = 0; i < racers.Count; i++)
            context.Teleport?.Invoke(racers[i].Id, slots[i]);
    }

    public void Tick(float deltaSeconds)
    {
        if (!IsActive) return;

        float dt = Mathf.Max(0f, deltaSeconds);
        LightPhase before = Cycle.Phase;
        int redsBefore = Cycle.RedCount;
        Cycle.Tick(dt);

        if (Cycle.RedCount != redsBefore) caughtThisRed.Clear(); // Yeni kırmızı: herkes yeniden yakalanabilir
        if (Cycle.Phase == LightPhase.Yellow && before != LightPhase.Yellow) RollLateBots();

        MarkCrossed();
        if (dt > 0f) Watch(dt);
        RememberPositions();

        timeLeft -= dt;
        if (timeLeft > 0f && !EveryoneCrossed()) return;

        EndRace();
    }

    /// <summary>Kırmızıda (pay geçtiyse) kımıldayanı yakalar: hasar ve en başa dönüş.</summary>
    void Watch(float dt)
    {
        GameConfig config = context.Config;
        if (Cycle.Phase != LightPhase.Red || Cycle.Elapsed < config.redLightGraceSeconds) return;

        foreach (PlayerState player in context.World.Players)
        {
            if (!player.IsAlive || HasCrossed(player.Id) || caughtThisRed.Contains(player.Id)) continue;
            if (!context.World.TryGetPosition(player.Id, out Vector2 now) || !lastPositions.TryGetValue(player.Id, out Vector2 then)) continue;

            float speed = (now - then).magnitude / dt;
            if (speed <= config.redLightMoveThreshold) continue;

            caughtThisRed.Add(player.Id);
            everCaught.Add(player.Id);
            Caught++;
            player.TakeDamage(damage, context.Cause(DamageKind.RedLight));
            if (player.IsAlive) context.Teleport?.Invoke(player.Id, StartPointFor(now)); // En baştan başlar
        }
    }

    /// <summary>Geri gönderilen oyuncunun yeri: başlangıç çizgisinin hemen gerisi, kendi kulvarında (y'si pistin içine sıkıştırılır).</summary>
    Vector2 StartPointFor(Vector2 position)
    {
        float margin = context.Config.playerRadius + 0.1f;
        float y = Mathf.Clamp(position.y, -Track.HalfHeight + margin, Track.HalfHeight - margin);
        return new Vector2(Track.StartX - context.Config.redLightGridSpacing * 0.5f, y);
    }

    void MarkCrossed()
    {
        foreach (PlayerState player in context.World.Players)
            if (player.IsAlive && !HasCrossed(player.Id) && context.World.TryGetPosition(player.Id, out Vector2 at) && Finish.IsAcross(at))
                finishOrder.Add(player.Id);
    }

    bool EveryoneCrossed()
    {
        foreach (PlayerState player in context.World.Players)
            if (player.IsAlive && !HasCrossed(player.Id)) return false;
        return true;
    }

    void RememberPositions()
    {
        foreach (PlayerState player in context.World.Players)
            if (context.World.TryGetPosition(player.Id, out Vector2 at)) lastPositions[player.Id] = at;
    }

    /// <summary>Sarı yanınca her bot için zar atılır: bazıları bu kırmızıda geç durur (oyunu zorlaştırır).</summary>
    void RollLateBots()
    {
        lateBots.Clear();
        foreach (PlayerState player in context.World.Players)
            if (player.IsAlive && context.Random.NextDouble() < context.Config.redLightBotLateChance) lateBots.Add(player.Id);
    }

    /// <summary>Sıralama, ödül ve eleme; sonra pist kalkar, arazi geri gelir, herkes eski yerine döner.</summary>
    void EndRace()
    {
        List<PlayerState> ranking = Rank();
        if (ranking.Count >= 1)
        {
            PlayerState winner = ranking[0];
            WinnerId = winner.Id;
            IReadOnlyList<WordEntry> pool = context.WeaponPool;
            if (pool != null && pool.Count > 0)
            {
                Reward = pool[context.Random.Next(pool.Count)];
                WeaponTag.Arm(winner, Reward, context.Config); // Normal silah: gerçek hasar verir, tehditle kaybolmaz
            }
        }
        if (ranking.Count >= 2)
        {
            PlayerState loser = ranking[ranking.Count - 1];
            LoserId = loser.Id;
            loser.Eliminate(context.Cause(DamageKind.RedLight)); // Sonuncu: canı ne olursa olsun elenir (kalkan korumaz)
        }

        foreach (WallSegment wall in walls) wall.Collapse();
        context.SuspendTerrain?.Invoke(false);
        foreach (KeyValuePair<int, Vector2> home in homes)
            context.Teleport?.Invoke(home.Key, home.Value);

        IsFinished = true;
    }

    /// <summary>
    /// Hayattakilerin sıralaması: önce çizgiyi geçenler geçiş sırasıyla, sonra geçemeyenler çizgiye yakınlığa göre.
    /// </summary>
    List<PlayerState> Rank()
    {
        var crossedRunners = new List<PlayerState>();
        var others = new List<(PlayerState player, float distance)>();
        foreach (int id in finishOrder)
            foreach (PlayerState player in context.World.Players)
                if (player.Id == id && player.IsAlive) crossedRunners.Add(player);

        foreach (PlayerState player in context.World.Players)
        {
            if (!player.IsAlive || HasCrossed(player.Id)) continue;
            float distance = context.World.TryGetPosition(player.Id, out Vector2 at) ? Finish.DistanceTo(at) : float.MaxValue;
            others.Add((player, distance));
        }
        others.Sort((a, b) => a.distance.CompareTo(b.distance));

        var ranking = new List<PlayerState>(crossedRunners);
        foreach (var other in others) ranking.Add(other.player);
        return ranking;
    }

    /// <summary>
    /// Bota yol: çizgiyi geçtiyse olduğu yerde kalır; yeşilde çizgiye dik koşar; sarıda ve kırmızıda durur
    /// (geç duranlar kırmızının ilk anlarında koşmaya devam eder).
    /// </summary>
    public bool TryGetGoal(PlayerState player, Vector2 position, out Vector2 point)
    {
        point = position;
        if (!IsActive || player == null) return false;
        if (HasCrossed(player.Id)) return true;

        bool late = lateBots.Contains(player.Id)
                    && (Cycle.Phase == LightPhase.Yellow || (Cycle.Phase == LightPhase.Red && Cycle.Elapsed < context.Config.redLightBotLateSeconds));
        if (Cycle.Phase == LightPhase.Green || late) point = Finish.TargetFrom(position, GoalBeyond);
        return true;
    }
}
