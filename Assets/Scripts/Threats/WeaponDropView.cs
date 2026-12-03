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
        icon = Build(transform, ThreatSpec.WeaponsType, drop.Radius);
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
    public static Transform Build(Transform parent, string type, float radius)
    {
        var ring = new GameObject("Alan");
        ring.transform.SetParent(parent, false);
        ring.transform.localScale = Vector3.one * (radius * 2f);
        var sr = ring.AddComponent<SpriteRenderer>();
        sr.sprite = SpriteFactory.Circle();
        sr.color = ThreatText.GetZoneColor(type);
        sr.sortingOrder = 2;

        var iconObject = new GameObject("Simge");
        iconObject.transform.SetParent(parent, false);
        var iconRenderer = iconObject.AddComponent<SpriteRenderer>();
        iconRenderer.sprite = SpriteLibrary.Get(type);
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
        label.text = ThreatText.GetZoneName(type);
        var meshRenderer = labelObject.GetComponent<MeshRenderer>();
        meshRenderer.sharedMaterial = font.material;
        meshRenderer.sortingOrder = 20;

        return iconObject.transform;
    }
}
