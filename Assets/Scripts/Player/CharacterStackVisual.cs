using UnityEngine;

/// <summary>
/// Karakterin 3D piksel (sprite stacking) görüntüsü: düz resmin yerine katmanlı yuvarlak bir gövde çizer. Gövde yürüdüğü yöne
/// döner (gözler öne bakar), yürürken hafifçe zıplar. Rengi (oyuncu rengi, kalkan, yanma, görünmezlik, hayalet) her kare düz
/// resmin renginden alınır; düz resim gizlenir ama yerinde kalır (kan/parçalanma onu kullanır). Araç sürerken, ölü bot gizliyken
/// ya da katmanlı çizim yoksa gövde çizilmez. Gövdenin iki kolu ve yumruğu <see cref="CharacterArmsVisual"/>'dadır; itişte
/// <see cref="Punch"/> gövdeyi vuruş yönüne çevirip yumruk attırır. Bekleme animasyonu ve emote pozu (<see cref="EmotePlayer"/>)
/// gövdeyi ezer, yatırır, döndürür ve kolları yerleştirir. Yaralar (<see cref="WoundVisual"/>) gövdenin üstüne biner; topallama
/// gövdeyi yürürken yana yatırır, "Kan ve yaralar: Kapalı"da yaralının rengi kararır. Yalnızca görüntüdür; tek kişilik sahnede ve ağda aynı çalışır.
/// </summary>
public class CharacterStackVisual : MonoBehaviour
{
    const string StackName = "char";
    const float TurnDegreesPerSecond = 720f;
    const float AimTurnDegreesPerSecond = 2160f; // Nişanda gövde fareyi neredeyse anında izler
    const float BobHeight = 0.06f;
    const float BobSpeed = 14f;
    const string NightLightEvent = "player_night";
    const float NightLightMinAlpha = 0.9f;

    SpriteRenderer body;
    SpriteStack stack;
    VehicleVisual vehicle;
    DisguiseVisual disguise;
    CharacterArmsVisual arms;
    EmotePlayer mood;
    WoundVisual wounds;
    LightEmitter nightLight;
    Vector3 lastPosition;
    float angle = -90f; // Başta kameraya (aşağı) bakar
    float bobPhase;
    float moving;

    public static CharacterStackVisual Attach(GameObject target)
    {
        var visual = target.GetComponent<CharacterStackVisual>();
        if (visual == null) visual = target.AddComponent<CharacterStackVisual>();
        return visual;
    }

    /// <summary>Katmanlı gövde (vuruş tepkisi rengini ve ölçeğini buna uygular); yoksa null.</summary>
    public SpriteStack Stack => stack;

    /// <summary>Gövdenin baktığı yön (birim vektör).</summary>
    public Vector2 FacingDirection => new Vector2(Mathf.Cos(angle * Mathf.Deg2Rad), Mathf.Sin(angle * Mathf.Deg2Rad));

    /// <summary>
    /// İtişin görüntüsü: gövde <paramref name="direction"/> yönüne döner (verilmezse baktığı yönde kalır) ve kollardan biri yumruk atar.
    /// </summary>
    public void Punch(Vector2? direction)
    {
        if (direction.HasValue && direction.Value.sqrMagnitude > 0.0001f)
            angle = Mathf.Atan2(direction.Value.y, direction.Value.x) * Mathf.Rad2Deg;
        if (arms != null && stack != null && stack.gameObject.activeInHierarchy) arms.Punch(); // Araçta/gizliyken yumruk yok
    }

    /// <summary>
    /// Nişan yönü (elinde menzilli silah varken fare): verilirse gövde, kolu ve silahı yürüme yönünden bağımsız buna döner;
    /// null ise yürüdüğü yöne. Sahibi (oyuncu, ağ karakteri) her kare söyler.
    /// </summary>
    public Vector2? AimDirection { get; set; }

    /// <summary>Gövdeyi anında bu yöne çevirir (atış anı); sonra yine yürüme ya da nişan yönüne döner.</summary>
    public void Face(Vector2 direction)
    {
        if (direction.sqrMagnitude > 0.0001f) angle = Mathf.Atan2(direction.y, direction.x) * Mathf.Rad2Deg;
    }

    /// <summary>Katmanlı çizim varsa düz resmi gizler (araç görüntüsü de bunu bilir).</summary>
    public bool Active => stack != null;

    void Start()
    {
        body = GetComponent<SpriteRenderer>();
        vehicle = GetComponent<VehicleVisual>();
        lastPosition = transform.position;

        Sprite[] slices = StackLibrary.Get(StackName);
        if (body == null || slices == null) return;

        stack = SpriteStack.Create(transform, "Gövde (katmanlı)", slices, body.sortingOrder, 1.1f, 1f, 0.7f);
        stack.Tilted = true; // 3/4 görünümde gövde biraz yükselir
        arms = CharacterArmsVisual.Attach(gameObject);
        arms.Build(stack); // Kollar gövdenin içinde: onunla döner, zıplar, gizlenir
        mood = EmotePlayer.Attach(gameObject); // Bekleme animasyonu ve emote pozu
        wounds = WoundVisual.Attach(gameObject); // Can göstergesi yerine karakterin üstünde yaralar
        wounds.Build(stack, mood, arms);
        SoftShadow.Attach(gameObject); // Yerde yumuşak gölge (grafik kalitesi Düşük'te yok)
        nightLight = LightEmitter.AttachEvent(gameObject, NightLightEvent); // Gece olaylarında çevresinde küçük ışık: karanlıkta da okunur
    }

    void LateUpdate()
    {
        if (stack == null || body == null) return;
        if (vehicle == null) vehicle = GetComponent<VehicleVisual>();

        if (disguise == null) disguise = GetComponent<DisguiseVisual>();

        bool driving = vehicle != null && vehicle.Driving;
        bool disguised = disguise != null && !string.IsNullOrEmpty(disguise.SpriteName); // Kamuflaj: yalnızca çalı görünür
        bool visible = body.enabled && !driving && !disguised;
        body.forceRenderingOff = true; // Düz resim hep gizli: yerine katmanlı gövde (ya da araç) çizilir
        if (stack.gameObject.activeSelf != visible) stack.gameObject.SetActive(visible);
        // Görünmez (saydam: hayalet, görünmezlik) karakterin ışığı yanmaz; yoksa yerini ele verir.
        if (nightLight != null) nightLight.enabled = visible && body.color.a >= NightLightMinAlpha;
        if (!visible) { lastPosition = transform.position; if (mood != null) mood.Hidden(); return; }

        stack.SortingOrder = body.sortingOrder;
        stack.SetTint(wounds != null ? wounds.Tinted(body.color) : body.color);

        // Yürüdüğü yöne dön.
        Vector3 moved = transform.position - lastPosition;
        lastPosition = transform.position;
        bool isMoving = moved.sqrMagnitude > 0.000004f && Time.deltaTime > 0f;
        bool frozen = HitStop.IsFrozen(gameObject); // Vuruş donması: dönüş ve zıplama bir an durur
        Vector2? aim = AimDirection;
        if (aim.HasValue && aim.Value.sqrMagnitude > 0.0001f && !frozen)
        {
            float target = Mathf.Atan2(aim.Value.y, aim.Value.x) * Mathf.Rad2Deg; // Fareye döner; geri geri yürüyüp ateş edilebilir
            angle = Mathf.MoveTowardsAngle(angle, target, AimTurnDegreesPerSecond * Time.deltaTime);
        }
        else if (isMoving && !frozen)
        {
            float target = Mathf.Atan2(moved.y, moved.x) * Mathf.Rad2Deg;
            angle = Mathf.MoveTowardsAngle(angle, target, TurnDegreesPerSecond * Time.deltaTime);
        }
        // Bekleme/emote pozu: gövdeyi ezer, yatırır, döndürür, kaldırır; kolları yerleştirir.
        CharacterPose pose = mood != null ? mood.Evaluate(isMoving, frozen ? 0f : Time.deltaTime, body.color.a) : CharacterPose.Neutral;
        float shownAngle = angle + pose.Turn;
        stack.Angle = shownAngle;

        // Yürürken zıpla, dururken yere in.
        if (!frozen)
        {
            moving = Mathf.MoveTowards(moving, isMoving ? 1f : 0f, Time.deltaTime * 6f);
            bobPhase += Time.deltaTime * BobSpeed * moving;
        }
        float parentScale = Mathf.Max(0.01f, transform.lossyScale.y);
        float lift = Mathf.Abs(Mathf.Sin(bobPhase)) * BobHeight * moving + pose.Lift;
        stack.transform.localPosition = new Vector3(pose.Shift / parentScale, lift / parentScale, 0f);
        float limp = wounds != null && !frozen ? wounds.Limp(bobPhase, moving) : 0f; // Yaralı topallar
        stack.transform.localRotation = Quaternion.Euler(0f, 0f, pose.Tilt + limp);
        stack.transform.localScale = new Vector3(pose.Scale.x, pose.Scale.y, 1f);
        if (arms != null) arms.Pose(shownAngle, bobPhase, moving, wounds != null ? wounds.Tinted(body.color) : body.color, pose);
    }

    void OnDisable()
    {
        if (body != null) body.forceRenderingOff = false;
        if (stack != null) stack.gameObject.SetActive(false);
    }
}
