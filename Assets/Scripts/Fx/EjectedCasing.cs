using UnityEngine;

/// <summary>
/// Ateşli silahın kovanı (yalnızca görüntü): atıcının sağ yanından küçük pirinç bir parça fırlar, dönerek yere düşer, kısa süre
/// yerde kalıp söner. Süre ölçeğinden bağımsızdır.
/// </summary>
public class EjectedCasing : MonoBehaviour
{
    const float FlightSeconds = 0.35f;
    const float RestSeconds = 0.6f;
    const float Speed = 2.6f;
    const float Arc = 0.35f;
    const float SpinDegreesPerSecond = 900f;
    static readonly Color Brass = new Color(0.95f, 0.75f, 0.3f, 1f);

    SpriteRenderer sr;
    Vector2 start;
    Vector2 velocity;
    float age;

    public static EjectedCasing Spawn(Vector2 from, Vector2 shotDirection, float size)
    {
        var go = new GameObject("Kovan");
        go.transform.position = from;
        go.transform.localScale = new Vector3(size, size * 0.55f, 1f);
        var casing = go.AddComponent<EjectedCasing>();
        casing.sr = go.AddComponent<SpriteRenderer>();
        casing.sr.sprite = SpriteFactory.Square();
        casing.sr.color = Brass;
        casing.sr.sortingOrder = Gore.AirOrder + 1;
        casing.start = from;

        // Atışın sağına (saat yönünde dik) ve biraz geriye.
        var right = new Vector2(shotDirection.y, -shotDirection.x);
        float jitter = Random.Range(-0.25f, 0.25f);
        casing.velocity = (right + -shotDirection * 0.3f + new Vector2(jitter, jitter)).normalized * Speed;
        return casing;
    }

    void Update()
    {
        age += Time.unscaledDeltaTime;
        float flight = Mathf.Min(age, FlightSeconds);
        float t = flight / FlightSeconds;
        Vector2 at = start + velocity * flight * (1f - 0.5f * t) + Vector2.up * (Arc * 4f * t * (1f - t)); // Küçük kavis
        transform.position = new Vector3(at.x, at.y, 0f);
        if (age < FlightSeconds) transform.Rotate(0f, 0f, SpinDegreesPerSecond * Time.unscaledDeltaTime);

        float rest = age - FlightSeconds;
        if (rest > 0f)
        {
            Color c = Brass;
            c.a = Mathf.Clamp01(1f - rest / RestSeconds);
            sr.color = c;
            if (rest >= RestSeconds) Destroy(gameObject);
        }
    }
}
