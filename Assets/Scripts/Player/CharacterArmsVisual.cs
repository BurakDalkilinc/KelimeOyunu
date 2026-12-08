using UnityEngine;

/// <summary>
/// Karakterin iki kısa kolu ve yumruğu (yalnızca görüntü): gövdeyle aynı katmanlı (voxel) stilde, kol gövde renginde, yumruk biraz
/// daha açık. Kollar gövdenin içindedir (<see cref="CharacterStackVisual"/> kurar ve her kare yerleştirir): gövdeyle döner, yürürken
/// zıplama ritmiyle öne-arkaya sallanır, gövde gizlenince (araç, kamuflaj, gizli hayalet) onlar da gizlenir, saydamlığı ve rengi
/// gövdeninkidir. İtişte <see cref="Punch"/> yumruk atar (zamanlama <see cref="PunchAnimation"/>'da): en ileriye uzandığı anda
/// ucunda küçük bir "pat" yıldızı çıkar. Silah tutarken sağ el silahı tutar (resmi ele bağlanır), yumruğu sol el atar. Bekleme ve
/// emote pozları (<see cref="CharacterPose"/>) kolları başka yere götürebilir (havada, başta, belde); silah tutan el ve yumruk atan
/// el pozdan etkilenmez. Parçalanmış karakterde kol kopar (<see cref="SeveredArms"/>, <see cref="WoundVisual"/> söyler): kol ve
/// yumruk gizlenir, omuzda güdük görünür; sağ kol da koptuysa silah güdükte durur.
/// </summary>
public class CharacterArmsVisual : MonoBehaviour
{
    const string FistStackName = "char_fist";
    const string ArmStackName = "char_arm";
    const string PatEffect = "fx_punch";
    const float PatFrameSeconds = 0.035f;

    // Yerleşim (birim; gövde 1,1 birim çapında çizilir). Yön: ileri = baktığı yön, yan = sola dik.
    const float PieceWorldSize = 0.55f;     // 8 piksellik parça, gövdeyle aynı piksel boyunda
    const float PixelsPerLayer = 0.7f;
    const float ShoulderSide = 0.3f;
    const float RestForward = 0.16f;
    const float RestSide = 0.42f;
    const float StrikeSide = 0.2f;          // Vuruşta yumruk gövdenin önüne doğru içeri girer
    const float HoldForward = 0.3f;         // Silah tutan el önde durur
    const float HoldSide = 0.3f;
    const float Lift = 0.12f;               // Ekranda gövdenin orta yüksekliği
    const float BehindThreshold = 0.02f;    // Yumruk bu kadar "yukarıda" (kameradan uzakta) ise gövdenin arkasına çizilir
    const int FrontOrder = 40;
    const int BehindOrder = -12;
    const float WeaponForward = 0.16f;
    const float WeaponLift = 0.06f;
    const float ArmShade = 0.9f;            // Kol gövdeden bir tık koyu: yumrukla gövde arasında ayrılsın
    const float BottomShade = 0.7f;
    const float DroopForward = -0.04f;      // Parçalanmışken sol kol sarkar: biraz geride, dışarıda ve aşağıda, sallanmaz
    const float DroopSide = 0.47f;
    const float DroopDrop = -0.07f;
    const float StumpPatForward = 0.3f;     // İki kol da yokken yumruğun "pat" yıldızı güdüğün bu kadar önünde
    const string StumpSprite = "wound_stump";
    const string CartoonSuffix = "_c";

    readonly Hand[] hands = new Hand[2];
    readonly SpriteRenderer[] stumps = new SpriteRenderer[2];
    string shownStump;
    GameConfig config;
    PunchAnimation punch;
    SpriteRenderer weapon;
    string shownWeapon;
    float angle = -90f;
    bool built;

    class Hand
    {
        public SpriteStack Fist;
        public SpriteStack Arm;
    }

    public static CharacterArmsVisual Attach(GameObject target)
    {
        var arms = target.GetComponent<CharacterArmsVisual>();
        if (arms == null) arms = target.AddComponent<CharacterArmsVisual>();
        return arms;
    }

    /// <summary>Sol kol sarksın mı (ağır yaralı, <see cref="WoundVisual"/>)? Yumruk atarken ve emote pozunda sarkmaz.</summary>
    public bool DroopArm { get; set; }

    /// <summary>Kopmuş kol sayısı: 0, 1 (sol) ya da 2 (iki kol). <see cref="WoundRules.SeveredArms"/>.</summary>
    public int SeveredArms { get; set; }

    /// <summary>Güdük çizgi film resmiyle mi çizilsin (sargı düğümü, kan yok)?</summary>
    public bool CartoonStumps { get; set; }

    /// <summary>Son karede gövdenin rengi (kopan kol bu renge boyanır).</summary>
    public Color LastTint { get; private set; } = Color.white;

    /// <summary>Omzun (güdüğün) dünyadaki yeri; kol koparken parça ve kan buradan çıkar.</summary>
    public Vector3 ShoulderWorld(int hand)
    {
        SpriteRenderer stump = hand >= 0 && hand < stumps.Length ? stumps[hand] : null;
        return stump != null ? stump.transform.position : transform.position;
    }

    /// <summary>Elde tutulan silahın resim adı (boş = silah yok). Sahibi (oyuncu, bot, ağ) her kare söyler.</summary>
    public string HeldWeaponSprite { get; set; }

    /// <summary>Yumruk şu an oynuyor mu (deneme için)?</summary>
    public bool IsPunching => punch != null && punch.IsPlaying;

    /// <summary>Gövdenin (ve silah tutan elin) baktığı yön, derece (0 = sağ). Nişan çizgisi buna bakar.</summary>
    public float BodyAngle => angle;

    /// <summary>Kollar kuruldu mu (katmanlı çizimleri bulundu mu)?</summary>
    public bool Built => built;

    bool HoldingWeapon => !string.IsNullOrEmpty(HeldWeaponSprite) && weapon != null && weapon.sprite != null;

    /// <summary>Kolları gövde yığınının içine kurar (çizimler yoksa kol çizilmez, oyun aynen çalışır).</summary>
    public void Build(SpriteStack body)
    {
        if (built || body == null) return;
        Sprite[] fistSlices = StackLibrary.Get(FistStackName);
        Sprite[] armSlices = StackLibrary.Get(ArmStackName);
        if (fistSlices == null || armSlices == null) return;

        config = GameConfigLoader.Get();
        punch = new PunchAnimation(config.punchSeconds, config.punchWindupFraction, config.punchStrikeFraction);
        for (int i = 0; i < hands.Length; i++)
        {
            string side = i == PunchAnimation.RightHand ? "Sağ" : "Sol";
            hands[i] = new Hand
            {
                Arm = SpriteStack.Create(body.transform, side + " kol", armSlices, FrontOrder, PieceWorldSize, PixelsPerLayer, BottomShade),
                Fist = SpriteStack.Create(body.transform, side + " yumruk", fistSlices, FrontOrder + 2, PieceWorldSize, PixelsPerLayer, BottomShade),
            };
        }

        for (int i = 0; i < stumps.Length; i++)
        {
            var stumpGo = new GameObject(i == PunchAnimation.RightHand ? "Sağ güdük" : "Sol güdük");
            stumpGo.transform.SetParent(body.transform, false);
            stumps[i] = stumpGo.AddComponent<SpriteRenderer>();
            stumps[i].enabled = false;
        }

        var weaponGo = new GameObject("Eldeki silah");
        weaponGo.transform.SetParent(body.transform, false);
        weapon = weaponGo.AddComponent<SpriteRenderer>();
        built = true;
    }

    /// <summary>Yumruk atar (sıradaki el; silah tutarken hep sol el). Gövdeyi vuruş yönüne döndürmek <see cref="CharacterStackVisual"/>'ın işi.</summary>
    public void Punch()
    {
        if (!built) return;
        punch.Configure(config.punchSeconds, config.punchWindupFraction, config.punchStrikeFraction);
        punch.Start(WoundRules.PunchHand(SeveredArms, HoldingWeapon));
    }

    /// <summary>
    /// Kolları yerleştirir (gövde her kare çağırır). <paramref name="bodyAngle"/> gövdenin yönü (derece), <paramref name="walkPhase"/>
    /// zıplama evresi, <paramref name="moving"/> 0-1 yürüme payı, <paramref name="tint"/> gövdenin rengi (saydamlık dahil).
    /// Vuruş donmasında gövde zıplama evresini durdurur: sallanma da durur, yumruk sürer. <paramref name="pose"/> bekleme/emote pozu.
    /// </summary>
    public void Pose(float bodyAngle, float walkPhase, float moving, Color tint, CharacterPose pose = default)
    {
        if (!built) return;
        angle = bodyAngle;

        if (punch.Tick(Time.deltaTime)) SpawnPat();
        LastTint = tint;
        UpdateStumpSprite();

        float radians = angle * Mathf.Deg2Rad;
        var forward = new Vector2(Mathf.Cos(radians), Mathf.Sin(radians));
        var left = new Vector2(-forward.y, forward.x);
        float swing = Mathf.Sin(walkPhase) * config.armSwingAmount * moving;

        Color armTint = new Color(tint.r * ArmShade, tint.g * ArmShade, tint.b * ArmShade, tint.a);
        Color fistTint = Color.Lerp(tint, Color.white, config.fistLighten);
        fistTint.a = tint.a;

        for (int i = 0; i < hands.Length; i++)
        {
            Hand hand = hands[i];
            float sideSign = i == PunchAnimation.LeftHand ? 1f : -1f;
            bool holds = i == PunchAnimation.RightHand && HoldingWeapon;

            float along = holds ? HoldForward : RestForward + swing * sideSign;
            float across = holds ? HoldSide : RestSide;
            float raise = 0f;
            ArmPose posed = pose.Arm(i);
            bool punching = punch.IsPlaying && punch.Hand == i;
            if (posed.Active && !holds && !punching)
            {
                along = posed.Forward;
                across = posed.Side;
                raise = posed.Lift;
            }
            else if (DroopArm && i == PunchAnimation.LeftHand && !holds && !punching)
            {
                along = DroopForward;
                across = DroopSide;
                raise = DroopDrop;
            }
            if (punching)
            {
                float ext = punch.Extension;
                along = RestForward + (ext >= 0f ? ext * config.punchReach : ext * config.punchPullback);
                across = Mathf.Lerp(RestSide, StrikeSide, Mathf.Max(0f, ext));
            }

            Vector2 fist = forward * along + left * (across * sideSign);
            Vector2 shoulder = left * (ShoulderSide * sideSign);
            Vector2 elbow = (shoulder + fist) * 0.5f;

            bool behind = fist.y > BehindThreshold && raise < Lift; // Havaya kalkan kol gövdenin önünde görünsün
            int order = behind ? BehindOrder : FrontOrder;
            bool severed = WoundRules.IsArmSevered(i, SeveredArms);
            Color hidden = new Color(armTint.r, armTint.g, armTint.b, 0f);
            Place(hand.Arm, elbow + Vector2.up * (raise * 0.5f), order, severed ? hidden : armTint);
            Place(hand.Fist, fist + Vector2.up * raise, order + 2, severed ? hidden : fistTint);
            PlaceStump(i, shoulder, severed, shoulder.y > BehindThreshold ? BehindOrder + 3 : FrontOrder + 3, tint.a);

            if (holds) PlaceWeapon(severed ? shoulder : fist, forward, order + 1, tint); // Kol yoksa silah güdükte
        }

        UpdateWeapon(tint);
    }

    void Place(SpriteStack piece, Vector2 offset, int order, Color tint)
    {
        piece.transform.localPosition = new Vector3(offset.x, offset.y + Lift * SpriteStack.TiltScale, 0f); // 3/4 görünümde gövdeyle yükselir
        piece.Angle = angle;
        piece.SortingOrder = order;
        piece.SetTint(tint);
    }

    void PlaceStump(int i, Vector2 shoulder, bool show, int order, float alpha)
    {
        SpriteRenderer stump = stumps[i];
        if (stump == null) return;
        stump.transform.localPosition = new Vector3(shoulder.x, shoulder.y + Lift * SpriteStack.TiltScale, 0f);
        stump.sortingOrder = order;
        stump.color = new Color(1f, 1f, 1f, alpha);
        stump.enabled = show && stump.sprite != null && alpha > 0.01f;
    }

    void UpdateStumpSprite()
    {
        string name = CartoonStumps ? StumpSprite + CartoonSuffix : StumpSprite;
        if (name == shownStump) return;
        shownStump = name;
        Sprite sprite = SpriteLibrary.Get(name);
        foreach (SpriteRenderer stump in stumps)
        {
            if (stump == null) continue;
            stump.sprite = sprite;
            if (sprite == null) continue;
            float width = sprite.rect.width / sprite.pixelsPerUnit;
            stump.transform.localScale = Vector3.one * (config.woundStumpSize / Mathf.Max(0.001f, width)); // Eldeki silahla aynı ölçü
        }
    }

    void PlaceWeapon(Vector2 fist, Vector2 forward, int order, Color tint)
    {
        Vector2 at = fist + forward * WeaponForward;
        weapon.transform.localPosition = new Vector3(at.x, at.y + (Lift + WeaponLift) * SpriteStack.TiltScale, 0f);
        weapon.transform.localRotation = Quaternion.Euler(0f, 0f, angle);
        weapon.flipY = forward.x < 0f; // Sola bakarken baş aşağı durmasın
        weapon.sortingOrder = order;
        weapon.color = new Color(1f, 1f, 1f, tint.a);
    }

    void UpdateWeapon(Color tint)
    {
        if (shownWeapon != HeldWeaponSprite)
        {
            shownWeapon = HeldWeaponSprite;
            weapon.sprite = string.IsNullOrEmpty(shownWeapon) ? null : SpriteLibrary.Get(shownWeapon);
            if (weapon.sprite != null)
            {
                float width = weapon.sprite.rect.width / weapon.sprite.pixelsPerUnit;
                weapon.transform.localScale = Vector3.one * (config.heldWeaponSize / Mathf.Max(0.001f, width));
            }
        }
        weapon.enabled = weapon.sprite != null && tint.a > 0.01f;
    }

    void SpawnPat()
    {
        if (config.punchPatSize <= 0f) return;
        Hand hand = hands[punch.Hand];
        float radians = angle * Mathf.Deg2Rad;
        var forward = new Vector2(Mathf.Cos(radians), Mathf.Sin(radians));
        Vector3 fistWorld = WoundRules.IsArmSevered(punch.Hand, SeveredArms)
            ? ShoulderWorld(punch.Hand) + (Vector3)(forward * StumpPatForward) // Kol yok: güdükle vurur
            : hand.Fist.transform.position;
        Vector2 at = (Vector2)fistWorld + forward * (PieceWorldSize * 0.3f);
        AttackMarkEffect.Spawn(PatEffect, at, config.punchPatSize, forward.x < 0f, PatFrameSeconds);
    }
}
