using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Global tehditleri sahnede yönetir: tehdit kelimesi kabul edilince <see cref="GlobalThreat"/> başlatır, her karede
/// ilerletir, çözüm alanlarını çizer, ekranın üstüne alarm yazar, etki anında ekranı parlatır ve botlara en yakın
/// boş sığınağı gösterir. Tehdit mantığı GlobalThreat'tedir; burası yalnızca bağlantı ve görüntü.
/// </summary>
public class ThreatDirector : MonoBehaviour, IRefugeProvider
{
    [SerializeField] GameConfig config;
    [SerializeField] MatchRunner runner;
    [SerializeField] MatchBootstrap bootstrap;
    [SerializeField] CreatureSpawner spawner;
    [SerializeField] Text banner;
    [SerializeField] Image flash;

    readonly List<GlobalThreat> threats = new List<GlobalThreat>();
    readonly Dictionary<SafeZone, GameObject> zoneViews = new Dictionary<SafeZone, GameObject>();
    readonly Dictionary<WeaponDrop, GameObject> dropViews = new Dictionary<WeaponDrop, GameObject>();
    readonly HashSet<WaveEffect> waveViews = new HashSet<WaveEffect>();
    RedLightView redLightView;
    TurnManager turns;
    ArenaBounds arena;
    System.Random random;
    float flashAlpha;
    System.Collections.Generic.List<WordEntry> cratePool; // Kutudan çıkabilecek silahlar (etiketten)

    void OnEnable()
    {
        if (config == null || runner == null || runner.Turns == null || bootstrap == null || banner == null || flash == null)
        {
            Debug.LogError("ThreatDirector: bir referans eksik (config, runner, bootstrap, banner, flash).", this);
            enabled = false;
            return;
        }

        turns = runner.Turns;
        arena = new ArenaBounds(config.arenaSize);
        random = new System.Random(runner.Random.Next());
        turns.WordPlayed += OnWordPlayed;
        cratePool = WeaponCrateRules.BuildPool(runner.Words != null ? runner.Words.Words : null);

        foreach (BotController bot in bootstrap.Bots)
            bot.Refuge = this;
        BindHouseProtection();

        banner.text = string.Empty;
        SetFlash(0f);
    }

    void OnDisable()
    {
        if (turns != null) turns.WordPlayed -= OnWordPlayed;
        foreach (GameObject view in zoneViews.Values)
            if (view != null) Destroy(view);
        zoneViews.Clear();
        foreach (GameObject view in dropViews.Values)
            if (view != null) Destroy(view);
        dropViews.Clear();
    }

    void OnWordPlayed(PlayerState writer, WordEntry word)
    {
        if (word == null || word.category != WordEntry.CategoryThreat || word.scope != WordEntry.ScopeGlobal) return;

        BindHouseProtection();
        var threat = new GlobalThreat(word, writer, config, arena, bootstrap, new System.Random(random.Next()), spawner,
                                       bootstrap.Terrain != null ? (System.Func<Vector2, bool>)bootstrap.Terrain.IsBlocked : null,
                                       runner.Words != null ? (System.Func<string, WordEntry>)runner.Words.FindById : null,
                                       bootstrap.Walls, cratePool); // Labirent duvarları, silah kutuları
        threat.Teleport = bootstrap.Teleport; // Kırmızı ışık yarışı: herkes pistin başına
        threat.SuspendTerrain = suspended => { if (bootstrap.Terrain != null) bootstrap.Terrain.Suspended = suspended; };
        threat.Zones.Added += CreateZoneView;
        threat.Zones.Removed += DestroyZoneView;
        threat.Weapons.Removed += DestroyDropView;
        threat.Weapons.PickedUp += (drop, player) => GameAudio.Play(SoundId.Shield);
        // Ekran parlaması yalnızca çözüm alanı olan (sığınılan) tehditlerde; meteor yağmuru yavaş yavaş başlar.
        if (ThreatSpec.HasZones(word) || ThreatSpec.HasWeaponDrops(word)) threat.Impacted += () => OnImpact(word);

        // Alanlar kurucuda eklendi; abone olmadan önce eklenenlerin görüntüsü burada çıkar.
        foreach (SafeZone zone in threat.Zones.Zones) CreateZoneView(zone);
        foreach (WeaponDrop drop in threat.Weapons.Drops) CreateDropView(drop);

        threats.Add(threat);
    }

    /// <summary>
    /// Sığınak evleri tehdit sürerken boss tarafından yıkılmasın, çözüm alanındakine yerdeki ateş işlemesin
    /// (arazi bu soruları buraya sorar).
    /// </summary>
    void BindHouseProtection()
    {
        TerrainSim terrain = bootstrap.Terrain;
        if (terrain != null) terrain.IsHouseProtected = house => RefugeFinder.IsHouseRefuge(threats, terrain.Map, house);
        if (terrain != null) terrain.Hazards.IsSheltered = player => RefugeFinder.IsSheltered(threats, player); // Mağaradakine yerdeki ateş işlemez
    }

    void Update()
    {
        for (int i = threats.Count - 1; i >= 0; i--)
        {
            threats[i].Tick(Time.deltaTime);
            if (threats[i].Phase == ThreatPhase.Finished) threats.RemoveAt(i);
        }

        CreateEffectViews();
        UpdateRedLight();
        UpdateBanner();

        if (flashAlpha > 0f) SetFlash(Mathf.Max(0f, flashAlpha - Time.deltaTime * 1.5f));
    }

    /// <summary>Etkinleşen dalgalar için (bir kez) görüntü oluşturur.</summary>
    void CreateEffectViews()
    {
        foreach (GlobalThreat threat in threats)
        {
            foreach (IThreatEffect effect in threat.Effects)
            {
                if (effect is WaveEffect wave && wave.IsActive && waveViews.Add(wave))
                {
                    var go = new GameObject("Dalga görüntüsü");
                    go.transform.SetParent(transform, false);
                    go.AddComponent<WaveView>().Initialize(wave, arena);
                }
            }
        }
    }

    /// <summary>Süren kırmızı ışık yarışını (pist, lamba-robot, bitiş çizgisi) çizer; yoksa gizler.</summary>
    void UpdateRedLight()
    {
        FreezeWatchEffect game = null;
        foreach (GlobalThreat threat in threats)
            foreach (IThreatEffect effect in threat.Effects)
                if (effect is FreezeWatchEffect watch && watch.IsActive) game = watch;

        if (game == null && redLightView == null) return;
        if (redLightView == null) redLightView = RedLightView.Create(transform, arena, config);
        redLightView.Show(game != null ? game.Light : LightPhase.None, game?.Track);
    }

    /// <summary>En acil uyarıyı (etkinleşmeye en az süresi kalan) ekranın üstüne yazar.</summary>
    void UpdateBanner()
    {
        GlobalThreat urgent = null;
        foreach (GlobalThreat threat in threats)
        {
            // Uyarıdaki tehditler; ayrıca yaratık/gölge tehditleri (meteor, sürü, ejderha) etkisi sürerken hatırlatılır.
            bool activeAndRunning = threat.Phase == ThreatPhase.Active && !threat.EffectsFinished;
            if (threat.Phase != ThreatPhase.Warning && !activeAndRunning) continue;
            if (urgent == null || threat.WarningLeft < urgent.WarningLeft) urgent = threat;
        }

        // Yeni tehdit uyarısı "punch" ile girer, bitince yukarı kayarak çıkar (bkz. PunchText).
        string alarm = urgent != null ? ThreatText.GetAlarm(urgent.Word, Mathf.CeilToInt(urgent.WarningLeft)) : string.Empty;
        PunchText.Of(banner).Set(alarm, urgent != null ? urgent.Word.id : null);

        ReportAtmosphere();
    }

    /// <summary>
    /// Tehdidin havası: teması olan tehditler arasından en ilerlemiş olanı (uyarı süresi en çok dolmuş ya da etkisi süren)
    /// ekranı temanın rengine boyar, parçacık çıkarır. Temasız bir tehdit (sürü) aynı anda olsa da hava kaybolmaz.
    /// </summary>
    void ReportAtmosphere()
    {
        GlobalThreat best = null;
        float bestProgress = -1f;
        foreach (GlobalThreat threat in threats)
        {
            if (string.IsNullOrEmpty(threat.Word.fx)) continue;
            bool activeAndRunning = threat.Phase == ThreatPhase.Active && !threat.EffectsFinished;
            if (threat.Phase != ThreatPhase.Warning && !activeAndRunning) continue;

            float total = threat.Word.stats != null ? threat.Word.stats.warningSeconds : 0f;
            float progress = threat.Phase == ThreatPhase.Warning && total > 0f ? 1f - threat.WarningLeft / total : 1f;
            if (progress > bestProgress) { best = threat; bestProgress = progress; }
        }
        if (best != null) ThreatAtmosphere.Instance?.Report(best.Word.fx, bestProgress);
    }

    void OnImpact(WordEntry word)
    {
        ThreatAtmosphere atmosphere = ThreatAtmosphere.Instance;
        if (atmosphere != null && !string.IsNullOrEmpty(word.fx))
        {
            atmosphere.Impact(word.fx);
            flashColor = atmosphere.FlashColor;
        }
        else flashColor = Color.white;
        SetFlash(0.85f);
    }

    Color flashColor = Color.white;

    void SetFlash(float alpha)
    {
        flashAlpha = alpha;
        flash.color = new Color(flashColor.r, flashColor.g, flashColor.b, alpha);
    }

    void CreateZoneView(SafeZone zone)
    {
        var go = new GameObject("Çözüm: " + ThreatText.GetZoneName(zone.Type));
        go.transform.SetParent(transform, false);
        go.AddComponent<SafeZoneView>().Initialize(zone);
        zoneViews[zone] = go;
    }

    void CreateDropView(WeaponDrop drop)
    {
        var go = new GameObject("Çözüm: " + ThreatText.GetZoneName(drop.IsCrate ? ThreatSpec.CratesType : ThreatSpec.WeaponsType));
        go.transform.SetParent(transform, false);
        if (drop.IsCrate) go.AddComponent<WeaponCrateView>().Initialize(drop); // Paraşütle inen silah kutusu
        else go.AddComponent<WeaponDropView>().Initialize(drop);
        dropViews[drop] = go;
    }

    void DestroyDropView(WeaponDrop drop)
    {
        if (dropViews.TryGetValue(drop, out GameObject view))
        {
            if (view != null) Destroy(view);
            dropViews.Remove(drop);
        }
    }

    void DestroyZoneView(SafeZone zone)
    {
        if (zoneViews.TryGetValue(zone, out GameObject view))
        {
            if (view != null) Destroy(view);
            zoneViews.Remove(zone);
        }
    }

    /// <summary>Şu an haritada çözüm alanı (sığınak, kule, mağara, ev) ya da yerde silah var mı? Kamera bu sırada tüm arenayı gösterir.</summary>
    public bool HasZones
    {
        get
        {
            foreach (GlobalThreat threat in threats)
            {
                if (threat.Zones.Zones.Count > 0 || threat.Weapons.Drops.Count > 0) return true;
                foreach (IThreatEffect effect in threat.Effects)
                    if (effect is FreezeWatchEffect race && race.IsActive) return true; // Yarışta bütün pist görünsün
            }
            return false;
        }
    }

    /// <summary>Oyuncu herhangi bir tehdidin çözüm alanında şu an korunuyor mu?</summary>
    public bool IsSheltered(PlayerState player)
    {
        return RefugeFinder.IsSheltered(threats, player);
    }

    /// <summary>
    /// Botun sığınacağı yeri verir: zaten içinde olduğu alan varsa orada kalır, yoksa en yakın boş alana gider.
    /// Etkinlik bittiyse (alan kalkınca) false döner.
    /// </summary>
    public bool TryGetRefuge(PlayerState player, Vector2 position, out Vector2 point)
    {
        return RefugeFinder.TryGetRefuge(threats, player, position, out point)
            || RefugeFinder.TryGetLooseItem(bootstrap != null ? bootstrap.LooseItems : null, player, position, config.botLooseItemRange, out point); // Yerdeki eşya
    }
}
