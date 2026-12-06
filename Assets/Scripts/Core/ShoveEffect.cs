using UnityEngine;

/// <summary>
/// İtişin görsel izi (oyun mantığı değil, yalnızca görüntü): iten karakter itiş yönüne döner ve yumruk atar
/// (<see cref="CharacterStackVisual.Punch"/>), yumruğun önünde hızla büyüyüp sönen küçük beyaz bir halka çıkar (yön belli olsun);
/// ayrıca vuruş hissi: iten bir an donar, önündeki (menzildeki) karakterler beyaz parlayıp ezilir ve donar, ayaklarından toz kalkar,
/// itilen varsa yumruk sesi duyulur; itişte yerel oyuncu varsa kamera itiş yönünde itilir. İtilenler görüntüden tahmin edilir
/// (ağda istemci kimin itildiğini bilmez; yönü de bilmez, iten karakterin baktığı yön kullanılır); kural <see cref="ShoveRules"/>'tadır.
/// </summary>
public class ShoveEffect : MonoBehaviour
{
    /// <summary>Bu yakınlıktaki karakter itenin kendisi sayılır (birim).</summary>
    const float SelfDistance = 0.05f;

    float age;
    float seconds;
    float maxScale;
    SpriteRenderer sr;

    /// <summary>
    /// Verilen noktada, <paramref name="radius"/> yarıçapına kadar büyüyen bir halka çıkarır. <paramref name="facing"/> biliniyorsa
    /// yalnızca o yöndeki (itiş açısı içindeki) karakterler tepki verir; bilinmiyorsa menzildeki herkes.
    /// </summary>
    public static void Spawn(Vector2 position, float radius, Vector2? facing = null)
    {
        GameConfig config = GameConfigLoader.Get();

        // İten karakter vuruş yönüne döner ve yumruk atar; yön bilinmiyorsa (ağ) baktığı yön.
        CharacterStackVisual shoverBody = FindShoverBody(position);
        Vector2? direction = facing;
        if (shoverBody != null)
        {
            shoverBody.Punch(facing);
            if (!direction.HasValue || direction.Value.sqrMagnitude < 0.0001f) direction = shoverBody.FacingDirection;
        }

        Vector2 center = position;
        if (direction.HasValue && direction.Value.sqrMagnitude > 0.0001f)
            center += direction.Value.normalized * (radius * config.punchRingForward); // Halka yumruğun önünde

        var go = new GameObject("İtiş izi");
        go.transform.position = new Vector3(center.x, center.y, 0f);

        var effect = go.AddComponent<ShoveEffect>();
        effect.seconds = config.punchSeconds;
        effect.maxScale = Mathf.Max(0.3f, config.punchRingSize);
        effect.sr = go.AddComponent<SpriteRenderer>();
        effect.sr.sprite = SpriteFactory.Circle();
        effect.sr.sortingOrder = 12;
        effect.Apply();

        Feel(position, radius, facing);
    }

    /// <summary>Verilen noktada duran (iten) karakterin katmanlı gövdesi; yoksa null.</summary>
    static CharacterStackVisual FindShoverBody(Vector2 position)
    {
        foreach (HitFeedback each in HitFeedback.All)
        {
            if (each == null || !each.IsAlive) continue;
            if (((Vector2)each.transform.position - position).sqrMagnitude > SelfDistance * SelfDistance) continue;
            return each.TryGetComponent(out CharacterStackVisual body) ? body : null;
        }
        return null;
    }

    /// <summary>İtişin vuruş hissi: donma, parlama, toz, ses, kamera itmesi.</summary>
    static void Feel(Vector2 position, float radius, Vector2? facing)
    {
        GameConfig config = GameConfigLoader.Get();
        float reach = radius + config.playerRadius;
        float halfAngle = config.shoveHalfAngleDegrees;

        HitFeedback shover = null;
        bool localInvolved = false;
        int victims = 0;
        Vector2 push = Vector2.zero;

        foreach (HitFeedback each in HitFeedback.All)
        {
            if (each == null || !each.IsAlive) continue;
            Vector2 offset = (Vector2)each.transform.position - position;
            float distance = offset.magnitude;
            if (distance < SelfDistance) { shover = each; continue; }
            if (distance > reach) continue;
            if (facing.HasValue && facing.Value.sqrMagnitude > 0.0001f && Vector2.Angle(facing.Value, offset) > halfAngle) continue;
            if (!each.TryGetComponent(out CharacterStackVisual body) || body.Stack == null || !body.Stack.gameObject.activeInHierarchy)
                continue; // Görünmeyen (hayalet gizli, araçta) karakter tepki vermez

            Vector2 direction = offset / Mathf.Max(0.0001f, distance);
            HitReaction.Attach(each.gameObject).Play(direction, 0.7f, false, config.hitStopShoveSeconds);
            ImpactEffect.Spawn((Vector2)each.transform.position + Vector2.down * config.playerRadius, config.shoveDustSize, false);
            push += direction;
            victims++;
            localInvolved |= each.IsLocal;
        }

        ImpactEffect.Spawn(position + Vector2.down * config.playerRadius, config.shoveDustSize * 0.6f, false); // İtenin ayağında toz
        if (shover != null)
        {
            HitStop.Freeze(shover.gameObject, config.hitStopShoveSeconds);
            localInvolved |= shover.IsLocal;
        }

        if (victims > 0) HitSounds.Shove(localInvolved ? config.shoveThumpVolume : config.shoveThumpVolume * config.audioOtherHitVolume);
        if (!localInvolved) return;

        Vector2 kickDirection = victims > 0 ? push : facing ?? Vector2.zero;
        CameraShake.Kick(kickDirection, config.cameraKickShove * (victims > 0 ? 2f : 1f));
    }

    void Update()
    {
        age += Time.deltaTime;
        if (age >= seconds)
        {
            Destroy(gameObject);
            return;
        }
        Apply();
    }

    void Apply()
    {
        float t = Mathf.Clamp01(age / Mathf.Max(0.01f, seconds));
        transform.localScale = Vector3.one * Mathf.Lerp(maxScale * 0.3f, maxScale, t);
        sr.color = new Color(1f, 1f, 1f, 0.55f * (1f - t));
    }
}
