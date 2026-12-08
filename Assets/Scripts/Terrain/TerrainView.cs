using System;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Haritayı piksel karolarla çizer: her kare için bir sprite, yanan karelerin üstüne animasyonlu alev. Karo değişince (yanıp kömürleşme)
/// ilgili sprite güncellenir. Zemin, patika ve çatı resimleri haritanın temasından (<see cref="MapTheme"/>) gelir; bir resim henüz
/// yoksa köy temasındaki karşılığı kullanılır. Evlerin kapısı görünür: kapı karelerinde kapı resmi, önünde paspas, çatıda kapının
/// üstü açık (çentik) ve kenarında saçak; kapılar hep güney (ön) duvardadır. Boss bir duvarı yıkınca o karenin çatısı kalkar, toz ve
/// kırıntı saçılır, kamera sarsılır ve ses çalar. Hiçbir kural işletmez; tek kişilik sahnede <see cref="MatchBootstrap"/>'ın, ağ maçında
/// host'tan gelen durumun haritasını gösterir.
/// </summary>
public class TerrainView : MonoBehaviour
{
    const int TerrainOrder = -9;
    const int FireOrder = -7;

    /// <summary>Ev duvarı bloklarının sırası: zeminin üstü, alevlerin altı.</summary>
    const int WallStackOrder = -8;

    /// <summary>Katmanlı (3D piksel) ev duvarının yüksekliği (dilim = 1 piksel) ve çatının kalınlığı.</summary>
    const int WallLayers = 8;
    const int RoofLayers = 3;

    /// <summary>Kaktüsün katman sayısı (duvardan biraz yüksek).</summary>
    const int CactusLayers = 10;

    /// <summary>Uçurumun ve lav havuzunun derinliği (piksel): kenardaki zemin bu kadar aşağı inen bir yüz olarak çizilir.</summary>
    const int ChasmDepth = 10;

    /// <summary>Uçurum ve lav karoları en altta: üstlerine kenardaki zeminin aşağı inen yüzü çizilir.</summary>
    const int HoleOrder = -25;
    const int LavaDepth = 3;
    const float Pixel = 1f / 16f;

    /// <summary>Lav karosu ve yanan karo ışıklarının olay adları (lights.json "events").</summary>
    const string LavaLightEvent = "lava_tile";
    const string FireLightEvent = "fire_tile";

    /// <summary>Lav ışıkları kaç karede bir konur (her iki eksende).</summary>
    const int LavaLightSpacing = 2;

    /// <summary>
    /// Çatı karakterlerle aynı sıradadır; her evin çatısı evin güney kenarında duran tek bir grup olarak ekrandaki yüksekliğe göre
    /// sıralanır: evin önündekiler çatının önünde, içindekiler ve arkasındakiler çatının arkasında (görünmez) kalır.
    /// </summary>
    const int RoofOrder = CreatureSpriteScale.EntityOrder;

    /// <summary>Paspas: zeminin üstü, alevlerin altı.</summary>
    const int DoormatOrder = TerrainOrder + 1;

    /// <summary>Çatının saydamlaşıp belirme hızı (saniyede alfa).</summary>
    const float RoofFadePerSecond = 6f;

    [SerializeField] MatchBootstrap bootstrap;

    TerrainMap map;
    Func<int, int, bool> isBurning;
    SpriteRenderer[] tiles;
    GameObject[] flames;
    SpriteStack[] wallStacks;
    TileType[] wallStackTypes;
    GameObject[] cliffs;
    int[] cliffDepths;
    readonly List<GameObject> roofObjects = new List<GameObject>();
    readonly List<List<SpriteStack>> roofTiles = new List<List<SpriteStack>>();
    readonly List<float> roofAlpha = new List<float>();
    readonly List<GameObject> doormats = new List<GameObject>();

    /// <summary>Çatı kiremitleri karo sırasına göre: duvarı yıkılan karenin kiremidi kaldırılır.</summary>
    readonly Dictionary<int, GameObject> roofCells = new Dictionary<int, GameObject>();

    /// <summary>Kapı kareleri (karo sırası → kapının sol yarısı mı): kapı resmi bu karelere çizilir.</summary>
    readonly Dictionary<int, bool> doorTiles = new Dictionary<int, bool>();

    /// <summary>Sahnedeki etkin harita görünümü (isim etiketleri "çatı altında mı?" sorusunu buna sorar). Yoksa null.</summary>
    public static TerrainView Active { get; private set; }

    /// <summary>Harita gizli mi (kırmızı ışık yarışında pist çizilirken arazi görünmez)?</summary>
    public bool Hidden { get; private set; }

    /// <summary>Çizilen haritanın tema kimliği ("koy", "kar", "col"); harita yoksa null (ortam havası buna göre seçilir).</summary>
    public string ThemeId => map != null ? map.Theme.Id : null;

    /// <summary>Haritanın bütün çizimlerini gizler ya da geri gösterir (karolar, evler, çatılar, alevler).</summary>
    public void SetHidden(bool hidden)
    {
        if (Hidden == hidden) return;
        Hidden = hidden;
        foreach (Renderer r in GetComponentsInChildren<Renderer>(true)) r.enabled = !hidden;
    }

    /// <summary>Nokta şu an görünen bir çatının altında mı (bu bilgisayardaki oyuncunun gözünden)?</summary>
    public bool IsUnderVisibleRoof(Vector2 world)
    {
        if (map == null || Hidden) return false;
        return RoofRules.IsUnderVisibleRoof(map, world, ViewerPosition?.Invoke(), isBurning);
    }

    /// <summary>
    /// Bu bilgisayardaki oyuncunun konumu; içinde durduğu evin çatısı görünmez olur. Boşsa hiçbir çatı gizlenmez.
    /// Tek kişilik sahnede kendiliğinden bağlanır, ağda <see cref="NetTerrainView"/> bağlar.
    /// </summary>
    public Func<Vector2?> ViewerPosition { get; set; }

    /// <summary>Tek kişilik sahnede maç kurulunca kendiliğinden bağlanır.</summary>
    void Start()
    {
        if (bootstrap != null && bootstrap.Terrain != null)
        {
            Bind(bootstrap.Terrain.Map, bootstrap.Terrain.Fire.IsBurning);
            ViewerPosition = LocalPlayerPosition;
        }
    }

    /// <summary>Tek kişilikte yerel oyuncu bot olmayan tek oyuncudur.</summary>
    Vector2? LocalPlayerPosition()
    {
        if (bootstrap == null || bootstrap.Match == null) return null;
        foreach (PlayerState player in bootstrap.Match.Players)
            if (!player.IsBot) return bootstrap.TryGetPosition(player.Id, out Vector2 at) ? at : (Vector2?)null;
        return null;
    }

    /// <summary>Haritayı ve "karo yanıyor mu" bilgisini bağlar, bütün karoları çizer. Tekrar çağrılırsa baştan kurar.</summary>
    public void Bind(TerrainMap newMap, Func<int, int, bool> burning)
    {
        Unbind();

        map = newMap;
        isBurning = burning;
        Active = this;
        tiles = new SpriteRenderer[map.Width * map.Height];
        flames = new GameObject[tiles.Length];
        wallStacks = new SpriteStack[tiles.Length];
        wallStackTypes = new TileType[tiles.Length];
        cliffs = new GameObject[tiles.Length];
        cliffDepths = new int[tiles.Length];

        for (int y = 0; y < map.Height; y++)
        {
            for (int x = 0; x < map.Width; x++)
            {
                var go = new GameObject($"Karo {x},{y}");
                go.transform.SetParent(transform, false);
                go.transform.position = map.CellCenter(x, y);
                var sr = go.AddComponent<SpriteRenderer>();
                sr.sortingOrder = TerrainOrder;
                tiles[map.Index(x, y)] = sr;
                Refresh(x, y);
            }
        }

        map.TileChanged += OnTileChanged;
        map.HousesChanged += RebuildRoofs;
        map.ThemeChanged += OnThemeChanged;
        map.WallsDemolished += OnWallsDemolished;
        RebuildRoofs();
    }

    /// <summary>Tema değişti: bütün karolar ve çatılar yeni temanın resimleriyle yeniden çizilir.</summary>
    void OnThemeChanged()
    {
        for (int y = 0; y < map.Height; y++)
            for (int x = 0; x < map.Width; x++)
                Refresh(x, y);
        RebuildRoofs();
    }

    void Unbind()
    {
        if (map != null)
        {
            map.TileChanged -= OnTileChanged;
            map.HousesChanged -= RebuildRoofs;
            map.ThemeChanged -= OnThemeChanged;
            map.WallsDemolished -= OnWallsDemolished;
        }
        for (int i = transform.childCount - 1; i >= 0; i--) Destroy(transform.GetChild(i).gameObject);
        roofCells.Clear();
        roofObjects.Clear();
        roofTiles.Clear();
        roofAlpha.Clear();
        doormats.Clear();
        doorTiles.Clear();
        map = null;
    }

    void OnDestroy()
    {
        if (Active == this) Active = null;
        if (map == null) return;
        map.TileChanged -= OnTileChanged;
        map.HousesChanged -= RebuildRoofs;
        map.ThemeChanged -= OnThemeChanged;
        map.WallsDemolished -= OnWallsDemolished;
    }

    /// <summary>Temanın resmi; yoksa köy temasındaki karşılığı (resim çizilmeden önce de oyun çökmeden çalışsın).</summary>
    /// <summary>Resim (yoksa yedeği); Yüksek kalitede parlaklıktan hesaplanan normal map'iyle (tahta oyukları, taş çatlakları).</summary>
    static Sprite SpriteOr(string spriteName, string fallbackName)
    {
        Sprite sprite = SpriteLibrary.Get(spriteName);
        return SurfaceNormals.Lit(sprite != null ? sprite : SpriteLibrary.Get(fallbackName));
    }

    /// <summary>Animasyon kareleri; yoksa yedek resmin kareleri.</summary>
    static Sprite[] FramesOr(string spriteName, string fallbackName)
    {
        Sprite[] frames = SpriteLibrary.GetFrames(spriteName);
        return frames.Length > 0 ? frames : SpriteLibrary.GetFrames(fallbackName);
    }

    /// <summary>
    /// Her ev için temanın çatısını kurar: üst sıra, sırt, ara sıralar, en altta saçak. Kapı karelerinin üstü açık kalır (çentik),
    /// oraya kapı saçağı konur. Kapı karelerine kapı resmi, önüne paspas çizilir.
    /// </summary>
    void RebuildRoofs()
    {
        foreach (GameObject roof in roofObjects)
            if (roof != null) Destroy(roof);
        roofObjects.Clear();
        roofTiles.Clear();
        roofAlpha.Clear();
        roofCells.Clear();
        RebuildDoors();
        if (map == null) return;
        MapTheme theme = map.Theme;
        Sprite awning = SpriteOr(theme.AwningSprite, MapTheme.Village.AwningSprite);

        foreach (House house in map.Houses)
        {
            var root = new GameObject($"Çatı {house.X},{house.Y}");
            root.transform.SetParent(transform, false);

            // Grubun noktası evin güney kenarı (sıralama buna göre); çatı duvarların üstüne oturur: duvar yüksekliği kadar yukarıda.
            Vector2 southWest = map.CellCenter(house.X, house.Y) - new Vector2(0.5f, 0.5f);
            root.transform.position = new Vector3(southWest.x + house.W * 0.5f, southWest.y, 0f);
            var group = root.AddComponent<UnityEngine.Rendering.SortingGroup>();
            group.sortingOrder = RoofOrder;
            Vector3 lift = new Vector3(0f, WallLayers * Pixel, 0f);
            var renderers = new List<SpriteStack>(house.W * house.H);
            for (int cy = 0; cy < house.H; cy++)
            {
                int fromTop = house.H - 1 - cy;
                string part = fromTop == 0 ? "a"
                    : fromTop == 1 ? "ridge"
                    : cy == 0 ? "eave"
                    : "b";
                Sprite roofSprite = SpriteOr(theme.RoofSprite(part), MapTheme.Village.RoofSprite(part));

                for (int cx = 0; cx < house.W; cx++)
                {
                    bool door = house.IsDoorCell(house.X + cx, house.Y + cy);
                    if (RoofRules.IsBrokenRoofCell(map, house, house.X + cx, house.Y + cy)) continue; // Duvarı yıkılmış: çatı yok

                    // Kapının üstü çatısız (çentik); orada yalnızca saçak durur. Saçak resmi yoksa çentik boş kalır.
                    Sprite sprite = door ? awning : roofSprite;
                    if (sprite == null) continue;

                    var anchor = new GameObject(door ? "kapı saçağı" : "kiremit");
                    anchor.transform.SetParent(root.transform, false);
                    anchor.transform.position = (Vector3)map.CellCenter(house.X + cx, house.Y + cy) + lift;
                    SpriteStack stack = SpriteStack.Create(anchor.transform, door ? "saçak katmanları" : "kiremit katmanları",
                        StackLibrary.Extrude(sprite, RoofLayers), RoofOrder, 1f, 1f, 0.7f);

                    // Saçak resminde dolu kısım üstte, alt yarısı saydam: çatının ön kenarına yaslanır, kapı altında görünür.
                    renderers.Add(stack);
                    roofCells[map.Index(house.X + cx, house.Y + cy)] = anchor;
                }
            }

            roofObjects.Add(root);
            roofTiles.Add(renderers);
            roofAlpha.Add(1f);
        }
    }

    /// <summary>
    /// Kapı karelerini ve paspasları yeniden kurar: eski ve yeni kapı kareleri tazelenir (kapı resmi ya da düz zemin), her kapının
    /// dışındaki iki kareye paspas konur. Resimler yoksa kapı düz zemin olarak kalır, paspas konmaz.
    /// </summary>
    void RebuildDoors()
    {
        foreach (GameObject mat in doormats)
            if (mat != null) Destroy(mat);
        doormats.Clear();

        var stale = new List<int>(doorTiles.Keys);
        doorTiles.Clear();
        if (map == null) return;

        MapTheme theme = map.Theme;
        foreach (House house in map.Houses)
        {
            if (!house.HasDoor) continue;
            for (int i = 0; i < House.DoorWidth; i++)
            {
                int x = house.DoorX + i;
                bool left = i == 0;
                if (map.InBounds(x, house.DoorY)) doorTiles[map.Index(x, house.DoorY)] = left;
                CreateDoormat(x, house.DoorstepY, left, theme);
            }
        }

        foreach (int index in stale) Refresh(index % map.Width, index / map.Width);
        foreach (int index in doorTiles.Keys) Refresh(index % map.Width, index / map.Width);
    }

    /// <summary>Kapının önüne paspas (zeminin üstüne ayrı resim). Dışarısı yürünemiyorsa (uçurum, lav) ya da resim yoksa konmaz.</summary>
    void CreateDoormat(int x, int y, bool left, MapTheme theme)
    {
        if (!map.InBounds(x, y) || !TerrainMap.IsSafeGround(map.At(x, y))) return;
        Sprite sprite = SpriteOr(theme.DoormatSprite(left), MapTheme.Village.DoormatSprite(left));
        if (sprite == null) return;

        var go = new GameObject($"Paspas {x},{y}");
        go.transform.SetParent(transform, false);
        go.transform.position = map.CellCenter(x, y);
        var sr = go.AddComponent<SpriteRenderer>();
        sr.sprite = sprite; // Resimde dışarısı altta: kapılar hep güney duvarında
        sr.sortingOrder = DoormatOrder;
        doormats.Add(go);
    }

    /// <summary>İçindeki (ya da yanan / yanıp çöken) evin çatısını yumuşakça saydamlaştırır, dışarı çıkınca geri getirir.</summary>
    void UpdateRoofs()
    {
        if (map == null) return;

        Vector2? viewer = ViewerPosition?.Invoke();
        int count = Mathf.Min(map.Houses.Count, roofObjects.Count);

        for (int i = 0; i < count; i++)
        {
            bool hide = RoofRules.ShouldHide(map, map.Houses[i], viewer, isBurning);
            float alpha = Mathf.MoveTowards(roofAlpha[i], hide ? 0f : 1f, RoofFadePerSecond * Time.deltaTime);
            if (Mathf.Approximately(alpha, roofAlpha[i])) continue;

            roofAlpha[i] = alpha;
            roofObjects[i].SetActive(alpha > 0.01f);
            foreach (SpriteStack tile in roofTiles[i]) if (tile != null) tile.SetAlpha(alpha);
        }
    }

    void OnTileChanged(int x, int y)
    {
        Refresh(x, y);
        RemoveBrokenRoofCell(x, y);

        // Üstündeki uçurum kenarı sprite'ı komşuya bağlı: alttaki karoyu da tazele.
        if (map.InBounds(x, y - 1)) Refresh(x, y - 1);

        // Kuzeydeki karonun uçurum yüzü bu karoya bağlı (bu karo uçurum/lav oldu ya da olmaktan çıktı).
        if (map.InBounds(x, y + 1)) RefreshCliff(x, y + 1);
    }

    void Update()
    {
        if (map == null || isBurning == null) return;

        UpdateRoofs();

        for (int y = 0; y < map.Height; y++)
        {
            for (int x = 0; x < map.Width; x++)
            {
                int index = map.Index(x, y);
                bool burning = isBurning(x, y);

                if (burning && flames[index] == null) flames[index] = CreateFlame(x, y);
                else if (flames[index] != null && flames[index].activeSelf != burning) flames[index].SetActive(burning);
            }
        }
    }

    /// <summary>
    /// İçinden geçilmeyen kare (ev duvarı, kaktüs) yükselen bir blok olarak çizilir (katmanlı); duvar yanıp çökünce blok kalkar.
    /// Tür değişirse (ör. tema değişti) blok yeniden kurulur.
    /// </summary>
    void RefreshWallStack(int x, int y, TileType type)
    {
        int index = map.Index(x, y);
        bool solid = TerrainMap.IsSolid(type);

        if (wallStacks[index] != null && (!solid || wallStackTypes[index] != type))
        {
            Destroy(wallStacks[index].transform.parent.gameObject);
            wallStacks[index] = null;
        }
        if (!solid || wallStacks[index] != null) return;

        Sprite[] slices = StackSlices(type);
        if (slices == null) return; // Resim yok: düz karo yeter

        var anchor = new GameObject($"Duvar bloğu {x},{y}");
        anchor.transform.SetParent(transform, false);
        anchor.transform.position = map.CellCenter(x, y);
        wallStacks[index] = SpriteStack.Create(anchor.transform, "katmanlar", slices, WallStackOrder, 1f);
        wallStackTypes[index] = type;
    }

    /// <summary>Blok dilimleri: kaktüsün hazır katmanlı çizimi varsa o, yoksa düz resim kalınlaştırılır.</summary>
    static Sprite[] StackSlices(TileType type)
    {
        if (TerrainMap.IsPrickly(type))
            return StackLibrary.Get("t_cactus") ?? StackLibrary.Extrude(SpriteLibrary.Get("t_cactus"), CactusLayers);
        return StackLibrary.Extrude(SpriteOr(WallSprite(type), "t_woodwall"), WallLayers);
    }

    /// <summary>Ev duvarının resmi (tahta, taş, kerpiç).</summary>
    static string WallSprite(TileType type)
    {
        switch (type)
        {
            case TileType.StoneWall: return "t_stonewall";
            case TileType.AdobeWall: return "t_adobewall";
            default: return "t_woodwall";
        }
    }

    /// <summary>Çukur gibi çizilen karo: uçurum ya da havuz (lav, dondurucu su, bataklık kumu).</summary>
    static bool IsHole(TileType type) => type == TileType.Chasm || TerrainMap.IsPool(type);

    /// <summary>
    /// Güneyinde uçurum ya da lav olan zemin karosu, aşağı doğru inen bir yüz olarak çizilir: aynı resim katman katman 1 piksel
    /// aşağıda ve gittikçe koyu tekrar edilir (uçurumda derin, lavda sığ). Böylece uçurum çukur, lav çökük havuz gibi görünür.
    /// </summary>
    void RefreshCliff(int x, int y)
    {
        int index = map.Index(x, y);
        TileType here = map.At(x, y);
        TileType south = map.InBounds(x, y - 1) ? map.At(x, y - 1) : here;
        bool hereIsHole = IsHole(here);
        int depth = hereIsHole ? 0 : south == TileType.Chasm ? ChasmDepth : TerrainMap.IsPool(south) ? LavaDepth : 0;

        // Karo ya da güneyi değişmiş olabilir (çimen kömürleşti, uçurum kapandı): yüzü baştan kur.
        Sprite face = tiles[index].sprite;
        if (cliffs[index] != null)
        {
            Destroy(cliffs[index]);
            cliffs[index] = null;
        }
        cliffDepths[index] = depth;
        if (depth == 0 || face == null) return;

        var root = new GameObject($"Uçurum yüzü {x},{y}");
        root.transform.SetParent(transform, false);
        root.transform.position = map.CellCenter(x, y);
        for (int i = 1; i <= depth; i++)
        {
            var layer = new GameObject("kat " + i);
            layer.transform.SetParent(root.transform, false);
            layer.transform.localPosition = new Vector3(0f, -i * Pixel, 0f);
            var sr = layer.AddComponent<SpriteRenderer>();
            sr.sprite = face;
            float shade = Mathf.Lerp(0.75f, 0.25f, (float)i / depth); // Aşağı indikçe karanlık
            sr.color = new Color(shade, shade * 0.95f, shade * 0.9f, 1f);
            sr.sortingOrder = TerrainOrder - i; // Zeminin altında; yukarıdaki kat aşağıdakinin üstünde
            sr.sortingLayerID = tiles[index].sortingLayerID;
        }
        cliffs[index] = root;
    }

    /// <summary>
    /// Kapı karesi hâlâ evin zeminiyse (yanıp kömürleşmediyse) kapı resmiyle çizilir. Resimde içerisi üstte, eşik altta (kapılar hep
    /// güney duvarında). Temanın resmi yoksa köyünki, o da yoksa zemin resmi kalır.
    /// </summary>
    void ApplyDoorSprite(SpriteRenderer sr, int x, int y, TileType type, MapTheme theme)
    {
        if (!TerrainMap.IsBuiltFloor(type) || !doorTiles.TryGetValue(map.Index(x, y), out bool left)) return;

        Sprite sprite = SpriteOr(theme.DoorSprite(left), MapTheme.Village.DoorSprite(left));
        if (sprite != null) sr.sprite = sprite;
    }

    /// <summary>Karenin duvarı yıkıldıysa (ya da yanıp çöktüyse) üstündeki çatı kiremidini kaldırır.</summary>
    void RemoveBrokenRoofCell(int x, int y)
    {
        int index = map.Index(x, y);
        if (!roofCells.TryGetValue(index, out GameObject anchor)) return;

        int house = map.HouseIndexAt(x, y);
        if (house >= 0 && !RoofRules.IsBrokenRoofCell(map, map.Houses[house], x, y)) return;

        if (anchor != null) Destroy(anchor);
        roofCells.Remove(index);
    }

    /// <summary>
    /// Boss duvar yıktı: her yıkılan karede (en çok <see cref="GameConfig.houseBreakMaxFxCells"/>) duvarın renginde toz bulutu ve kırıntı,
    /// bir darbe halkası; tek bir kamera sarsıntısı ve ses (ev çöktüyse daha güçlü sarsıntı ve patlama sesi).
    /// </summary>
    void OnWallsDemolished(IReadOnlyList<DemolishedCell> cells, int collapsedHouses)
    {
        if (map == null || cells == null || cells.Count == 0) return;
        GameConfig config = GameConfigLoader.Get();

        // Çok kare birden yıkıldıysa (ev çöktü) eşit aralıklarla seçilen karelerde göster.
        int shown = Mathf.Min(cells.Count, Mathf.Max(1, config.houseBreakMaxFxCells));
        Vector2 sum = Vector2.zero;
        for (int i = 0; i < shown; i++)
        {
            DemolishedCell cell = cells[i * cells.Count / shown];
            Vector2 at = map.CellCenter(cell.X, cell.Y);
            sum += at;
            Color color = DebrisColor(cell.Wall);

            FogPuff.Spawn(at, new Color(color.r, color.g, color.b, 0.55f), config.houseBreakDustSize, config.houseBreakDustSeconds);
            ImpactEffect.Spawn(at, config.houseBreakDustSize * 0.6f, false);
            for (int d = 0; d < config.houseBreakDebrisPerCell; d++)
            {
                Vector2 direction = UnityEngine.Random.insideUnitCircle.normalized;
                Color tint = Color.Lerp(color, Color.black, UnityEngine.Random.Range(0f, 0.35f));
                BloodDrop.Spawn(at, direction * UnityEngine.Random.Range(1.5f, 4f), UnityEngine.Random.Range(0.3f, 0.8f),
                                UnityEngine.Random.Range(3f, 6f), UnityEngine.Random.Range(0.1f, 0.2f), tint, false);
            }
        }

        Vector2 center = sum / shown;
        bool collapsed = collapsedHouses > 0;
        CameraShake.Shake(collapsed ? config.houseCollapseShakeAmplitude : config.houseBreakShakeAmplitude,
                          collapsed ? config.houseCollapseShakeSeconds : config.houseBreakShakeSeconds, center);
        GameAudio.Play(collapsed ? SoundId.Explosion : SoundId.Hit, config.houseBreakVolume, config.audioSameSoundCooldown);
    }

    /// <summary>Yıkılan duvarın kırıntı rengi: tahta kahverengi, taş gri, kerpiç toprak rengi.</summary>
    static Color DebrisColor(TileType wall)
    {
        switch (wall)
        {
            case TileType.StoneWall: return new Color(0.62f, 0.63f, 0.66f);
            case TileType.AdobeWall: return new Color(0.80f, 0.62f, 0.42f);
            default: return new Color(0.55f, 0.37f, 0.20f);
        }
    }

    GameObject CreateFlame(int x, int y)
    {
        var go = new GameObject($"Alev {x},{y}");
        go.transform.SetParent(transform, false);
        go.transform.position = map.CellCenter(x, y);

        var sr = go.AddComponent<SpriteRenderer>();
        sr.sortingOrder = FireOrder;
        go.AddComponent<SpriteAnimator>().SetFrames(SpriteLibrary.GetFrames("t_fire"));
        LightEmitter.AttachEvent(go, FireLightEvent); // Yanan karo turuncu aydınlatır (alev sönünce kapanır)
        return go;
    }

    void Refresh(int x, int y)
    {
        SpriteRenderer sr = tiles[map.Index(x, y)];
        TileType type = map.At(x, y);
        sr.sortingOrder = IsHole(type) ? HoleOrder : TerrainOrder;
        RefreshWallStack(x, y, type);
        MapTheme theme = map.Theme;
        MapTheme village = MapTheme.Village;

        // Eski animasyonu temizle (lav → kömür gibi bir değişim olursa).
        var old = sr.GetComponent<SpriteAnimator>();
        if (old != null) Destroy(old);

        // Lav havuzu ışık yayar (seyrek: her karede değil, bir atlayarak; havuz yine de bütünüyle aydınlanır).
        bool lit = type == TileType.Lava && (x + y) % LavaLightSpacing == 0 && x % LavaLightSpacing == 0;
        LightEmitter.Attach(sr.gameObject, lit ? LightCatalog.Rules.Event(LavaLightEvent) : null);

        bool animated = false;
        switch (type)
        {
            case TileType.Path: sr.sprite = SpriteOr(theme.PathSprite, village.PathSprite); break;
            case TileType.WoodFloor: sr.sprite = SpriteLibrary.Get("t_wood"); break;
            case TileType.StoneFloor: sr.sprite = SpriteOr("t_stone", "t_path"); break;
            case TileType.AdobeFloor: sr.sprite = SpriteOr("t_adobe", "t_wood"); break;
            case TileType.WoodWall:
            case TileType.StoneWall:
            case TileType.AdobeWall:
                sr.sprite = SpriteOr(WallSprite(type), "t_woodwall");
                break;
            case TileType.CharredFloor: sr.sprite = SpriteLibrary.Get("t_charred"); break;
            case TileType.Ice: sr.sprite = SpriteOr("t_ice", theme.GroundSprite); break;
            case TileType.Cactus: sr.sprite = SpriteOr(theme.GroundSprite, village.GroundSprite); break; // Kaktüs bloğu üstünde
            case TileType.Chasm:
                // Üstündeki karo uçurum değilse kaya dudağı çiz.
                sr.sprite = SpriteLibrary.Get(map.At(x, y + 1) == TileType.Chasm ? "t_chasm" : "t_chasm_edge");
                break;
            case TileType.Lava:
                sr.gameObject.AddComponent<SpriteAnimator>().SetFrames(SpriteLibrary.GetFrames("t_lava"));
                animated = true;
                break;
            case TileType.FreezingWater:
                sr.gameObject.AddComponent<SpriteAnimator>().SetFrames(FramesOr("t_water", "t_lava"));
                animated = true;
                break;
            case TileType.Quicksand:
                sr.gameObject.AddComponent<SpriteAnimator>().SetFrames(FramesOr("t_quicksand", "t_lava"));
                animated = true;
                break;
            default:
                bool alt = (x * 7 + y * 13) % 3 == 0;
                sr.sprite = alt ? SpriteOr(theme.GroundAltSprite, village.GroundAltSprite) : SpriteOr(theme.GroundSprite, village.GroundSprite);
                break;
        }

        if (!animated) sr.sprite = SurfaceNormals.Lit(sr.sprite); // Yüksek kalitede kabartma (animasyonlu sıvılar hariç)
        ApplyDoorSprite(sr, x, y, type, theme);
        RefreshCliff(x, y); // Karonun resmi belli olduktan sonra: uçurum yüzü o resimden yapılır
    }
}
