using UnityEngine;

/// <summary>
/// Sığınak yaratığının (kapibara) güvenli alanını gösterir: yerde yavaşça nefes alan yeşil yarı saydam daire.
/// Kural <see cref="CreatureModel.TickSanctuary"/>'dedir; burası yalnızca görüntü. Tek kişilik sahne ve ağ istemcisi aynısını kullanır.
/// </summary>
public class SanctuaryRingView : MonoBehaviour
{
    const float PulseSpeed = 2.2f;
    const float PulseAmount = 0.06f;
    static readonly Color RingColor = new Color(0.45f, 0.95f, 0.55f, 0.26f);

    float radius;

    /// <summary>Halkayı <paramref name="parent"/> altına kurar.</summary>
    public static SanctuaryRingView Attach(Transform parent, float radius)
    {
        var go = new GameObject("Sığınak alanı");
        go.transform.SetParent(parent, false);
        var sr = go.AddComponent<SpriteRenderer>();
        sr.sprite = SpriteFactory.Circle();
        sr.color = RingColor;
        sr.sortingOrder = 2; // Yerde, karakterlerin altında
        UnlitSprite.Apply(sr); // Güvenli alan gece de okunur

        var view = go.AddComponent<SanctuaryRingView>();
        view.radius = Mathf.Max(0.1f, radius);
        go.transform.localScale = Vector3.one * (view.radius * 2f);
        return view;
    }

    void Update()
    {
        float scale = radius * 2f * (1f + Mathf.Sin(Time.time * PulseSpeed) * PulseAmount);
        transform.localScale = Vector3.one * scale;
    }
}
