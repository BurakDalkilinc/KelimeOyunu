using UnityEngine;

/// <summary>
/// Havada süzülen tek ortam parçacığı (toz zerresi, lav kıvılcımı, ateş böceği): yavaşça sürüklenir, belirip söner; istenirse
/// yanıp söner (ateş böceği). Işıktan etkilenmez, böylece karanlıkta da parlar. Yalnızca görüntüdür.
/// </summary>
public class AmbientMote : MonoBehaviour
{
    static int alive;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void ResetStatics() => alive = 0;

    /// <summary>Şu an havadaki parçacık sayısı (üst sınır için).</summary>
    public static int Alive => alive;

    SpriteRenderer sr;
    Vector2 velocity;
    float life;
    float age;
    float blink;
    float alpha;

    /// <summary>
    /// Parçacık çıkarır: <paramref name="velocity"/> sürüklenme hızı (birim/sn), <paramref name="seconds"/> ömrü,
    /// <paramref name="blinkHz"/> 0'dan büyükse yanıp söner.
    /// </summary>
    public static AmbientMote Spawn(Vector2 at, Vector2 velocity, float seconds, float size, Color color, float blinkHz = 0f)
    {
        var go = new GameObject("Ortam parçacığı");
        go.transform.position = at;
        go.transform.localScale = Vector3.one * Mathf.Max(0.02f, size);
        var mote = go.AddComponent<AmbientMote>();
        mote.sr = go.AddComponent<SpriteRenderer>();
        mote.sr.sprite = Gore.Pixel;
        mote.sr.sortingOrder = Gore.AirOrder;
        UnlitSprite.Apply(mote.sr);
        mote.velocity = velocity;
        mote.life = Mathf.Max(0.1f, seconds);
        mote.blink = blinkHz;
        mote.alpha = color.a;
        mote.sr.color = new Color(color.r, color.g, color.b, 0f);
        alive++;
        return mote;
    }

    void Update()
    {
        age += Time.deltaTime;
        if (age >= life) { Destroy(gameObject); return; }

        transform.position += (Vector3)(velocity * Time.deltaTime);
        float t = age / life;
        float fade = Mathf.Min(1f, Mathf.Min(t, 1f - t) * 4f); // Belirir, süzülür, söner
        if (blink > 0f) fade *= 0.35f + 0.65f * Mathf.Max(0f, Mathf.Sin(age * blink * Mathf.PI * 2f));
        Color c = sr.color;
        c.a = alpha * fade;
        sr.color = c;
    }

    void OnDestroy() => alive = Mathf.Max(0, alive - 1);
}
