using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Büyük tehdidi herkese gösterir (kural işletmez, host'tan gelen fotoğrafı çizer): çözüm alanları (renkli daire, simge, "Kule 2/3"),
/// ilerleyen dalga bandı, ekranın üstünde kırmızı alarm yazısı ve etki anında beyaz parlama.
/// Görünüm tek kişilik sahnedeki <see cref="ThreatDirector"/>, <see cref="SafeZoneView"/> ve <see cref="WaveView"/> ile aynıdır.
/// </summary>
public class NetThreatRenderer : MonoBehaviour
{
    [SerializeField] NetTurnChannel channel;
    [SerializeField] GameConfig config;

    /// <summary>İsteğe bağlı: alarm yazısı (Arena arayüzündeki ThreatBanner). Boşsa IMGUI ile çizilir.</summary>
    [SerializeField] Text banner;

    /// <summary>İsteğe bağlı: etki anı parlaması (Arena arayüzündeki ThreatFlash). Boşsa IMGUI ile çizilir.</summary>
    [SerializeField] Image flash;

    sealed class ZoneView
    {
        public GameObject Root;
        public TextMesh Label;
    }

    readonly Dictionary<int, ZoneView> zones = new Dictionary<int, ZoneView>();
    readonly HashSet<int> seen = new HashSet<int>();
    readonly List<int> toRemove = new List<int>();
    Transform waveBand;
    RedLightView redLight;
    RaceTrack raceTrack;
    ArenaBounds arena;
    int appliedVersion = -1;
    int lastImpact;
    float flashAlpha;
    GUIStyle alarmStyle;
    Texture2D white;

    void Awake()
    {
        if (config != null) arena = new ArenaBounds(config.arenaSize);

        var go = new GameObject("Dalga");
        go.transform.SetParent(transform, false);
        var sr = go.AddComponent<SpriteRenderer>();
        sr.sprite = SpriteFactory.Square();
        sr.color = new Color(0.25f, 0.55f, 1f, 0.5f);
        sr.sortingOrder = 12;
        go.SetActive(false);
        waveBand = go.transform;

        white = new Texture2D(1, 1);
        white.SetPixel(0, 0, Color.white);
        white.Apply();
    }

    void OnDestroy()
    {
        foreach (ZoneView view in zones.Values)
            if (view.Root != null) Destroy(view.Root);
        zones.Clear();
        if (white != null) Destroy(white);
    }

    void Update()
    {
        if (channel == null) return;

        if (channel.ThreatVersion != appliedVersion)
        {
            appliedVersion = channel.ThreatVersion;
            ApplyZones(channel.LatestZones);
            ThreatStatus status = channel.LatestThreat;
            ApplyWave(status);
            ApplyRedLight(status);

            if (status.ImpactCount > lastImpact)
            {
                flashAlpha = 0.85f; // Etki anı: ekran parlar (temanın renginde)
                WordEntry impactWord = channel.FindWord(lastAlarmWordId);
                ThreatAtmosphere atmosphere = ThreatAtmosphere.Instance;
                if (atmosphere != null && impactWord != null && !string.IsNullOrEmpty(impactWord.fx))
                {
                    atmosphere.Impact(impactWord.fx);
                    flashColor = atmosphere.FlashColor;
                }
                else flashColor = Color.white;
            }
            lastImpact = status.ImpactCount;
            if (!string.IsNullOrEmpty(status.AlarmWordId)) lastAlarmWordId = status.AlarmWordId;
        }

        if (flashAlpha > 0f) flashAlpha = Mathf.Max(0f, flashAlpha - Time.deltaTime * 1.5f);

        if (flash != null) flash.color = new Color(flashColor.r, flashColor.g, flashColor.b, flashAlpha);
        ReportAtmosphere();
        if (banner != null) PunchText.Of(banner).Set(AlarmText(), channel.LatestThreat.AlarmWordId); // Yeni uyarı "punch" ile girer
    }

    string lastAlarmWordId = "";
    Color flashColor = Color.white;

    /// <summary>Uyarıdaki/süren tehdidin havası (ekran tonu, parçacıklar) — tek kişilikteki gibi.</summary>
    void ReportAtmosphere()
    {
        ThreatStatus status = channel.LatestThreat;
        if (string.IsNullOrEmpty(status.AlarmWordId)) return;
        WordEntry word = channel.FindWord(status.AlarmWordId);
        if (word == null || string.IsNullOrEmpty(word.fx)) return;

        float total = word.stats != null ? word.stats.warningSeconds : 0f;
        float progress = total > 0f && status.AlarmSeconds > 0 ? 1f - status.AlarmSeconds / total : 1f;
        ThreatAtmosphere.Instance?.Report(word.fx, progress);
    }

    string AlarmText()
    {
        ThreatStatus status = channel.LatestThreat;
        if (string.IsNullOrEmpty(status.AlarmWordId)) return string.Empty;

        WordEntry word = channel.FindWord(status.AlarmWordId);
        return word == null ? string.Empty : ThreatText.GetAlarm(word, status.AlarmSeconds);
    }

    void ApplyZones(IReadOnlyList<ZoneSnapshot> snapshots)
    {
        seen.Clear();

        foreach (ZoneSnapshot z in snapshots)
        {
            seen.Add(z.Id);
            if (!zones.TryGetValue(z.Id, out ZoneView view))
            {
                view = BuildZone(z);
                zones[z.Id] = view;
            }

            if (WeaponDrop.IsItemType(z.Type) || z.Type == ThreatSpec.CratesType) continue; // Eşyanın/kutunun yazısı kendinde
            view.Label.text = z.Type == ThreatSpec.WeaponsType ? ThreatText.GetZoneName(z.Type) // Yerdeki silah: doluluk yok
                            : ThreatText.GetZoneLabel(z.Type, z.Occupied, z.Capacity);
        }

        toRemove.Clear();
        foreach (int id in zones.Keys)
            if (!seen.Contains(id)) toRemove.Add(id);
        foreach (int id in toRemove)
        {
            Destroy(zones[id].Root);
            zones.Remove(id);
        }
    }

    /// <summary>Yerdeki eşyanın kelimesi (kalkansa null).</summary>
    WordEntry FindItemWord(string id)
    {
        return id == CarriedItem.ShieldId || id == CarriedItem.AmmoId || channel == null ? null : channel.FindWord(id);
    }

    ZoneView BuildZone(ZoneSnapshot z)
    {
        var root = new GameObject("Çözüm: " + ThreatText.GetZoneName(z.Type));
        root.transform.SetParent(transform, false);
        root.transform.position = new Vector3(z.X, z.Y, 0f);

        // Paraşütle inen silah kutusu: Capacity toplam iniş, Occupied inişe kalan süre (sn x 100).
        if (z.Type == ThreatSpec.CratesType)
        {
            WeaponCrateView.Attach(root, z.Radius, z.Occupied / 100f, z.Capacity / 100f);
            return new ZoneView { Root = root, Label = root.GetComponentInChildren<TextMesh>(true) };
        }

        // Yerdeki silah tek kişilik sahnedeki görüntüyle aynı çizilir.
        if (z.Type == ThreatSpec.WeaponsType || WeaponDrop.IsItemType(z.Type)) // Martının düşürdüğü eşya da
        {
            WordEntry itemWord = WeaponDrop.IsItemType(z.Type) ? FindItemWord(WeaponDrop.ItemIdOf(z.Type)) : null;
            WeaponDropView.Build(root.transform, z.Type, z.Radius, itemWord);
            return new ZoneView { Root = root, Label = root.GetComponentInChildren<TextMesh>() };
        }

        var body = new GameObject("Alan");
        body.transform.SetParent(root.transform, false);
        body.transform.localScale = Vector3.one * (z.Radius * 2f);
        var sr = body.AddComponent<SpriteRenderer>();
        sr.sprite = SpriteFactory.Circle();
        sr.color = ThreatText.GetZoneColor(z.Type);
        sr.sortingOrder = 2;

        Sprite icon = ZoneIcon.For(z.Type, new Vector2(z.X, z.Y)); // Eşyada kanepe/masa/sandalye yerden seçilir
        if (icon != null)
        {
            var iconObject = new GameObject("Simge");
            iconObject.transform.SetParent(root.transform, false);
            iconObject.transform.localScale = Vector3.one * Mathf.Max(1f, Mathf.Round(z.Radius));
            var iconRenderer = iconObject.AddComponent<SpriteRenderer>();
            iconRenderer.sprite = icon;
            iconRenderer.sortingOrder = 3;
        }

        Font font = GameFont.Get();
        var labelObject = new GameObject("Etiket");
        labelObject.transform.SetParent(root.transform, false);
        labelObject.transform.localPosition = new Vector3(0f, z.Radius + 0.4f, 0f);
        var label = labelObject.AddComponent<TextMesh>();
        label.font = font;
        label.fontSize = 64;
        label.characterSize = 0.1f;
        label.anchor = TextAnchor.MiddleCenter;
        label.alignment = TextAlignment.Center;
        label.color = Color.white;
        var meshRenderer = labelObject.GetComponent<MeshRenderer>();
        meshRenderer.sharedMaterial = font.material;
        meshRenderer.sortingOrder = 20;

        return new ZoneView { Root = root, Label = label };
    }

    /// <summary>Dalga bandını ön yüzün arkasına koyar: ilerleme yönünde Thickness kalınlığında, diğer yönde arenayı boydan boya kaplar.</summary>
    void ApplyWave(ThreatStatus status)
    {
        if (!status.WaveActive || arena == null)
        {
            waveBand.gameObject.SetActive(false);
            return;
        }

        waveBand.gameObject.SetActive(true);
        Vector2 direction = new Vector2(status.WaveDirX, status.WaveDirY);
        bool horizontal = Mathf.Abs(direction.x) > 0.5f; // Sağa/sola ilerleyen dalga dikey bir bant olur.

        float length = (horizontal ? arena.HalfSize.y : arena.HalfSize.x) * 2f + 2f;
        waveBand.position = direction * (status.WaveFront - WaveEffect.Thickness * 0.5f);
        waveBand.localScale = horizontal
            ? new Vector3(WaveEffect.Thickness, length, 1f)
            : new Vector3(length, WaveEffect.Thickness, 1f);
    }

    /// <summary>Kırmızı ışık yarışı (pist, lamba-robot, bitiş çizgisi): tek kişilikteki görünümün aynısı.</summary>
    void ApplyRedLight(ThreatStatus status)
    {
        if (status.Light == (int)LightPhase.None && redLight == null) return;
        if (redLight == null) redLight = RedLightView.Create(transform, arena, config);
        if (raceTrack == null && arena != null && config != null) raceTrack = RaceTrack.Build(arena, config); // Pist ayarlardan: host'unkiyle aynı
        redLight.Show((LightPhase)status.Light, raceTrack);
    }

    void OnGUI()
    {
        // uGUI afiş ve parlama atanmışsa onlar gösterir.
        if (channel == null || (banner != null && flash != null)) return;

        if (flashAlpha > 0f)
        {
            Color previous = GUI.color;
            GUI.color = new Color(1f, 1f, 1f, flashAlpha);
            GUI.DrawTexture(new Rect(0, 0, Screen.width, Screen.height), white);
            GUI.color = previous;
        }

        ThreatStatus status = channel.LatestThreat;
        if (string.IsNullOrEmpty(status.AlarmWordId)) return;

        WordEntry word = channel.FindWord(status.AlarmWordId);
        if (word == null) return;

        if (alarmStyle == null)
        {
            alarmStyle = new GUIStyle(GUI.skin.label) { font = GameFont.Get(), fontSize = 30, alignment = TextAnchor.UpperCenter, wordWrap = true };
            alarmStyle.normal.textColor = new Color(1f, 0.3f, 0.25f);
        }

        GUI.Label(new Rect(0, Screen.height * 0.18f, Screen.width, 80), ThreatText.GetAlarm(word, status.AlarmSeconds), alarmStyle);
    }
}
