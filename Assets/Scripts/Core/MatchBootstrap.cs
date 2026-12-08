using System;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Maçı sahnede kurar: oyuncuyu ve botları <see cref="MatchState"/> içine koyar, botları arenanın içine dizer.
/// Oyuncu 0 numaradır, botlar 1'den başlar. Tur sistemi (TurnManager) bu maç durumunu kullanacak.
/// </summary>
[DefaultExecutionOrder(-100)] // Diğer her şeyden önce çalışır: maç durumu herkesin Awake/OnEnable'ından önce hazır olsun.
public class MatchBootstrap : MonoBehaviour, ICreatureWorld
{
    [SerializeField] GameConfig config;
    [SerializeField] PlayerController player;

    readonly List<DangerZone> dangers = new List<DangerZone>();
    readonly List<BotController> bots = new List<BotController>();
    readonly Dictionary<int, Transform> avatars = new Dictionary<int, Transform>();

    /// <summary>Maçın arazisi (harita, yangın, lav, uçurum). Awake'te kurulur.</summary>
    public TerrainSim Terrain { get; private set; }

    BleedOut bleeding;

    /// <summary>Herkesin (karakterler, itilenler, yaratıklar) içinden geçemediği engeller: oyuncu duvarları + haritadaki tahta duvarlar.</summary>
    public IObstacleField Obstacles { get; private set; }

    /// <summary>Botların kendi isteğiyle yürürken kaçındığı engeller: <see cref="Obstacles"/> + lav, uçurum, yanan kareler.</summary>
    public IObstacleField BotObstacles { get; private set; }

    /// <summary>Şu anki yaratık modelleri (arazi bunlara bakıp tutuşturur). <see cref="CreatureSpawner"/> atar.</summary>
    public Func<IEnumerable<CreatureModel>> CreatureSource { get; set; }

    /// <summary>Haritadaki duvarlar. Karakterler ve yaratıklar bunların içinden geçemez (uçanlar hariç).</summary>
    public WallField Walls { get; } = new WallField();

    /// <summary>Yere düşen kapılmış eşyalar (vurulan martının bıraktığı silah/kalkan/araç). Üstüne basan kapar.</summary>
    public WeaponDropField LooseItems { get; } = new WeaponDropField();

    /// <summary>Maçın tüm oyuncuları.</summary>
    public MatchState Match { get; private set; }

    IReadOnlyList<PlayerState> IPlayerLocator.Players => Match.Players;

    /// <summary>Maçın tek rastgelelik kaynağı (zar ve botlar bundan beslenir).</summary>
    public System.Random Random { get; private set; }

    /// <summary>Botların kaçacağı alanlar. Yaratıklar eklenince burayı onlar dolduracak.</summary>
    public IList<DangerZone> Dangers => dangers;

    public IReadOnlyList<BotController> Bots => bots;

    /// <summary>Oyuncunun (insan ya da bot) ekrandaki konumunu verir; oyuncu yoksa false.</summary>
    public bool TryGetPosition(int playerId, out Vector2 position)
    {
        if (avatars.TryGetValue(playerId, out Transform avatar) && avatar != null)
        {
            position = avatar.position;
            return true;
        }

        position = Vector2.zero;
        return false;
    }

    /// <summary>Oyuncunun baktığı (son yürüdüğü) yönü verir; karakter yönü bilmiyorsa false.</summary>
    public bool TryGetFacing(int playerId, out Vector2 direction)
    {
        if (avatars.TryGetValue(playerId, out Transform avatar) && avatar != null && avatar.TryGetComponent(out IFacing facing))
        {
            direction = facing.FacingDirection;
            return true;
        }

        direction = Vector2.up;
        return false;
    }

    /// <summary>Oyuncunun sahne karakterini fırlatır (kısa bir süreye yayılarak kayar). Oyuncu itilemiyorsa false.</summary>
    public bool TryApplyKnockback(int playerId, Vector2 distance)
    {
        if (avatars.TryGetValue(playerId, out Transform avatar) && avatar != null && avatar.TryGetComponent(out IKnockable knockable))
        {
            knockable.ApplyKnockback(distance);
            return true;
        }

        return false;
    }

    /// <summary>Atıcıların isabet durumu (nişan açılması, bot tepki süresi). Maç kurulunca oluşur.</summary>
    public ShotTracker Shots { get; private set; }

    /// <summary>Yerdeki mermi kutularını düşüren sayaç. Maç kurulunca oluşur.</summary>
    public AmmoBoxSpawner AmmoBoxes { get; private set; }

    readonly Dictionary<int, ShoveCooldown> shoveCooldowns = new Dictionary<int, ShoveCooldown>();
    readonly List<PlayerState> shoveStates = new List<PlayerState>();
    readonly List<Vector2> shovePositions = new List<Vector2>();
    readonly List<bool> shoveSolid = new List<bool>();
    readonly List<ShoveHit> shoveHits = new List<ShoveHit>();

    void Update()
    {
        Walls.Tick(Time.deltaTime);
        if (Match != null)
        {
            var arena = new ArenaBounds(config.arenaSize);
            LostWeaponRules.DropAll(this, LooseItems, config, arena); // Elenenin silahları, yerini kaptıran silah yere düşer
            AmmoBoxes?.Tick(Time.deltaTime, this, LooseItems, arena, Terrain != null ? (System.Func<Vector2, bool>)Terrain.IsBlocked : null);
            LooseItems.Update(this, config);
        }
        foreach (ShoveCooldown cooldown in shoveCooldowns.Values) cooldown.Tick(Time.deltaTime);
        Shots?.Tick(Time.deltaTime);
        TickSwings(Time.deltaTime);
        if (Match != null && config != null) (bleeding ??= new BleedOut(config)).Tick(Time.deltaTime, Match.Players); // Can çok azken kan kaybı
        TickTerrain(Time.deltaTime);
    }

    /// <summary>Hazırlıktaki kılıç/sopa savuruşlarını ilerletir; süresi dolan vurur.</summary>
    void TickSwings(float dt)
    {
        if (Match == null || config == null) return;
        foreach (PlayerState player in Match.Players)
            if (player.Status.Swing.IsWindingUp) MeleeRules.TickSwing(player, dt, this, config, meleeVictims);
    }

    /// <summary>Oyuncuyu bir noktaya ışınlar. Oyuncu yoksa bir şey yapmaz.</summary>
    public void Teleport(int playerId, Vector2 to)
    {
        if (!avatars.TryGetValue(playerId, out Transform t) || t == null) return;
        t.position = new Vector3(to.x, to.y, t.position.z);
    }

    /// <summary>Yangını, yaratıkların tutuşturmasını ve lav/ateş/uçurum hasarını ilerletir.</summary>
    void TickTerrain(float dt)
    {
        if (Terrain == null || Match == null) return;

        Terrain.Tick(dt, CreatureSource != null ? CreatureSource() : null, Match.Players,
            id => avatars.TryGetValue(id, out Transform t) && t != null ? (Vector2?)(Vector2)t.position : null,
            (id, to) =>
            {
                if (avatars.TryGetValue(id, out Transform t) && t != null) t.position = new Vector3(to.x, to.y, t.position.z);
            });
    }

    /// <summary>Yanan karoları botların kaçacağı alanlar olarak listeye ekler (en çok 60).</summary>
    public void AppendFireDangers(IList<DangerZone> into)
    {
        if (Terrain != null) Terrain.AppendFireDangers(into);
    }

    ShoveCooldown ShoveCooldownOf(int playerId)
    {
        if (!shoveCooldowns.TryGetValue(playerId, out ShoveCooldown cooldown))
        {
            cooldown = new ShoveCooldown(config.shoveCooldownSeconds);
            shoveCooldowns[playerId] = cooldown;
        }
        return cooldown;
    }

    /// <summary>Oyuncunun itişinin kalan bekleme süresi (sn); 0 ise hazır.</summary>
    public float GetShoveCooldownLeft(int playerId)
    {
        return config == null ? 0f : ShoveCooldownOf(playerId).Remaining;
    }

    /// <summary>
    /// İtiş: bakılan yönde yakındakileri güçlü savurur (<see cref="ShoveRules"/>, savurma mevcut fırlatma sisteminde).
    /// Bekleme süresi dolmadıysa, oyuncu elenmiş ya da uçuyorsa yapılmaz. <paramref name="onlyIfVictims"/> true ise
    /// (botlar) önünde kimse yoksa hak harcanmaz; insan boşa da atabilir (bekleme süresi başlar).
    /// <paramref name="fireIfArmed"/> true ise silahı olan itmez, baktığı yöne ateş eder (botlar ve "Fareyle nişan" kapalı oyuncu);
    /// fareyle nişan alan oyuncu için false: Boşluk her zaman itiştir, ateş sol tıktır (<see cref="TryFire"/>).
    /// <paramref name="direction"/> verilirse (sol tıkla yumruk: fareye doğru) baktığı yön yerine o yöne iter.
    /// </summary>
    public bool TryShove(int playerId, bool onlyIfVictims, bool fireIfArmed = true, Vector2? direction = null)
    {
        if (Match == null || config == null) return false;

        PlayerState armed = FindPlayer(playerId);
        if (armed != null && armed.Status.IsDriving) return false; // Araç sürerken Boşluk bir şey yapmaz
        if (fireIfArmed && armed != null && armed.IsAlive && armed.Status.HasWeapon)
            return TryFireWeapon(armed, null, onlyIfVictims, false, true);

        ShoveCooldown cooldown = ShoveCooldownOf(playerId);
        if (!cooldown.IsReady) return false;

        shoveStates.Clear(); shovePositions.Clear(); shoveSolid.Clear();
        PlayerState shover = null;
        int shoverIndex = -1;
        foreach (PlayerState state in Match.Players)
        {
            if (!avatars.TryGetValue(state.Id, out Transform avatar) || avatar == null) continue;

            if (state.Id == playerId) { shover = state; shoverIndex = shoveStates.Count; }
            shoveStates.Add(state);
            shovePositions.Add(avatar.position);
            shoveSolid.Add(state.IsAlive && !state.Status.IsFlying);
        }

        if (shover == null || !shover.IsAlive || shover.Status.IsFlying) return false;

        Vector2 facing = direction.HasValue && direction.Value != Vector2.zero ? direction.Value.normalized
                       : TryGetFacing(playerId, out Vector2 f) ? f : Vector2.up;
        ShoveRules.Find(shoverIndex, facing, shovePositions, shoveSolid, config.shoveRange, config.shoveHalfAngleDegrees, config.shoveDistance, shoveHits);

        // Önündeki boss'a da vurur (boss dövmek için bekleme kısa).
        IEnumerable<CreatureModel> creatures = CreatureSource != null ? CreatureSource() : null;
        int bosses = BossRules.HitBosses(creatures, shover, shovePositions[shoverIndex], facing, config, apply: false);
        int logs = WallBreakRules.HitWalls(Walls, shovePositions[shoverIndex], facing, config, apply: false); // Bober kütükleri
        if (onlyIfVictims && shoveHits.Count == 0 && bosses == 0 && logs == 0) return false;
        if (logs > 0) WallBreakRules.HitWalls(Walls, shovePositions[shoverIndex], facing, config, apply: true);

        if (bosses > 0)
        {
            cooldown.TryUse(BossRules.HitCooldown(shover, config));
            BossRules.HitBosses(creatures, shover, shovePositions[shoverIndex], facing, config, apply: true);
        }
        else cooldown.TryUse();
        foreach (ShoveHit hit in shoveHits)
        {
            TryApplyKnockback(shoveStates[hit.Index].Id, hit.Push);
            shoveStates[hit.Index].Status.MarkPushed(new DamageCause(DamageKind.Shove, null, shover.Id), config.pushCreditSeconds);
            shoveStates[hit.Index].Emote.OnHit(); // Yumruk yiyen emote'u bırakır (dans eden: plak cızırtısı)
        }
        shover.Emote.OnAction(); // Yumruk atan emote'u bırakır
        ShoveEffect.Spawn(shovePositions[shoverIndex], config.shoveRange, facing);
        return true;
    }

    /// <summary>
    /// Sahneye yaratık koyan kanca (mermiler için). <see cref="CreatureSpawner"/> bağlar; boşsa silah ateş etmez.
    /// </summary>
    public System.Action<CreatureModel> SpawnCreature { get; set; }

    PlayerState FindPlayer(int playerId)
    {
        foreach (PlayerState player in Match.Players)
            if (player.Id == playerId) return player;
        return null;
    }

    /// <summary>
    /// Sol tık: fareyle nişan alan oyuncu <paramref name="aim"/> yönüne ateş eder (kılıç/sopa o yöne savrulur).
    /// <paramref name="newPress"/> false ise (tuş basılı tutuluyor) yalnızca otomatik silah seri atar. <paramref name="moving"/>: koşarken
    /// ateş isabeti düşürür. Yazarken, elenince, araç sürerken ya da silah yokken bir şey yapmaz.
    /// </summary>
    public bool TryFire(int playerId, Vector2 aim, bool newPress, bool moving)
    {
        if (Match == null || config == null) return false;
        PlayerState shooter = FindPlayer(playerId);
        if (shooter == null || !shooter.IsAlive || !shooter.Status.HasWeapon || shooter.Status.IsDriving) return false;
        if (!AimAngleCodec.TrySanitize(aim, out Vector2 direction)) return false;
        return TryFireWeapon(shooter, direction, false, moving, newPress);
    }

    /// <summary>
    /// Silahla ateş: insan nişan yönüne (verilmediyse baktığı yöne), bot menzildeki en yakın hedefe tepki süresinden sonra ve
    /// hatalı nişanla ateş eder (kimse yoksa atış harcamaz). Sapma, açılma ve geri tepme <see cref="ShotTracker"/>'da.
    /// </summary>
    bool TryFireWeapon(PlayerState shooter, Vector2? aim, bool onlyIfVictims, bool moving, bool newPress)
    {
        if (!TryGetPosition(shooter.Id, out Vector2 from)) return false;
        if (!ShotTracker.TriggerAllows(shooter.Status.Weapon, newPress)) return false;

        // Kılıç/sopa: ateş etmez, önündekini biçer.
        if (MeleeRules.IsMelee(shooter.Status.Weapon))
        {
            Vector2 facing = aim ?? (TryGetFacing(shooter.Id, out Vector2 face) ? face : Vector2.up);
            WordEntry melee = shooter.Status.Weapon;
            if (onlyIfVictims && MeleeRules.Strike(shooter, from, facing, melee, this, config, false, meleeVictims) == 0) return false;
            if (!MeleeRules.TryBeginSwing(shooter, facing, config)) return false;

            // Önce kısa hazırlık (silah parlar, yay görünür); vuruşu TickSwings yapar. Hazırlık 0 ise hemen vurur.
            avatars.TryGetValue(shooter.Id, out Transform body);
            MeleeSwingEffect.Spawn(from, facing, MeleeRules.Reach(melee, config), SpriteLibrary.Get(SpriteLibrary.NameFor(melee)),
                                   config.swordWindupSeconds, body);
            MeleeRules.TickSwing(shooter, 0f, this, config, meleeVictims);
            shooter.Emote.OnAction(); // Silah kullanan emote'u bırakır
            return true;
        }

        if (SpawnCreature == null || Shots == null) return false;

        Vector2 direction;
        if (onlyIfVictims)
        {
            // Bot: hedefi tepki süresi kadar görmeden ateş etmez; hareketli hedefin önüne nişan almaz.
            IEnumerable<CreatureModel> creatures = CreatureSource != null ? CreatureSource() : null;
            bool found = WeaponFire.TryAimForBot(shooter, from, this, creatures, config.weaponRange * 0.8f, out direction, out object target);
            if (!Shots.BotReady(shooter.Id, found ? target : null)) return false;
        }
        else direction = aim ?? (TryGetFacing(shooter.Id, out Vector2 f) ? f : Vector2.up);

        if (!Shots.TryShoot(shooter, from, direction, moving, onlyIfVictims, new ArenaBounds(config.arenaSize), out ShotResult shot)) return false;

        SpawnCreature(shot.Projectile);
        shooter.Emote.OnAction(); // Silah kullanan emote'u bırakır
        if (shot.Recoil != Vector2.zero) TryApplyKnockback(shooter.Id, shot.Recoil); // Geri tepme: atan hafifçe geri itilir

        // Görüntü ve ses: gövde atış yönüne döner, namlu alevi, kovan, ateş sesi.
        bool local = avatars.TryGetValue(shooter.Id, out Transform shooterBody) && shooterBody != null && shooterBody.GetComponent<PlayerController>() != null;
        if (shooterBody != null) CharacterStackVisual.Attach(shooterBody.gameObject).Face(shot.Direction);
        WeaponShotFx.Play(from, shot.Direction, shot.Weapon, local);
        return true;
    }

    readonly List<Vector2> bodyPositions = new List<Vector2>();
    readonly List<PlayerState> meleeVictims = new List<PlayerState>();

    /// <summary>
    /// Sürücünün aracını bir kare sürer: yön verir, ilerletir, değdiğini ezer; binaya çarparsa patlatır (görüntüsüyle).
    /// Yeni konumu döner.
    /// </summary>
    ThreatDirector threats;

    public Vector2 DriveVehicle(PlayerState driver, Vector2 from, ref Vector2 heading, Vector2 input, float dt, IObstacleField obstacles)
    {
        WordEntry vehicle = driver.Status.Vehicle;
        Vector2 next = VehicleRules.Drive(from, ref heading, input, VehicleRules.Speed(vehicle, config), dt,
                                          config.playerRadius, new ArenaBounds(config.arenaSize), obstacles, out bool crashed);
        if (crashed)
        {
            Vector2 at = next + heading * config.playerRadius;
            if (VehicleRules.Crash(driver, at, this, (id, push) => TryApplyKnockback(id, push), Terrain != null ? Terrain.Fire : null, config))
                ExplosionEffect.Spawn(at, config.vehicleCrashRadius);
            return next;
        }

        if (threats == null) threats = FindAnyObjectByType<ThreatDirector>();
        VehicleRules.Crush(driver, next, this, config, null, threats != null ? (Func<PlayerState, bool>)threats.IsSheltered : null);
        return next;
    }
    readonly List<bool> bodySolid = new List<bool>();
    readonly List<Transform> bodyTransforms = new List<Transform>();
    readonly List<PlayerState> bodyStates = new List<PlayerState>();

    /// <summary>
    /// Karakterlerin birbirinin içinden geçmemesi (<see cref="BodyCollisions"/>): hareket eden öndekini iter.
    /// Hayalet ve uçan karakterler katı değildir. Duvar ve arena sınırı ayrıca korunur.
    /// </summary>
    void LateUpdate()
    {
        if (config == null || !config.charactersPushEachOther || Match == null) return;

        bodyPositions.Clear(); bodySolid.Clear(); bodyTransforms.Clear(); bodyStates.Clear();
        foreach (PlayerState state in Match.Players)
        {
            if (!avatars.TryGetValue(state.Id, out Transform avatar) || avatar == null) continue;

            bodyTransforms.Add(avatar);
            bodyStates.Add(state);
            bodyPositions.Add(avatar.position);
            bodySolid.Add(state.IsAlive && !state.Status.IsFlying);
        }

        var arena = new ArenaBounds(config.arenaSize);
        if (!BodyCollisions.Resolve(bodyPositions, bodySolid, config.playerRadius, arena)) return;

        for (int i = 0; i < bodyTransforms.Count; i++)
        {
            if (!bodySolid[i]) continue;

            Vector2 resolved = bodyPositions[i];
            IObstacleField obstacles = MovementRules.EffectiveObstacles(bodyStates[i], Obstacles);
            if (obstacles != null) resolved = arena.Clamp(obstacles.Resolve(resolved, config.playerRadius), config.playerRadius);

            bodyTransforms[i].position = new Vector3(resolved.x, resolved.y, bodyTransforms[i].position.z);
        }
    }

    void Awake()
    {
        if (config == null || player == null)
        {
            Debug.LogError("MatchBootstrap: config ya da player atanmamış.", this);
            enabled = false;
            return;
        }

        Random = config.CreateRandom();
        Shots = new ShotTracker(config, config.CreateRandom()); // Ayrı kaynak: zar ve bot sırası değişmesin
        AmmoBoxes = new AmmoBoxSpawner(config, config.CreateRandom());
        var arena = new ArenaBounds(config.arenaSize);

        // Arazi: haritayı üret, engelleri (oyuncu duvarları + haritadaki duvarlar) birleştir.
        int terrainSeed = config.terrainSeed != 0 ? config.terrainSeed : Random.Next(1, int.MaxValue);
        Terrain = new TerrainSim(config, terrainSeed, TerrainSim.ThemeFor(config, terrainSeed), new System.Random(Random.Next()));
        Obstacles = new CompositeObstacles(Walls, Terrain.SolidObstacles);
        BotObstacles = new CompositeObstacles(Walls, Terrain.AvoidingObstacles);
        gameObject.AddComponent<LooseItemPresenter>().Bind(LooseItems); // Yerdeki kapılmış eşyaların görüntüsü

        var states = new List<PlayerState>();
        var humanState = new PlayerState(0, Loc.T("player.you"), config.startingHealth); // "Sen" / "You": maç başındaki dilde
        states.Add(humanState);
        // Tek kişilikte botlar gerçek oyuncu gibi takma ad alır (maç tohumundan, tekrarsız, senin adınla çakışmaz).
        List<string> botNames = BotNameGenerator.ForSinglePlayer(config, config.botCount, Random.Next(), new[] { humanState.Name });
        for (int i = 1; i <= config.botCount; i++)
            states.Add(new PlayerState(i, botNames[i - 1], config.startingHealth, isBot: true));

        Match = new MatchState(states);
        foreach (PlayerState state in states)
        {
            PlayerState each = state;
            each.Health.Died += () => DeathEvents.Raise(each.Id, each.LastDeathCause); // Ölüm tekrarı ve ölüm bildirimi dinler
        }
        player.Bind(humanState);
        player.Bootstrap = this;
        player.Obstacles = Obstacles;
        player.transform.position = Terrain.NearestSafe(player.transform.position);
        avatars[humanState.Id] = player.transform;

        SpawnBots(states, arena);
    }

    void SpawnBots(List<PlayerState> states, ArenaBounds arena)
    {
        // Botlar arenanın içinde bir halka üzerine, eşit aralıklarla dizilir.
        float ringRadius = Mathf.Min(arena.HalfSize.x, arena.HalfSize.y) * 0.6f;

        for (int i = 1; i < states.Count; i++)
        {
            float angle = Mathf.PI * 2f * (i - 1) / Mathf.Max(1, config.botCount);
            Vector2 position = Terrain.NearestSafe(new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * ringRadius);

            var go = new GameObject(states[i].Name);
            go.transform.SetParent(transform, false);
            go.transform.position = position;

            Color color = Color.HSVToRGB((i - 1) / (float)Mathf.Max(1, config.botCount), 0.55f, 0.95f);

            // Her bot kendi rastgelelik akışını maçın ana üreticisinden türetir (sıra sabit, seed'li).
            var botRandom = new System.Random(Random.Next());
            var bot = go.AddComponent<BotController>();
            bot.Initialize(states[i], config, arena, botRandom, dangers, color);
            bot.Bootstrap = this;
            bots.Add(bot);
            bot.Obstacles = Obstacles;
            bot.VoluntaryObstacles = BotObstacles;
            avatars[states[i].Id] = go.transform;
        }
    }
}
