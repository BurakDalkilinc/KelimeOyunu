using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Bir yaratığın oyun mantığı: hedefini kovalar, değince hasar verir, süresi bitince kaybolur.
/// Düz C# sınıfı; ekrandaki görüntüsü <see cref="CreatureView"/>'dadır. Davranış farkları etiketlerden gelir
/// (bkz. <see cref="TagRegistry"/>), kelime adına özel kod yoktur.
/// İki özel hâli vardır: hedefi olmayan yaratık (bilinmeyen kelimenin "???" yaratığı) zararsızdır ve gezinir;
/// "anında vuran" yaratık (instant) koşmaz, yerinde uyarı verip alanındaki herkese vurur.
/// </summary>
public class CreatureModel
{
    readonly ArenaBounds arena;
    float hitCooldownLeft;
    float retreatLeft;
    float strikeWarningSeconds;
    float strikeWarningLeft;

    /// <summary>Yaratığı doğuran kelime; bilinmeyen kelimenin "???" yaratığında null.</summary>
    public WordEntry Word { get; }

    /// <summary>Yaratığı doğuran kelimeyi yazan oyuncu (ölüm nedeni için); bilinmiyorsa <see cref="DamageCause.NoSource"/>.</summary>
    public int SummonerId { get; set; } = DamageCause.NoSource;

    /// <summary>
    /// Bu yaratığın verdiği hasarın nedeni: mermide atan oyuncu ve silah, yaratıkta yazan oyuncu ve kelime.
    /// </summary>
    public DamageCause Cause => IsProjectile
        ? new DamageCause(DamageKind.Bullet, Word?.id, Owner != null ? Owner.Id : SummonerId)
        : new DamageCause(DamageKind.Creature, Word?.id, SummonerId);

    /// <summary>Kovaladığı oyuncu; "???" yaratığında null.</summary>
    public PlayerState Target { get; private set; }

    public Vector2 Position { get; private set; }

    /// <summary>Saniyedeki hız (birim). Değeri kelimenin "stats.speed" değeri verir.</summary>
    public float Speed { get; set; }

    /// <summary>Vuruş başına giden can. 0 ise zararsızdır.</summary>
    public int Damage { get; set; }

    /// <summary>Temas yarıçapı (birim). Anında vuran yaratıkta vuruş alanının yarıçapıdır.</summary>
    public float Radius { get; set; }

    /// <summary>Kalan ömür (sn). 0'a inince yaratık kaybolur.</summary>
    public float LifeLeft { get; private set; }

    /// <summary>
    /// true ise süresi bitene kadar tekrar tekrar vurur (zombi gibi); false ise bir vuruştan sonra kaybolur.
    /// "undead" ve "predator" etiketleri bunu açar.
    /// </summary>
    public bool Persistent { get; set; }

    /// <summary>
    /// 0'dan büyükse yaratık her vuruştan sonra bu kadar saniye hedeften uzaklaşır, sonra tekrar saldırır
    /// ("vur-kaç"). "predator" etiketi ayarlar.
    /// </summary>
    public float RetreatAfterHitSeconds { get; set; }

    /// <summary>
    /// 0'dan büyükse yaratık ömrünün son bu kadar saniyesinde sıkılıp hedeften uzaklaşır ve vurmaz.
    /// "predator" etiketi ayarlar.
    /// </summary>
    public float LeaveBeforeEndSeconds { get; set; }

    /// <summary>
    /// 0'dan büyükse vurduğu oyuncuyu kendinden uzağa bu kadar birim fırlatır. Hasarı olmasa da fırlatır.
    /// "knockback" etiketi ayarlar.
    /// </summary>
    public float KnockbackDistance { get; set; }

    /// <summary>
    /// 0'dan büyükse vurduğu oyuncuyu bu kadar saniye yavaşlatır (hasarı olmasa da). "slowdown" etiketi ayarlar.
    /// </summary>
    public float SlowSeconds { get; set; }

    /// <summary>Yavaşlatılan oyuncunun hız çarpanı (0.5 = yarı hız). "slowdown" etiketi ayarlar.</summary>
    public float SlowMultiplier { get; set; } = 1f;

    /// <summary>
    /// 0'dan büyükse yaratık "anında vuran"dır: koşmaz, bu kadar saniye uyarı verir, sonra yarıçapındaki herkese vurur.
    /// "instant" etiketi ayarlar. Değer atanınca uyarı sayacı baştan başlar.
    /// </summary>
    public float StrikeWarningSeconds
    {
        get => strikeWarningSeconds;
        set
        {
            strikeWarningSeconds = Mathf.Max(0f, value);
            strikeWarningLeft = strikeWarningSeconds;
        }
    }

    /// <summary>"area" etiketi bunu açar: etki hedefe temasla değil, yaratığın yarıçapındaki herkese uygulanmak ister.</summary>
    public bool AreaRequested { get; set; }

    /// <summary>Alan yaratığında, alandan çıkan oyuncuda etkinin ne kadar süre daha kalacağı (sn).</summary>
    public float AreaLingerSeconds { get; set; }

    /// <summary>
    /// Sürekli alan yaratığı mı (ör. yağmur bulutu)? Hedefi yavaşça takip eder ve yarıçapındaki herkesi etkiler.
    /// Anında vuran yaratıklar zaten alan vuruşu yaptığı için bunlarda "area" bir şey değiştirmez.
    /// Alanın uygulayacağı bir etki de olmalı (şimdilik yavaşlatma); etkisiz alan yaratığı eski temas davranışında kalır.
    /// </summary>
    public bool IsArea => AreaRequested && !IsStrike && (SlowSeconds > 0f || BurnsArea);

    /// <summary>
    /// 0'dan büyükse anında vuran yaratık hedefin üstüne değil, onun bu kadar yanına yerleştirilir (birim).
    /// "explosive" etiketi ayarlar.
    /// </summary>
    public float PlacementOffset { get; set; }

    /// <summary>
    /// Çözüm alanındaki (ev, mağara...) korunanlara vurulmasını engelleyen kaynak. null ise herkese vurabilir.
    /// Sürü saldırısı gibi tehdit yaratıkları için tehdit tarafından atanır.
    /// </summary>
    public IProtection Protection { get; set; }

    /// <summary>Oyuncu bu yaratığa karşı korunuyor mu?</summary>
    bool IsProtectedFromThis(PlayerState player) => Protection != null && Protection.IsProtected(player.Id);

    /// <summary>true ise sürekli alanı ateş püskürtür: yarıçapındaki herkese aralıklarla hasar verir. "fire" etiketi açar.</summary>
    public bool BurnsArea { get; set; }

    /// <summary>
    /// Haritadaki tahtaları tutuşturur mu? Uyarı alanı vuranlar (Ateş) vurunca bir kez, sürekli ateş püskürtenler (Ejderha)
    /// yarıçaplarında sürekli tutuşturur. Yangını <see cref="TerrainSim"/> yürütür.
    /// </summary>
    public bool IgnitesTerrain { get; set; }

    /// <summary>
    /// true ise vuruşu (patlama, tuzak, mermi) hasar işlediği oyuncuyu tutuşturur ve kömürleştirir; haritayı yakmaz.
    /// "explosive" etiketi açar (patlamada yanan oyuncu, ölürse kömürleşmiş ceset olarak düşer).
    /// </summary>
    public bool IgnitesPlayersOnHit { get; set; }

    /// <summary>Vuruşu hasar işlediği oyuncuyu tutuşturur mu? ("ignite"/"fire" ya da "explosive".)</summary>
    bool HitIgnites => IgnitesTerrain || IgnitesPlayersOnHit;

    /// <summary>Bu yaratığın şimdiye kadar yaptığı vuruş sayısı (saldırı animasyonu için; ağda da gönderilir).</summary>
    public int AttackCount { get; private set; }

    /// <summary>Ateşli yaratığın (ejderha, ateş) vurduğunu tutuşturma süresi ve kömürleştirme miktarı (fabrika ayardan doldurur).</summary>
    public float BurnSecondsOnHit { get; set; } = 2.5f;
    public float CharPerHit { get; set; } = 0.35f;

    /// <summary>Ateşin aynı oyuncuya iki hasarı arasındaki süre (sn). "fire" etiketi GameConfig'ten ayarlar.</summary>
    public float AreaDamageIntervalSeconds { get; set; } = 1f;

    /// <summary>true ise sürekli alan yaratığı hedefi elenince başka hayattaki bir oyuncuya geçer (ejderha); değilse kaybolur.</summary>
    public bool RetargetsWhenTargetDies { get; set; }

    /// <summary>
    /// true ise yaratık her zaman en yakınındaki oyuncuyu hedefler (hedefi ölünce de en yakına geçer). Tehdit yaratıkları
    /// (zombi sürüsü, ejderha) bunu kullanır. <see cref="Locator"/> gerekir.
    /// </summary>
    public bool TargetsNearest { get; set; }

    /// <summary>Oyuncuların konumunu veren kaynak; en yakın hedefi seçmek için. null ise hedef değişmez.</summary>
    public IPlayerLocator Locator { get; set; }

    /// <summary>Başka bir oyuncu hedeften bu kadar daha yakın olunca yaratık ona geçer (sürekli kararsız kalmasın).</summary>
    public const float NearestSwitchMargin = 1.0f;

    float areaClock;
    readonly System.Collections.Generic.Dictionary<int, float> nextBurnAt = new System.Collections.Generic.Dictionary<int, float>();

    /// <summary>true ise yaratık gökten düşer (ör. meteor): gölge olarak görünür, geri sayım yazısı gösterilmez. "sky" etiketi açar.</summary>
    public bool IsSky { get; set; }

    /// <summary>true ise ekranda fitilin kalan saniyesi yazılır (geri sayım). "explosive" etiketi açar.</summary>
    public bool ShowsCountdown { get; set; }

    /// <summary>Anında vuran yaratığın vuruşuna kalan süre (sn). Vuruş yapıldıysa ya da vuran değilse 0.</summary>
    public float StrikeWarningLeft => IsStrike && !HasStruck ? Mathf.Max(0f, strikeWarningLeft) : 0f;

    /// <summary>
    /// true ise yaratık bir tuzaktır: yerinde bekler, yarıçapına giren herkesi (hedef olsun olmasın) etkiler ve bir kez
    /// tetiklenince kaybolur. "trap" etiketi açar. Botlar tuzakları görmez, onlardan kaçmaz.
    /// </summary>
    public bool IsTrap { get; set; }

    /// <summary>
    /// true ise yaratık uçar (ör. Arı). Uçan yaratık, uçan oyunculara da vurabilir; uçmayanlar uçan oyunculara vuramaz.
    /// "flying" etiketi açar.
    /// </summary>
    public bool IsFlying { get; set; }

    /// <summary>
    /// true ise yaratık bir mıknatıstır: koşmaz, bulunduğu noktaya hedefi çeker (süresi bitene kadar).
    /// "pull" etiketi açar. Botlar için tehlike alanı değildir (etkisi yalnızca hedefedir).
    /// </summary>
    public bool IsPull { get; set; }

    /// <summary>
    /// true ise yaratık bir sığınaktır (ör. kapibara): kımıldamaz, itilemez, zarar vermez; <see cref="SanctuaryRadius"/>
    /// içindeki oyunculara hasar işlemez. "sanctuary" etiketi açar. Arenanın ortasına oturur.
    /// </summary>
    public bool IsSanctuary { get; set; }

    /// <summary>Sığınağın güvenli alan yarıçapı (birim; oyuncunun merkezi bu daireye girince korunur).</summary>
    public float SanctuaryRadius { get; set; }

    /// <summary>
    /// true ise yaratık yaşadıkça herkesi açığa çıkarır: görünmezlik ve kılık işlemez, yerler ekranda işaretlenir
    /// (ör. casus kuşlar). "reveal" etiketi açar.
    /// </summary>
    public bool Reveals { get; set; }

    // ---- Hırsız ("thief": simitçi martı) ----

    /// <summary>Elinde eşya olan en yakın oyuncuya dalıp silahını/kalkanını/aracını kapan yaratık mı? "thief" etiketi açar.</summary>
    public bool IsThief { get; set; }

    /// <summary>Kaptığı eşya (yoksa null). Yaratık vurulursa yere düşer (bkz. <see cref="ThiefRules.DropLoot"/>).</summary>
    public CarriedItem Carried { get; set; }

    /// <summary>Hedefi değiştirir (hırsız elinde eşya olana yönelir). Hayatta olmayan oyuncuya geçmez.</summary>
    public void Retarget(PlayerState target)
    {
        if (target == null || !target.IsAlive || IsFinished) return;
        Target = target;
        CancelPounce();
    }

    /// <summary>Kapıp kaçar: <paramref name="seconds"/> içinde hedeften uzaklaşıp kaybolur (bu sırada kimseye dokunmaz).</summary>
    public void BeginEscape(float seconds)
    {
        if (IsFinished) return;
        float s = Mathf.Max(0.05f, seconds);
        LeaveBeforeEndSeconds = s;
        LimitLife(s);
    }

    // ---- Kurucu ("builder": bober) ----

    /// <summary>Oyuncuların önüne kütük duvar diken yaratık mı? "builder" etiketi açar.</summary>
    public bool IsBuilder { get; set; }

    /// <summary>Kurucunun duvarları koyduğu yer (sahne ya da ağ simülasyonu bağlar). Yoksa duvar dikemez.</summary>
    public WallField WallSink { get; set; }

    /// <summary>Kurucunun sıradaki duvara kadar beklediği süre (sn).</summary>
    public float BuildCooldownLeft { get; set; }

    /// <summary>Kurucunun diktiği duvar sayısı.</summary>
    public int WallsBuilt { get; set; }

    // ---- Karıştırıcı ("shuffle": ohio) ----

    /// <summary>Haritadaki yaratıkları süre boyunca başka yaratıklara dönüştüren (kendisi kımıldamayan) yaratık mı? "shuffle" açar.</summary>
    public bool IsShuffler { get; set; }

    /// <summary>Dönüşüm havuzu (sahne/ağ bağlar: global olmayan kovalayan yaratık kelimeleri).</summary>
    public System.Collections.Generic.IReadOnlyList<WordEntry> ShufflePool { get; set; }

    /// <summary>Sıradaki karıştırmaya kalan süre (sn).</summary>
    public float ShuffleCooldownLeft { get; set; }

    /// <summary>Karıştırıcının rastgele sayıları (aynı tohum → aynı dönüşümler).</summary>
    public System.Random ShuffleRandom { get; set; }

    /// <summary>Karıştırıcının dönüştürdüğü yaratıklar (süre bitince eski hâllerine döner).</summary>
    public readonly System.Collections.Generic.List<CreatureModel> Shuffled = new System.Collections.Generic.List<CreatureModel>();

    /// <summary>Şu an büründüğü yaratığın kelimesi (ohio); yoksa null. Görüntü ve hız buna göre.</summary>
    public WordEntry Disguise { get; private set; }

    /// <summary>Görünen kelime: kılık varsa o, yoksa kendi kelimesi (çizim ve ağdaki kimlik).</summary>
    public WordEntry ShownWord => Disguise ?? Word;

    float speedBeforeDisguise;

    /// <summary>
    /// Başka bir yaratığa bürünür: görüntüsü o kelime olur, hızı o kelimenin hızına göre ölçeklenir
    /// (kendi hızının <paramref name="minScale"/>-<paramref name="maxScale"/> katı arası).
    /// </summary>
    public void PutOnDisguise(WordEntry disguise, float minScale, float maxScale)
    {
        if (disguise == null || IsFinished) return;
        if (Disguise == null) speedBeforeDisguise = Speed;
        Disguise = disguise;

        float own = Word?.stats != null ? Word.stats.speed : 0f;
        float other = disguise.stats != null ? disguise.stats.speed : 0f;
        float scale = own > 0.01f && other > 0.01f ? Mathf.Clamp(other / own, minScale, maxScale) : 1f;
        Speed = speedBeforeDisguise * scale;
    }

    /// <summary>Yerinde duran yaratığın (karıştırıcı) ömrünü ilerletir; süre dolunca biter.</summary>
    public void Age(float deltaSeconds)
    {
        if (IsFinished) return;
        LifeLeft -= Mathf.Max(0f, deltaSeconds);
        if (LifeLeft <= 0f) IsFinished = true;
    }

    /// <summary>Kılığı çıkarır: eski görüntüsüne ve hızına döner.</summary>
    public void TakeOffDisguise()
    {
        if (Disguise == null) return;
        Disguise = null;
        Speed = speedBeforeDisguise;
    }

    /// <summary>Çekme gücü (birim/sn). "pull" etiketi kelimenin "stats.pullForce" değerinden ayarlar.</summary>
    public float PullForce { get; set; }

    /// <summary>Çekme etkisinin, mıknatıs kaybolunca ne kadar süre daha kalacağı (sn).</summary>
    public float PullLingerSeconds { get; set; }

    /// <summary>Hedefin yakınına yerleştirilen türden mi (anında vuran ya da tuzak)? Mesafeyi <see cref="PlacementOffset"/> belirler.</summary>
    public bool PlacesNearTarget => IsStrike || IsTrap;

    /// <summary>Anında vuran yaratık mı?</summary>
    public bool IsStrike => strikeWarningSeconds > 0f;

    /// <summary>Anında vuran yaratık vuruşunu yaptı mı?</summary>
    public bool HasStruck { get; private set; }

    /// <summary>Uyarının ne kadarı doldu (0 → 1). Vuruş yapılınca 1'dir. Anında vuran olmayanda 0.</summary>
    public float StrikeProgress
    {
        get
        {
            if (!IsStrike) return 0f;
            if (HasStruck) return 1f;
            return Mathf.Clamp01(1f - strikeWarningLeft / strikeWarningSeconds);
        }
    }

    /// <summary>En son temas vuruşunun fırlatma bilgisi (<see cref="Tick"/> true döndürdüğünde geçerlidir).</summary>
    public CreatureHit LastHit { get; private set; }

    public bool IsFinished { get; private set; }

    /// <summary>
    /// Yaratığın hareketini sınırlayan engeller (duvarlar). Uçan yaratıklar ve sürekli alanlar (bulut) engellerden geçer.
    /// null ise engel yoktur.
    /// </summary>
    public IObstacleField Obstacles { get; set; }

    /// <summary>Ömrünün sonunda sıkılıp gidiyor mu? (Bu sırada vurmaz.)</summary>
    public bool IsLeaving => !IsFinished && LeaveBeforeEndSeconds > 0f && LifeLeft <= LeaveBeforeEndSeconds;

    /// <summary>Vurduktan sonra geri çekiliyor mu? (Bu sırada vurmaz.)</summary>
    public bool IsRetreating => retreatLeft > 0f;

    /// <summary>
    /// Zarar verebilir mi? Anında vuran yaratık vuruşunu yaptıktan sonra artık tehlike değildir.
    /// </summary>
    public bool IsDangerous => !IsFinished && Damage > 0 && Target != null && !(IsStrike && HasStruck);

    /// <summary>
    /// Oyuncuya herhangi bir zarar ya da engel verebilir mi (hasar, fırlatma ya da yavaşlatma)? Botlar bunlardan kaçar.
    /// Anında vuran yaratık vuruşunu yaptıktan sonra artık zararlı değildir.
    /// </summary>
    public bool IsHarmful => !IsFinished && Target != null && !IsTrap && !IsPull // Botlar tuzakları ve mıknatısı görmez
                             && (Damage > 0 || KnockbackDistance > 0f || SlowSeconds > 0f)
                             && !(IsStrike && HasStruck);

    public CreatureModel(WordEntry word, PlayerState target, Vector2 position, float speed, int damage,
                         float radius, float life, ArenaBounds arena)
    {
        this.arena = arena ?? throw new System.ArgumentNullException(nameof(arena));
        Word = word;
        Target = target;
        Position = arena.Clamp(position, 0f);
        Speed = Mathf.Max(0f, speed);
        Damage = Mathf.Max(0, damage);
        Radius = Mathf.Max(0.01f, radius);
        LifeLeft = Mathf.Max(0f, life);
        IsFinished = LifeLeft <= 0f;
    }

    // ---- Boss ----

    /// <summary>Can barlı dev mi? ("boss" etiketi.) Oyuncular Boşluk ile vurarak öldürür.</summary>
    public bool IsBoss { get; private set; }

    public int BossHealth { get; private set; }
    public int BossMaxHealth { get; private set; }

    /// <summary>Yürürken değdiği ev duvarlarını yıkar mı? ("boss" etiketi açar; kural <see cref="HouseDamage"/>'da.)</summary>
    public bool BreaksHouses { get; set; }

    /// <summary>Boss'a en son vuran oyuncu.</summary>
    public PlayerState LastBossHitter { get; private set; }

    /// <summary>Yaratığı <paramref name="health"/> canlı bir boss yapar.</summary>
    public void MakeBoss(int health)
    {
        IsBoss = true;
        BossMaxHealth = Mathf.Max(1, health);
        BossHealth = BossMaxHealth;
    }

    /// <summary>
    /// Mermiyle vurulabilen, can barlı tehdit yaratığı mı? ("shootable": ejderha, anka kuşu, ateş devi.) Boss gibi kovalamaz,
    /// ev yıkmaz; yalnızca mermi canını düşürür, bitiren boss ödülü alır. Canı <see cref="BossHealth"/>'te tutulur.
    /// </summary>
    public bool IsShootable { get; private set; }

    /// <summary>Üstünde can yazısı olan yaratık mı (boss ya da vurulabilen tehdit)?</summary>
    public bool HasHealthBar => IsBoss || IsShootable;

    /// <summary>Yaratığı <paramref name="health"/> canlı, mermiyle vurulabilen bir tehdit yapar.</summary>
    public void MakeShootable(int health)
    {
        IsShootable = true;
        BossMaxHealth = Mathf.Max(1, health);
        BossHealth = BossMaxHealth;
    }

    /// <summary>Boss'a (ya da vurulabilen tehdide) vurur; canı biterse ölür (kaybolur) ve true döner.</summary>
    public bool TakeBossHit(PlayerState hitter, int damage)
    {
        if (!HasHealthBar || IsFinished || damage <= 0) return false;

        BossHealth = Mathf.Max(0, BossHealth - damage);
        LastBossHitter = hitter;
        if (BossHealth > 0) return false;

        IsFinished = true;
        return true;
    }

    float bossDecayCarry;

    /// <summary>
    /// Boss zamanla erir (Brawl Stars "Big Game" gibi): canı saniyede en çok canının <paramref name="percentPerSecond"/>
    /// yüzdesi kadar düşer, kesirler birikir. Eriyerek biterse kaybolur ve true döner (bitiren yok, ödül yok).
    /// Yalnızca boss'lar erir; vurulabilir tehditlerin zaten süresi var.
    /// </summary>
    public bool DecayBoss(float deltaSeconds, float percentPerSecond)
    {
        if (!IsBoss || IsFinished || percentPerSecond <= 0f || deltaSeconds <= 0f) return false;

        bossDecayCarry += BossMaxHealth * percentPerSecond / 100f * deltaSeconds;
        int loss = Mathf.FloorToInt(bossDecayCarry);
        if (loss <= 0) return false;

        bossDecayCarry -= loss;
        BossHealth = Mathf.Max(0, BossHealth - loss);
        if (BossHealth > 0) return false;

        IsFinished = true;
        return true;
    }

    // ---- Öldürülebilir sürü üyesi ("killable") ----

    /// <summary>Tek mermiyle ya da itişle ölen yaratık mı? ("killable" etiketi: anahtar istilasının anahtarları.)</summary>
    public bool IsKillable { get; set; }

    /// <summary>Bir oyuncu tarafından öldürüldü mü? (Süresi bitip gitmekten ayrı; ekranda parçalanır.)</summary>
    public bool WasKilled { get; private set; }

    /// <summary>Öldüren oyuncu; öldürülmediyse null.</summary>
    public PlayerState Killer { get; private set; }

    /// <summary>Öldürülebilir yaratığı öldürür (kaybolur). Öldürdüyse true.</summary>
    public bool Kill(PlayerState killer)
    {
        if (!IsKillable || IsFinished) return false;

        WasKilled = true;
        Killer = killer;
        IsFinished = true;
        return true;
    }

    // ---- Mermi (silah) ----

    /// <summary>Mermiyi atan oyuncu (ona değmez). Mermi değilse null.</summary>
    public PlayerState Owner { get; private set; }

    /// <summary>Merminin hızı ve yönü (birim/sn).</summary>
    public Vector2 Velocity { get; private set; }

    /// <summary>Düz uçan bir mermi mi? (Silah kelimesinin atışı.)</summary>
    public bool IsProjectile { get; private set; }

    /// <summary>Merminin öldürdüğü yaratık (öldürmediyse null).</summary>
    public CreatureModel KilledCreature { get; private set; }

    /// <summary>Mermi bir yaratığa (anahtar, ejderha) değdi mi (öldürmese de)? İsabet işareti için.</summary>
    public bool StruckCreature { get; private set; }

    /// <summary>Mermi hiçbir şeye değmeden menzilinin sonuna vardı mı? (Ok yere saplanır.)</summary>
    public bool ProjectileSpent { get; private set; }

    /// <summary>
    /// Kutu silahının mermisi: oyuncuya can götürmez, onu bu kadar birim geri iter (0 ise normal mermi, hasar verir).
    /// Tehdide (vurulabilen yaratık) yine tam hasar verir. Bkz. <see cref="WeaponCrateRules"/>.
    /// </summary>
    public float PlayerPushDistance { get; set; }

    /// <summary>Mermi boss'a hasarının bu katı kadar işler (<see cref="GameConfig.bossBulletDamageFactor"/>; mermiyi kuran doldurur).</summary>
    public float BossBulletDamageFactor { get; set; } = 1f;

    /// <summary>Merminin boss'a verdiği hasar: hasar × çarpan, yuvarlanır, en az 1 (çarpan 0 ise 0: işlemez).</summary>
    public static int BossBulletDamage(int damage, float factor)
    {
        if (factor <= 0f || damage <= 0) return 0;
        return Mathf.Max(1, Mathf.RoundToInt(damage * factor));
    }

    /// <summary>Yaratığı mermiye çevirir: <paramref name="velocity"/> ile düz uçar, <paramref name="owner"/>'a değmez.</summary>
    public void MakeProjectile(PlayerState owner, Vector2 velocity)
    {
        Owner = owner;
        Velocity = velocity;
        IsProjectile = true;
    }

    /// <summary>
    /// Mermiyi ilerletir: küçük adımlarla uçar; duvara ya da arena kenarına değince kaybolur, değdiği ilk hayattaki rakibe
    /// hasar verip kaybolur (uçanlara değmez). <paramref name="creatures"/> verilirse değdiği öldürülebilir yaratığı
    /// ("killable") öldürüp kaybolur (<see cref="KilledCreature"/>). Vurduğu oyuncuyu döndürür, yoksa null.
    /// </summary>
    public PlayerState TickProjectile(float deltaSeconds, IPlayerLocator world, float playerRadius,
                                      IEnumerable<CreatureModel> creatures = null)
    {
        if (IsFinished || !IsProjectile) return null;

        float dt = Mathf.Max(0f, deltaSeconds);
        LifeLeft -= dt;

        Vector2 travel = Velocity * dt;
        int steps = Mathf.Max(1, Mathf.CeilToInt(travel.magnitude / 0.2f));
        for (int i = 0; i < steps; i++)
        {
            Vector2 next = Position + travel / steps;
            bool blocked = !arena.Contains(next)
                           || (Obstacles != null && (Obstacles.Resolve(next, Radius) - next).sqrMagnitude > 0.000001f);
            if (blocked)
            {
                IsFinished = true;
                return null;
            }

            Position = next;
            CreatureModel prey = FindKillableVictim(creatures);
            if (prey != null)
            {
                // Vurulabilen tehdit (ejderha) merminin hasarı kadar can kaybeder; boss bunun bir kısmını (yarısını) alır;
                // öldürülebilir sürü üyesi tek mermide ölür.
                bool killed = prey.IsShootable ? prey.TakeBossHit(Owner, Mathf.Max(1, Damage))
                            : prey.IsBoss ? prey.TakeBossHit(Owner, BossBulletDamage(Damage, BossBulletDamageFactor))
                            : prey.Kill(Owner);
                if (killed) KilledCreature = prey;
                StruckCreature = true;
                IsFinished = true;
                return null;
            }

            PlayerState hit = FindProjectileVictim(world, playerRadius);
            if (hit != null)
            {
                if (PlayerPushDistance > 0f) LastHit = new CreatureHit(hit, Velocity.normalized * PlayerPushDistance); // Kutu silahı: yalnızca iter
                else HitPlayer(hit); // Patlayan mermi tutuşturur
                IsFinished = true;
                return hit;
            }
        }

        if (LifeLeft <= 0f) { IsFinished = true; ProjectileSpent = true; }
        return null;
    }

    CreatureModel FindKillableVictim(IEnumerable<CreatureModel> creatures)
    {
        if (creatures == null) return null;

        foreach (CreatureModel creature in creatures)
        {
            if (creature == null || creature == this || !(creature.IsKillable || creature.HasHealthBar) || creature.IsFinished) continue;
            if ((creature.Position - Position).magnitude <= Radius + creature.Radius) return creature;
        }
        return null;
    }

    PlayerState FindProjectileVictim(IPlayerLocator world, float playerRadius)
    {
        if (world == null) return null;

        PlayerState best = null;
        float bestDistance = float.MaxValue;
        foreach (PlayerState player in world.Players)
        {
            if (player == null || player == Owner || !player.IsAlive || player.Status.IsFlying) continue;
            if (!world.TryGetPosition(player.Id, out Vector2 at)) continue;

            float distance = (at - Position).magnitude;
            if (distance <= Radius + playerRadius && distance < bestDistance)
            {
                best = player;
                bestDistance = distance;
            }
        }
        return best;
    }

    // ---- Atılma (pounce), sendeletme, hedef değiştirme ----
    // Değerleri CreatureAggression GameConfig'ten doldurur; varsayılanları "kapalı"dır (eski davranış).

    /// <summary>Atılma menzili: yaratığın kenarından hedefin merkezine bu kadar kalınca atılmaya hazırlanır (birim). 0 = atılmaz.</summary>
    public float PounceRange { get; set; }

    /// <summary>Atılmadan önce durup titrediği süre (sn).</summary>
    public float PounceWindupSeconds { get; set; }

    /// <summary>Atılmanın en uzun süresi (sn).</summary>
    public float PounceSeconds { get; set; }

    /// <summary>Atılırken hızının katı.</summary>
    public float PounceSpeedMultiplier { get; set; } = 1f;

    /// <summary>Atılma bittikten sonra yeniden atılmak için bekleme (sn).</summary>
    public float PounceCooldownSeconds { get; set; }

    /// <summary>Atılma, başladığı andaki hedef noktasını en çok bu kadar geçer (birim).</summary>
    public float PounceOvershoot { get; set; }

    /// <summary>Şu anki atılma aşaması.</summary>
    public PounceStage Pounce { get; private set; }

    /// <summary>Atılmaya hazırlanıyor mu? (Görüntüde titrer ve kırmızı yanar; ağda da gönderilir.)</summary>
    public bool IsPounceWindup => !IsFinished && Pounce == PounceStage.Windup;

    /// <summary>Şu an atılıyor mu?</summary>
    public bool IsLunging => !IsFinished && Pounce == PounceStage.Lunge;

    /// <summary>Vurduğu oyuncuyu sendeletir: hasar işleyince bu çarpanla yavaşlatır (1 = yavaşlatmaz).</summary>
    public float HitSlowMultiplier { get; set; } = 1f;

    /// <summary>Sendeleme süresi (sn). 0 = sendeletmez.</summary>
    public float HitSlowSeconds { get; set; }

    /// <summary>
    /// Hedefine bu kadar süre vuramazsa (uçuyor, korunuyor, görünmez ya da önü duvarla kapalı) en yakın vurulabilir oyuncuya
    /// döner (sn). 0 = dönmez. <see cref="Locator"/> gerekir.
    /// </summary>
    public float RetargetUnreachableSeconds { get; set; }

    /// <summary>Bırakılan hedefe bu kadar süre dönülmez (sn).</summary>
    public float RetargetIgnoreSeconds { get; set; }

    /// <summary>İstenen adımın bu kadarından azı atılabiliyorsa yaratığın önü kapalı sayılır.</summary>
    public float StuckMoveFraction { get; set; } = 0.25f;

    float pounceLeft;
    float pounceCooldownLeft;
    float pounceTravelLeft;
    Vector2 pounceDirection;
    float unreachableFor;
    PlayerState ignoredTarget;
    float ignoredLeft;

    /// <summary>Kalan ömrü bu katla çarpar (ör. 1.4 = %40 daha uzun yaşar).</summary>
    public void ScaleLife(float multiplier)
    {
        if (IsFinished) return;
        LifeLeft *= Mathf.Max(0f, multiplier);
        if (LifeLeft <= 0f) IsFinished = true;
    }

    /// <summary>Bu yaratık oyuncuya şu an vuramaz mı? (Uçan oyuncuya yerdeki yaratık, çözüm alanındakine ve maçı kazanana vurulmaz.)</summary>
    bool CannotHit(PlayerState player) => (player.Status.IsFlying && !IsFlying) || IsProtectedFromThis(player) || player.IsInvulnerable;

    /// <summary>İlk vuruşu bu kadar saniye erteler (sürü üyelerini birbirinden ayırmak için).</summary>
    public void DelayFirstHit(float seconds)
    {
        hitCooldownLeft = Mathf.Max(hitCooldownLeft, seconds);
    }

    /// <summary>Ömrü en az bu kadar saniyeye çıkarır (kısaltmaz). Doğarken, etiketler ayarlanırken kullanılır.</summary>
    public void EnsureLifeAtLeast(float seconds)
    {
        if (IsFinished) return;
        LifeLeft = Mathf.Max(LifeLeft, seconds);
    }

    /// <summary>Ömrü en çok bu kadar saniyeye indirir (uzatmaz). Tek bir meteor gibi, kelimenin süresinden kısa yaşayanlar için.</summary>
    public void LimitLife(float seconds)
    {
        if (IsFinished) return;
        LifeLeft = Mathf.Min(LifeLeft, Mathf.Max(0.01f, seconds));
    }

    /// <summary>Yaratığı doğrudan bir noktaya koyar (arenanın içine sıkıştırılır). Anında vuran yaratığı hedefin üstüne yerleştirmek için.</summary>
    public void PlaceAt(Vector2 position)
    {
        Position = arena.Clamp(position, 0f);
    }

    /// <summary>
    /// Zamanı ilerletir: ömrü azaltır, hedefe yaklaşır (ya da uzaklaşır), değiyorsa vurur.
    /// Bu karede vurduysa true döner (fırlatma bilgisi <see cref="LastHit"/>'te). Hedef elenmişse yaratık kaybolur.
    /// Anında vuran yaratık için bunun yerine <see cref="TickStrike"/> kullanılır.
    /// </summary>
    public bool Tick(float deltaSeconds, Vector2 targetPosition, float targetRadius, float hitCooldownSeconds)
    {
        if (IsFinished || IsStrike || IsArea || IsTrap || IsPull || IsSanctuary || IsShuffler) return false;

        float dt = Mathf.Max(0f, deltaSeconds);
        LifeLeft -= dt;
        if (LifeLeft <= 0f)
        {
            IsFinished = true;
            return false;
        }

        if (hitCooldownLeft > 0f) hitCooldownLeft -= dt;
        if (retreatLeft > 0f) retreatLeft -= dt;
        if (pounceCooldownLeft > 0f) pounceCooldownLeft -= dt;
        if (ignoredLeft > 0f && (ignoredLeft -= dt) <= 0f) ignoredTarget = null;
        if (Target == null) return false;

        UpdateTarget(Locator);
        if (IsFinished) return false;

        if (!Target.IsAlive)
        {
            IsFinished = true;
            return false;
        }

        // Sıkılıp giden ya da vurup geri çekilen yaratık hedeften uzaklaşır ve vurmaz.
        if (IsLeaving || IsRetreating)
        {
            CancelPounce();
            MoveAway(targetPosition, dt);
            return false;
        }

        float reach = Radius + targetRadius;
        bool targetOutOfReach = CannotHit(Target); // Uçan, evdeki (çözüm alanı) ya da maçı kazanan vurulamaz

        Vector2 before = Position;
        float wanted = Chase(targetPosition, reach, dt, targetOutOfReach);
        PlayerState chased = Target;
        TrackReachability(dt, targetOutOfReach || Target.Status.IsStealthed, wanted, (Position - before).magnitude);
        if (Target != chased) return false; // Yeni hedefin konumu bir sonraki karede gelir

        bool touching = (targetPosition - Position).magnitude <= reach;
        bool hasEffect = Damage > 0 || KnockbackDistance > 0f || SlowSeconds > 0f; // Hasarsız ama fırlatan/yavaşlatan da etki eder.
        if (!touching || !hasEffect || hitCooldownLeft > 0f || targetOutOfReach) return false;

        AttackCount++;
        if (Damage > 0)
        {
            int healthBefore = Target.Health.Current;
            Target.TakeDamage(Damage, Cause);
            // Sendeleme: hasar gerçekten işlediyse (kalkan yoksa) kısa süre yavaşlar, ikinci vuruş mümkün olur.
            if (HitSlowSeconds > 0f && Target.Health.Current < healthBefore) Target.Status.ApplySlow(HitSlowMultiplier, HitSlowSeconds);
        }
        if (SlowSeconds > 0f) Target.Status.ApplySlow(SlowMultiplier, SlowSeconds);

        Vector2 push = KnockbackDistance > 0f ? DirectionAway(Position, targetPosition) * KnockbackDistance : Vector2.zero;
        LastHit = new CreatureHit(Target, push);

        if (Pounce == PounceStage.Lunge) EndPounce(); // Atılma vuruşla biter
        hitCooldownLeft = hitCooldownSeconds;
        if (RetreatAfterHitSeconds > 0f) retreatLeft = RetreatAfterHitSeconds;
        if (!Persistent) IsFinished = true;
        return true;
    }

    /// <summary>
    /// Anında vuran yaratığın zamanını ilerletir: uyarı sayar, dolunca alanın (yarıçap + oyuncu yarıçapı) içindeki
    /// hayattaki herkese hasar verir. Fırlatılacaklar <paramref name="hits"/> listesine eklenir.
    /// Vuran oyuncu sayısını döndürür (vuruşun yapılmadığı karelerde 0).
    /// </summary>
    public int TickStrike(float deltaSeconds, IPlayerLocator world, float playerRadius, List<CreatureHit> hits)
    {
        if (!IsStrike || IsFinished) return 0;

        float dt = Mathf.Max(0f, deltaSeconds);
        LifeLeft -= dt;

        int affected = 0;
        if (!HasStruck)
        {
            strikeWarningLeft -= dt;
            if (strikeWarningLeft <= 0f)
            {
                affected = Strike(world, playerRadius, hits);
                HasStruck = true;
            }
        }

        if (LifeLeft <= 0f) IsFinished = true;
        return affected;
    }

    /// <summary>
    /// Sürekli alan yaratığının zamanını ilerletir: hedefin üstüne doğru süzülür (hızı kelimenin değeri, genelde
    /// oyuncudan yavaş, yani alandan kaçılabilir) ve yarıçapındaki hayattaki herkesi etkiler (şimdilik yavaşlatma).
    /// Etki her karede tazelenir ve alandan çıkınca <see cref="AreaLingerSeconds"/> kadar sürer.
    /// Alandaki oyuncu sayısını döndürür. Hedef elenirse yaratık kaybolur.
    /// </summary>
    public int TickArea(float deltaSeconds, IPlayerLocator world, float playerRadius)
    {
        if (!IsArea || IsFinished) return 0;

        float dt = Mathf.Max(0f, deltaSeconds);
        LifeLeft -= dt;
        if (LifeLeft <= 0f)
        {
            IsFinished = true;
            return 0;
        }

        UpdateTarget(world);
        if (IsFinished) return 0;

        if (world == null) return 0;

        areaClock += dt;

        if (Target != null && world.TryGetPosition(Target.Id, out Vector2 targetPosition))
            MoveToward(targetPosition, 0.1f, dt);

        int inside = 0;
        foreach (PlayerState player in world.Players)
        {
            if (!player.IsAlive || !world.TryGetPosition(player.Id, out Vector2 playerPosition)) continue;
            if ((playerPosition - Position).magnitude > Radius + playerRadius) continue;
            if (IsProtectedFromThis(player)) continue; // Çözüm alanındakine (mağara) etki etmez

            inside++;
            if (SlowSeconds > 0f) player.Status.ApplySlow(SlowMultiplier, AreaLingerSeconds);
            if (BurnsArea && Damage > 0) Burn(player);
        }
        return inside;
    }

    /// <summary>
    /// Sığınağın (kapibara) zamanını ilerletir: yerinden kımıldamaz; <see cref="SanctuaryRadius"/> içindeki hayattaki herkese
    /// <paramref name="lingerSeconds"/> süreli hasar bağışıklığı verir (her karede tazelenir). Hedef elense de süresi dolana
    /// kadar kalır. Korunan oyuncu sayısını döndürür.
    /// </summary>
    public int TickSanctuary(float deltaSeconds, IPlayerLocator world, float lingerSeconds)
    {
        if (!IsSanctuary || IsFinished) return 0;

        float dt = Mathf.Max(0f, deltaSeconds);
        LifeLeft -= dt;
        if (LifeLeft <= 0f)
        {
            IsFinished = true;
            return 0;
        }

        if (world == null) return 0;

        int sheltered = 0;
        foreach (PlayerState player in world.Players)
        {
            if (!player.IsAlive || !world.TryGetPosition(player.Id, out Vector2 playerPosition)) continue;
            if ((playerPosition - Position).magnitude > SanctuaryRadius) continue;

            player.Status.ApplySanctuary(lingerSeconds);
            sheltered++;
        }
        return sheltered;
    }

    /// <summary>
    /// Açığa çıkaran yaratık (casus kuş) yaşadıkça hayattaki herkesi <paramref name="lingerSeconds"/> süreyle açığa çıkarır
    /// (görünmezlik/kılık işlemez). Her karede çağrılır; yaratık ölünce etki kısa sürede biter. Etkilenen oyuncu sayısı.
    /// </summary>
    public int RevealPlayers(IPlayerLocator world, float lingerSeconds)
    {
        if (!Reveals || IsFinished || world == null) return 0;

        int revealed = 0;
        foreach (PlayerState player in world.Players)
        {
            if (!player.IsAlive) continue;
            player.Status.ApplyReveal(lingerSeconds);
            revealed++;
        }
        return revealed;
    }

    /// <summary>
    /// Mıknatısın zamanını ilerletir: hedefi, bulunduğu noktaya doğru çekecek etkiyi her karede tazeler.
    /// Hedef elenirse ya da süre dolarsa mıknatıs kaybolur. Çekiyorsa true döner.
    /// </summary>
    public bool TickPull(float deltaSeconds)
    {
        if (!IsPull || IsFinished) return false;

        float dt = Mathf.Max(0f, deltaSeconds);
        LifeLeft -= dt;
        if (LifeLeft <= 0f)
        {
            IsFinished = true;
            return false;
        }

        if (Target == null || !Target.IsAlive)
        {
            IsFinished = true;
            return false;
        }

        Target.Status.ApplyPull(Position, PullForce, PullLingerSeconds);
        return true;
    }

    /// <summary>
    /// Tuzağın zamanını ilerletir: yarıçapına (+ oyuncu yarıçapı) giren hayattaki herkesi etkiler (hasar, yavaşlatma,
    /// fırlatma: tuzağın merkezinden dışarı) ve tek kullanımlık olduğu için kaybolur. Fırlatılacaklar
    /// <paramref name="hits"/> listesine eklenir. Tetiklenen oyuncu sayısını döndürür. Hedef elense de tuzak yerinde kalır.
    /// </summary>
    public int TickTrap(float deltaSeconds, IPlayerLocator world, float playerRadius, List<CreatureHit> hits)
    {
        if (!IsTrap || IsFinished) return 0;

        float dt = Mathf.Max(0f, deltaSeconds);
        LifeLeft -= dt;
        if (LifeLeft <= 0f)
        {
            IsFinished = true;
            return 0;
        }

        if (world == null) return 0;

        int triggered = 0;
        foreach (PlayerState player in world.Players)
        {
            if (!player.IsAlive || !world.TryGetPosition(player.Id, out Vector2 playerPosition)) continue;
            if ((playerPosition - Position).magnitude > Radius + playerRadius) continue;

            if (player.Status.IsFlying && !IsFlying) continue; // Uçanlar tuzağa basmaz
            if (IsProtectedFromThis(player)) continue;

            triggered++;
            HitPlayer(player); // Patlayan tuzak (mayın) tutuşturur
            if (SlowSeconds > 0f) player.Status.ApplySlow(SlowMultiplier, SlowSeconds);
            if (KnockbackDistance > 0f && hits != null)
                hits.Add(new CreatureHit(player, DirectionAway(Position, playerPosition) * KnockbackDistance));
        }

        if (triggered > 0) IsFinished = true; // Tek kullanımlık
        return triggered;
    }

    /// <summary>
    /// Vuruş hasarını verir (kalkan/dokunulmazlık <see cref="PlayerState.TakeDamage"/> içinde işler). Hasar gerçekten
    /// işlediyse ve vuruş tutuşturuyorsa (<see cref="HitIgnites"/>) oyuncu yanar ve biraz kömürleşir.
    /// </summary>
    void HitPlayer(PlayerState player)
    {
        if (Damage <= 0) return;

        int healthBefore = player.Health.Current;
        player.TakeDamage(Damage, Cause);
        if (HitIgnites && player.Health.Current < healthBefore) player.Status.Ignite(BurnSecondsOnHit, CharPerHit);
    }

    /// <summary>Ateş alanındaki oyuncuya, son yanmasından bu yana yeterli süre geçtiyse hasar verir.</summary>
    void Burn(PlayerState player)
    {
        if (nextBurnAt.TryGetValue(player.Id, out float readyAt) && areaClock < readyAt) return;

        int before = player.Health.Current;
        player.TakeDamage(Damage, Cause);
        if (player.Health.Current < before) player.Status.Ignite(BurnSecondsOnHit, CharPerHit); // Ateş alanı tutuşturur
        nextBurnAt[player.Id] = areaClock + Mathf.Max(0.05f, AreaDamageIntervalSeconds);
    }

    /// <summary>
    /// Hedefi günceller: hedef öldüyse ve yaratık yeniden hedef seçebiliyorsa en yakına geçer (kimse yoksa kaybolur,
    /// seçemiyorsa da kaybolur). <see cref="TargetsNearest"/> ise hedeften belirgin şekilde daha yakın biri varsa ona geçer.
    /// </summary>
    void UpdateTarget(IPlayerLocator world)
    {
        if (Target == null) return;

        // Vuramadığı hedeften dönebilen yaratık (bkz. RetargetUnreachableSeconds) en yakını seçerken vurulabilirlere bakar.
        bool hittableOnly = RetargetUnreachableSeconds > 0f;

        if (!Target.IsAlive)
        {
            PlayerState next = null;
            if (RetargetsWhenTargetDies || TargetsNearest)
                next = (hittableOnly ? NearestAlivePlayer(world, true, ignoredTarget) : null) ?? NearestAlivePlayer(world);
            if (next == null)
            {
                IsFinished = true;
                return;
            }
            Target = next;
            CancelPounce();
            return;
        }

        if (!TargetsNearest || world == null) return;

        PlayerState nearest = NearestAlivePlayer(world, hittableOnly, ignoredTarget);
        if (nearest == null || nearest == Target) return;
        if (!world.TryGetPosition(Target.Id, out Vector2 currentPosition) || !world.TryGetPosition(nearest.Id, out Vector2 nearestPosition)) return;

        float toCurrent = (currentPosition - Position).magnitude;
        float toNearest = (nearestPosition - Position).magnitude;
        if (toNearest + NearestSwitchMargin < toCurrent) Target = nearest;
    }

    /// <summary>Konumu bilinen, hayattaki ve görünmez olmayan en yakın oyuncu; yoksa null.</summary>
    PlayerState NearestAlivePlayer(IPlayerLocator world) => NearestAlivePlayer(world, false, null);

    /// <summary>
    /// Yukarıdakinin aynısı; <paramref name="hittableOnly"/> ise bu yaratığın vuramayacağı oyuncular (uçan, korunan, kazanan)
    /// atlanır, <paramref name="exclude"/> da seçilmez.
    /// </summary>
    PlayerState NearestAlivePlayer(IPlayerLocator world, bool hittableOnly, PlayerState exclude)
    {
        if (world == null) return null;

        PlayerState best = null;
        float bestDistance = float.MaxValue;
        foreach (PlayerState player in world.Players)
        {
            if (!player.IsAlive || player.Status.IsStealthed || !world.TryGetPosition(player.Id, out Vector2 position)) continue;
            if (player == exclude || (hittableOnly && CannotHit(player))) continue;

            float distance = (position - Position).magnitude;
            if (distance < bestDistance)
            {
                bestDistance = distance;
                best = player;
            }
        }
        return best;
    }

    int Strike(IPlayerLocator world, float playerRadius, List<CreatureHit> hits)
    {
        if (world == null) return 0;

        int affected = 0;
        foreach (PlayerState player in world.Players)
        {
            if (!player.IsAlive || !world.TryGetPosition(player.Id, out Vector2 playerPosition)) continue;
            if ((playerPosition - Position).magnitude > Radius + playerRadius) continue;
            if (IsProtectedFromThis(player)) continue;

            HitPlayer(player); // "Ateş" vuruşu ve patlama tutuşturur
            if (SlowSeconds > 0f) player.Status.ApplySlow(SlowMultiplier, SlowSeconds);
            affected++;

            if (KnockbackDistance > 0f && hits != null)
                hits.Add(new CreatureHit(player, DirectionAway(Position, playerPosition) * KnockbackDistance));
        }
        return affected;
    }

    /// <summary>Hedefsiz yaratığın gezinmesi: verilen yöne (uzunluğu en çok 1) hızıyla gider; ömrü azalır.</summary>
    public void Wander(Vector2 direction, float deltaSeconds)
    {
        if (IsFinished) return;

        float dt = Mathf.Max(0f, deltaSeconds);
        LifeLeft -= dt;
        if (LifeLeft <= 0f)
        {
            IsFinished = true;
            return;
        }

        Position = Constrain(Position, Position + direction * (Speed * dt));
    }

    /// <summary>
    /// Kovalama adımı: atılma aşamasına göre durur (hazırlık), hızla düz gider (atılma) ya da hedefe yürür.
    /// Hedef menzile girince ve bekleme bittiyse hazırlık başlar. Bu karede atmak istediği adımın uzunluğunu döndürür.
    /// </summary>
    float Chase(Vector2 targetPosition, float reach, float dt, bool cannotHit)
    {
        if (Pounce == PounceStage.Windup)
        {
            pounceLeft -= dt;
            if (pounceLeft <= 0f) StartLunge(targetPosition);
            return 0f; // Hazırlıkta durur: oyuncunun kaçma fırsatı
        }

        if (Pounce == PounceStage.Lunge)
        {
            float step = Mathf.Min(Speed * PounceSpeedMultiplier * dt, pounceTravelLeft);
            Position = Constrain(Position, Position + pounceDirection * step);
            pounceTravelLeft -= step;
            pounceLeft -= dt;
            if (pounceLeft <= 0f || pounceTravelLeft <= 0.0001f) EndPounce();
            return step;
        }

        float distance = (targetPosition - Position).magnitude;
        bool canPounce = PounceRange > 0f && PounceSeconds > 0f && pounceCooldownLeft <= 0f
                         && !cannotHit && !Target.Status.IsStealthed
                         && distance > reach && distance <= PounceRange + Radius;
        if (canPounce)
        {
            Pounce = PounceStage.Windup;
            pounceLeft = PounceWindupSeconds;
            if (pounceLeft <= 0f) StartLunge(targetPosition);
            return 0f;
        }

        return MoveToward(targetPosition, reach * 0.8f, dt);
    }

    /// <summary>Hazırlık bitti: o anki hedef noktasına doğru düz bir atılma başlar (yön kilitlenir, yana kaçan kurtulur).</summary>
    void StartLunge(Vector2 targetPosition)
    {
        Pounce = PounceStage.Lunge;
        pounceLeft = PounceSeconds;
        pounceDirection = DirectionAway(Position, targetPosition);
        pounceTravelLeft = (targetPosition - Position).magnitude + PounceOvershoot;
    }

    /// <summary>Atılma bitti (süre, yol ya da vuruşla): bekleme başlar.</summary>
    void EndPounce()
    {
        Pounce = PounceStage.None;
        pounceCooldownLeft = PounceCooldownSeconds;
    }

    /// <summary>Hazırlık ya da atılma sürüyorsa keser (geri çekilen, hedef değiştiren yaratık).</summary>
    void CancelPounce()
    {
        if (Pounce != PounceStage.None) EndPounce();
    }

    /// <summary>
    /// Hedefe vurulamıyorsa (ya da önü kapalı olduğu için yaklaşamıyorsa) süre sayar; süre dolunca en yakın vurulabilir
    /// başka bir oyuncuya döner ve bıraktığı hedefe bir süre dönmez. Kimse yoksa beklemeye devam eder.
    /// </summary>
    void TrackReachability(float dt, bool cannotHit, float wanted, float moved)
    {
        if (RetargetUnreachableSeconds <= 0f || Locator == null) return;

        bool stalled = wanted > 0.0001f && moved < wanted * StuckMoveFraction;
        if (!cannotHit && !stalled)
        {
            unreachableFor = 0f;
            return;
        }

        unreachableFor += dt;
        if (unreachableFor < RetargetUnreachableSeconds) return;
        unreachableFor = 0f;

        PlayerState next = NearestAlivePlayer(Locator, true, Target);
        if (next == null) return;

        ignoredTarget = Target;
        ignoredLeft = RetargetIgnoreSeconds;
        Target = next;
        CancelPounce();
    }

    /// <summary>Hedefe, ona <paramref name="stopDistance"/> kadar yaklaşana dek ilerler; hedefi aşmaz. İstenen adım uzunluğunu döndürür.</summary>
    float MoveToward(Vector2 targetPosition, float stopDistance, float dt)
    {
        float distance = (targetPosition - Position).magnitude;
        if (distance <= stopDistance) return 0f;

        float step = Mathf.Min(Speed * dt, distance - stopDistance);
        Position = Constrain(Position, Vector2.MoveTowards(Position, targetPosition, step));
        return step;
    }

    /// <summary>Hedeften hızıyla uzaklaşır. Tam üst üstelerse sağa doğru gider.</summary>
    void MoveAway(Vector2 targetPosition, float dt)
    {
        Position = Constrain(Position, Position + DirectionAway(targetPosition, Position) * (Speed * dt));
    }

    /// <summary>Yeni konumu arenanın içinde tutar ve (uçan değilse) duvarların dışına iter.</summary>
    Vector2 Constrain(Vector2 from, Vector2 to)
    {
        IObstacleField obstacles = Obstacles != null && !IsFlying && !IsArea ? Obstacles : null;
        return ObstacleMover.Move(from, to, Radius, arena, 0f, obstacles);
    }

    /// <summary>"from" noktasından "to" noktasına doğru birim yön. Aynı noktadalarsa sağa (belirli bir yön).</summary>
    static Vector2 DirectionAway(Vector2 from, Vector2 to)
    {
        Vector2 delta = to - from;
        return delta.sqrMagnitude > 0.0001f ? delta.normalized : Vector2.right;
    }
}
