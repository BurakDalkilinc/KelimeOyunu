using UnityEngine;

/// <summary>
/// Silah kutusunun görüntüsü: kutu paraşütle gökten iner, yerde gölgesi önceden belirip büyür; inince paraşüt uçup gider,
/// kutunun çevresinde halka ve "Silah kutusu" yazısı çıkar. Açma kuralı <see cref="WeaponDropField"/>'dadır; burası yalnızca
/// görüntü. Tek kişilik sahne kutunun kendisinden, ağ istemcisi yer fotoğrafından (<see cref="ThreatSpec.CratesType"/>) kurar.
/// </summary>
public class WeaponCrateView : MonoBehaviour
{
    const string CrateSprite = "weapon_crate";
    const string ParachuteSprite = "parachute";
    const float DropHeight = 6f;          // Kutu bu yükseklikten iner (birim)
    const float ParachuteOffset = 0.95f;  // Paraşüt kutunun bu kadar üstünde
    const float ParachuteLeaveSeconds = 0.7f;
    const float LandSquashSeconds = 0.25f;
    const float SwayDegrees = 9f;

    float fallTotal;
    float landLeft;
    float sinceLanding = -1f;
    float radius;
    Transform crate;
    Transform parachute;
    SpriteRenderer parachuteRenderer;
    Transform shadow;
    SpriteRenderer crateRenderer;
    GameObject ring;
    GameObject label;

    /// <summary>Tek kişilik sahne: kutunun kendisinden kurar.</summary>
    public void Initialize(WeaponDrop drop)
    {
        transform.position = drop.Position;
        Build(drop.Radius, drop.LandLeft, drop.FallSeconds);
    }

    /// <summary>
    /// Görüntüyü <paramref name="parent"/> altına kurar. <paramref name="landLeft"/> inişe kalan süre, <paramref name="fallTotal"/>
    /// toplam iniş süresi (sn). Ağ istemcisi de bunu çağırır.
    /// </summary>
    public static WeaponCrateView Attach(GameObject parent, float radius, float landLeft, float fallTotal)
    {
        var view = parent.AddComponent<WeaponCrateView>();
        view.Build(radius, landLeft, fallTotal);
        return view;
    }

    void Build(float openRadius, float left, float total)
    {
        radius = openRadius;
        fallTotal = Mathf.Max(0.01f, total);
        landLeft = Mathf.Clamp(left, 0f, fallTotal);

        shadow = new GameObject("Gölge").transform;
        shadow.SetParent(transform, false);
        var shadowRenderer = shadow.gameObject.AddComponent<SpriteRenderer>();
        shadowRenderer.sprite = SpriteFactory.Circle();
        shadowRenderer.color = new Color(0f, 0f, 0f, 0.35f);
        shadowRenderer.sortingOrder = 2;

        ring = new GameObject("Alan");
        ring.transform.SetParent(transform, false);
        ring.transform.localScale = Vector3.one * (radius * 2f);
        var ringRenderer = ring.AddComponent<SpriteRenderer>();
        ringRenderer.sprite = SpriteFactory.Circle();
        ringRenderer.color = ThreatText.GetZoneColor(ThreatSpec.CratesType);
        ringRenderer.sortingOrder = 2;
        UnlitSprite.Apply(ringRenderer); // İniş alanı gece de okunur

        crate = new GameObject("Kutu").transform;
        crate.SetParent(transform, false);
        crateRenderer = crate.gameObject.AddComponent<SpriteRenderer>();
        Sprite crateSprite = SpriteLibrary.Get(CrateSprite);
        crateRenderer.sprite = crateSprite != null ? crateSprite : SpriteLibrary.Get(ThreatSpec.WeaponsType);

        parachute = new GameObject("Paraşüt").transform;
        parachute.SetParent(crate, false);
        parachute.localPosition = new Vector3(0f, ParachuteOffset, 0f);
        parachuteRenderer = parachute.gameObject.AddComponent<SpriteRenderer>();
        parachuteRenderer.sprite = SpriteLibrary.Get(ParachuteSprite);

        label = BuildLabel(transform, radius);

        if (landLeft <= 0f) Land(skipAnimation: true);
        else
        {
            ring.SetActive(false);
            label.SetActive(false);
            crateRenderer.sortingOrder = 30;       // Havadayken her şeyin üstünde
            parachuteRenderer.sortingOrder = 29;
        }
        Pose();
    }

    static GameObject BuildLabel(Transform parent, float radius)
    {
        Font font = GameFont.Get();
        var labelObject = new GameObject("Etiket");
        labelObject.transform.SetParent(parent, false);
        labelObject.transform.localPosition = new Vector3(0f, radius + 0.35f, 0f);
        var text = labelObject.AddComponent<TextMesh>();
        text.font = font;
        text.fontSize = 64;
        text.characterSize = 0.08f;
        text.anchor = TextAnchor.MiddleCenter;
        text.alignment = TextAlignment.Center;
        text.color = Color.white;
        text.text = ThreatText.GetZoneName(ThreatSpec.CratesType);
        var meshRenderer = labelObject.GetComponent<MeshRenderer>();
        meshRenderer.sharedMaterial = font.material;
        meshRenderer.sortingOrder = 20;
        return labelObject;
    }

    void Update()
    {
        if (crate == null) return;

        if (landLeft > 0f)
        {
            landLeft = Mathf.Max(0f, landLeft - Time.deltaTime);
            if (landLeft <= 0f) Land(skipAnimation: false);
        }
        else if (sinceLanding >= 0f) sinceLanding += Time.deltaTime;

        Pose();
    }

    void Land(bool skipAnimation)
    {
        sinceLanding = skipAnimation ? ParachuteLeaveSeconds : 0f;
        ring.SetActive(true);
        label.SetActive(true);
        crateRenderer.sortingOrder = 3;
        parachuteRenderer.sortingOrder = 29;
    }

    /// <summary>Kutuyu, paraşütü ve gölgeyi iniş durumuna göre yerleştirir.</summary>
    void Pose()
    {
        float height = landLeft / fallTotal;                    // 1: tepede, 0: yerde
        float sway = Mathf.Sin(Time.time * 2.6f + transform.position.x) * SwayDegrees * height;
        crate.localPosition = new Vector3(0f, height * DropHeight, 0f);
        crate.localRotation = Quaternion.Euler(0f, 0f, sway);

        // Gölge yere yaklaştıkça büyür ve koyulaşır.
        float shadowSize = Mathf.Lerp(radius * 1.6f, radius * 0.6f, height);
        shadow.localScale = new Vector3(shadowSize, shadowSize * 0.5f, 1f);

        if (sinceLanding < 0f)
        {
            crate.localScale = Vector3.one;
            return;
        }

        // İnişte kısa bir ezilme.
        float squash = sinceLanding < LandSquashSeconds ? Mathf.Sin(sinceLanding / LandSquashSeconds * Mathf.PI) * 0.18f : 0f;
        crate.localScale = new Vector3(1f + squash, 1f - squash, 1f);

        // Paraşüt yukarı süzülüp kaybolur.
        float leave = Mathf.Clamp01(sinceLanding / ParachuteLeaveSeconds);
        parachute.localPosition = new Vector3(leave * 0.8f, ParachuteOffset + leave * 1.5f, 0f);
        Color c = parachuteRenderer.color;
        parachuteRenderer.color = new Color(c.r, c.g, c.b, 1f - leave);
        if (leave >= 1f && parachute.gameObject.activeSelf) parachute.gameObject.SetActive(false);
    }
}
