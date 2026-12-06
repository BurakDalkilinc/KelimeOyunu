using UnityEngine;

/// <summary>
/// Menzilinin sonuna varan ok ("arrow" etiketli silah) yere saplanır (yalnızca görüntü): merminin resmi uçtuğu yönde, hafif eğik
/// ve kısaltılmış durur, <see cref="GameConfig.stuckArrowSeconds"/> sonra söner.
/// </summary>
public class StuckArrowEffect : MonoBehaviour
{
    const float FadeSeconds = 0.4f;
    const float Foreshorten = 0.7f; // Saplanınca ucu toprağa girer: boyu kısalır

    SpriteRenderer sr;
    float age;
    float life;

    public static void Spawn(Vector2 at, Vector2 velocity, Sprite sprite, float size)
    {
        GameConfig config = GameConfigLoader.Get();
        if (config == null || config.stuckArrowSeconds <= 0f || sprite == null) return;

        var go = new GameObject("Saplanan ok");
        go.transform.position = at;
        float degrees = velocity.sqrMagnitude > 0.0001f ? Mathf.Atan2(velocity.y, velocity.x) * Mathf.Rad2Deg : 0f;
        go.transform.rotation = Quaternion.Euler(0f, 0f, degrees);
        float width = sprite.rect.width / sprite.pixelsPerUnit;
        float scale = size / Mathf.Max(0.001f, width);
        go.transform.localScale = new Vector3(scale * Foreshorten, scale, 1f);

        var arrow = go.AddComponent<StuckArrowEffect>();
        arrow.sr = go.AddComponent<SpriteRenderer>();
        arrow.sr.sprite = sprite;
        arrow.sr.sortingOrder = 2; // Yerde: karakterlerin altında
        arrow.life = config.stuckArrowSeconds;
    }

    void Update()
    {
        age += Time.deltaTime;
        float left = life - age;
        if (left <= 0f) { Destroy(gameObject); return; }
        if (left < FadeSeconds)
        {
            Color c = sr.color;
            c.a = left / FadeSeconds;
            sr.color = c;
        }
    }
}
