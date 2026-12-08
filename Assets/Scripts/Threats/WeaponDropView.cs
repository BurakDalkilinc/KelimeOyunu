using UnityEngine;

/// <summary>
/// Yere düşen silahı ekranda gösterir: renkli halka, tabanca simgesi (hafifçe zıplar) ve üstünde "Silah" yazısı.
/// Kapma kuralı <see cref="WeaponDropField"/>'dadır; burası yalnızca görüntü. Ağda istemci aynı görüntüyü
/// çözüm alanı fotoğrafından (<see cref="ThreatSpec.WeaponsType"/>) kurar.
/// </summary>
public class WeaponDropView : MonoBehaviour
{
    const float BobHeight = 0.12f;
    const float BobSpeed = 4f;

    Transform icon;
    float phase;

    public void Initialize(WeaponDrop drop)
    {
        transform.position = drop.Position;
        phase = drop.Position.x * 1.7f + drop.Position.y;
        icon = Build(transform, drop.SnapshotType, drop.Radius, drop.Item != null ? drop.Item.Word : null);
    }

    void Update()
    {
        if (icon == null) return;
        icon.localPosition = new Vector3(0f, Mathf.Abs(Mathf.Sin(Time.time * BobSpeed + phase)) * BobHeight, 0f);
    }

    /// <summary>
    /// Yerdeki silahın görüntüsünü <paramref name="parent"/> altına kurar (halka, simge, yazı); simgenin dönüşümünü döndürür.
    /// Tek kişilik sahne ve ağ istemcisi aynı görüntüyü kullanır.
    /// </summary>
    public static Transform Build(Transform parent, string type, float radius, WordEntry itemWord = null)
    {
        bool isItem = WeaponDrop.IsItemType(type); // Martının düşürdüğü eşya: kendi resmi ve adı
        var ring = new GameObject("Alan");
        ring.transform.SetParent(parent, false);
        ring.transform.localScale = Vector3.one * (radius * 2f);
        var sr = ring.AddComponent<SpriteRenderer>();
        sr.sprite = SpriteFactory.Circle();
        sr.color = ThreatText.GetZoneColor(isItem ? ThreatSpec.WeaponsType : type);
        sr.sortingOrder = 2;
        UnlitSprite.Apply(sr); // Eşya alanı gece de okunur

        var iconObject = new GameObject("Simge");
        iconObject.transform.SetParent(parent, false);
        var iconRenderer = iconObject.AddComponent<SpriteRenderer>();
        iconRenderer.sprite = isItem ? ItemSprite(type, itemWord) : SpriteLibrary.Get(type);
        iconRenderer.sortingOrder = 3;

        Font font = GameFont.Get();
        var labelObject = new GameObject("Etiket");
        labelObject.transform.SetParent(parent, false);
        labelObject.transform.localPosition = new Vector3(0f, radius + 0.35f, 0f);
        var label = labelObject.AddComponent<TextMesh>();
        label.font = font;
        label.fontSize = 64;
        label.characterSize = 0.08f;
        label.anchor = TextAnchor.MiddleCenter;
        label.alignment = TextAlignment.Center;
        label.color = Color.white;
        label.text = isItem ? ItemName(type, itemWord) : ThreatText.GetZoneName(type);
        var meshRenderer = labelObject.GetComponent<MeshRenderer>();
        meshRenderer.sharedMaterial = font.material;
        meshRenderer.sortingOrder = 20;

        return iconObject.transform;
    }

    /// <summary>Yerdeki eşyanın resmi: kalkan simgesi ya da kelimenin kendi resmi (yoksa tabanca).</summary>
    static Sprite ItemSprite(string type, WordEntry word)
    {
        if (WeaponDrop.ItemIdOf(type) == CarriedItem.ShieldId) return SpriteLibrary.Get("ui_status_shield");
        if (WeaponDrop.ItemIdOf(type) == CarriedItem.AmmoId) return SpriteLibrary.Get("ammo_box");
        string name = HudStatusCollector.WeaponSprite(word);
        Sprite[] frames = string.IsNullOrEmpty(name) ? null : SpriteLibrary.GetFrames(name);
        if (frames != null && frames.Length > 0) return frames[0];
        Sprite single = string.IsNullOrEmpty(name) ? null : SpriteLibrary.Get(name);
        return single != null ? single : SpriteLibrary.Get(ThreatSpec.WeaponsType);
    }

    /// <summary>Yerdeki eşyanın yazısı: kelimenin adı, "Mermi" ya da "Kalkan".</summary>
    static string ItemName(string type, WordEntry word)
    {
        if (WeaponDrop.ItemIdOf(type) == CarriedItem.AmmoId) return Loc.T("zone.ammo");
        if (WeaponDrop.ItemIdOf(type) == CarriedItem.ShieldId || word == null) return Loc.T("zone.shield");
        return word.LocalizedDisplay;
    }
}
