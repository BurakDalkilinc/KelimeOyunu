using UnityEngine;

/// <summary>
/// Kutu silahının nişan çizgisi: silahı tutanın önünde, baktığı yönde ince kesikli bir çizgi. Hedef olan oyuncu görüp kaçabilsin
/// diye herkese çizilir. Yön gövdenin yönünden (<see cref="CharacterArmsVisual.BodyAngle"/>; yoksa <see cref="IFacing"/>) gelir,
/// böylece ağ istemcisinde de çalışır. Çizilip çizilmeyeceğini sahibi <see cref="Visible"/> ile her kare söyler.
/// </summary>
public class AimLineVisual : MonoBehaviour
{
    const int DashCount = 9;
    const float StartOffset = 0.6f;   // Namlunun biraz önünden başlar (birim)
    const float DashWidth = 0.06f;
    const float DashFill = 0.55f;     // Her kesitin dolu payı
    static readonly Color LineColor = new Color(1f, 0.85f, 0.3f, 0.75f);

    readonly Transform[] dashes = new Transform[DashCount];
    readonly SpriteRenderer[] renderers = new SpriteRenderer[DashCount];
    bool built;
    float length = 6f;

    /// <summary>Çizgi görünsün mü (elinde kutu silahı var ve hayatta)?</summary>
    public bool Visible { get; set; }

    public static AimLineVisual Attach(GameObject target)
    {
        var line = target.GetComponent<AimLineVisual>();
        if (line == null) line = target.AddComponent<AimLineVisual>();
        return line;
    }

    void Build()
    {
        GameConfig config = GameConfigLoader.Get();
        if (config != null) length = config.crateAimLineLength;
        for (int i = 0; i < DashCount; i++)
        {
            var go = new GameObject("Nişan çizgisi");
            go.transform.SetParent(transform, false);
            renderers[i] = go.AddComponent<SpriteRenderer>();
            renderers[i].sprite = SpriteFactory.Square();
            renderers[i].sortingOrder = 4;
            UnlitSprite.Apply(renderers[i]); // Nişan çizgisi karanlıkta da görünür
            dashes[i] = go.transform;
        }
        built = true;
    }

    void LateUpdate()
    {
        if (!Visible || length <= 0f)
        {
            if (built) for (int i = 0; i < DashCount; i++) dashes[i].gameObject.SetActive(false);
            return;
        }
        if (!built) Build();

        Vector2 forward = Direction();
        float degrees = Mathf.Atan2(forward.y, forward.x) * Mathf.Rad2Deg;
        float parentScale = Mathf.Max(0.01f, transform.lossyScale.x);
        float step = length / DashCount;
        float pulse = 0.75f + 0.25f * Mathf.Sin(Time.time * 8f);

        for (int i = 0; i < DashCount; i++)
        {
            float along = StartOffset + step * (i + 0.5f);
            dashes[i].gameObject.SetActive(true);
            dashes[i].position = transform.position + (Vector3)(forward * along);
            dashes[i].rotation = Quaternion.Euler(0f, 0f, degrees);
            dashes[i].localScale = new Vector3(step * DashFill / parentScale, DashWidth / parentScale, 1f);
            float fade = 1f - i / (float)DashCount * 0.7f; // Uca doğru solar
            renderers[i].color = new Color(LineColor.r, LineColor.g, LineColor.b, LineColor.a * fade * pulse);
        }
    }

    Vector2 Direction()
    {
        var arms = GetComponent<CharacterArmsVisual>();
        if (arms != null && arms.Built)
        {
            float radians = arms.BodyAngle * Mathf.Deg2Rad;
            return new Vector2(Mathf.Cos(radians), Mathf.Sin(radians));
        }
        var facing = GetComponent<IFacing>();
        Vector2 dir = facing != null ? facing.FacingDirection : Vector2.up;
        return dir.sqrMagnitude > 0.0001f ? dir.normalized : Vector2.up;
    }
}
