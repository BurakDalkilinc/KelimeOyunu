using UnityEngine;

/// <summary>
/// Açığa çıkma görüntüsü (casus kuşlar): karakterin başının üstünde zıplayan kırmızı ok ve ayağının altında hedef halkası.
/// Herkesin yeri belli olsun diye görünmez olana da çizilir. Açığa çıkıp çıkmadığını sahibi <see cref="Revealed"/> ile söyler.
/// </summary>
public class RevealVisual : MonoBehaviour
{
    const float BobSpeed = 6f;
    const float BobHeight = 0.12f;
    static readonly Color MarkColor = new Color(1f, 0.2f, 0.25f, 0.95f);
    static readonly Color RingColor = new Color(1f, 0.2f, 0.25f, 0.35f);

    GameObject arrow;
    GameObject ring;

    /// <summary>Karakter şu an açığa çıkarılmış mı?</summary>
    public bool Revealed { get; set; }

    public static RevealVisual Attach(GameObject target)
    {
        var visual = target.GetComponent<RevealVisual>();
        if (visual == null) visual = target.AddComponent<RevealVisual>();
        return visual;
    }

    void LateUpdate()
    {
        if (!Revealed)
        {
            if (arrow != null) arrow.SetActive(false);
            if (ring != null) ring.SetActive(false);
            return;
        }

        if (arrow == null) Build();
        arrow.SetActive(true);
        ring.SetActive(true);

        // Ebeveyn ölçeğinden bağımsız sabit boy: dünya ölçüsünde çizilir.
        float parentScale = Mathf.Max(0.01f, transform.lossyScale.x);
        arrow.transform.localScale = Vector3.one * (0.35f / parentScale);
        ring.transform.localScale = Vector3.one * (1.1f / parentScale);
        float bob = Mathf.Abs(Mathf.Sin(Time.time * BobSpeed)) * BobHeight;
        arrow.transform.localPosition = new Vector3(0f, (0.95f + bob) / parentScale, 0f);
    }

    void Build()
    {
        arrow = new GameObject("Açığa çıktı: ok");
        arrow.transform.SetParent(transform, false);
        arrow.transform.localRotation = Quaternion.Euler(0f, 0f, 45f); // Kare 45° dönünce elmas/ok ucu
        var arrowRenderer = arrow.AddComponent<SpriteRenderer>();
        arrowRenderer.sprite = SpriteFactory.Square();
        arrowRenderer.color = MarkColor;
        arrowRenderer.sortingOrder = 30;

        ring = new GameObject("Açığa çıktı: halka");
        ring.transform.SetParent(transform, false);
        var ringRenderer = ring.AddComponent<SpriteRenderer>();
        ringRenderer.sprite = SpriteFactory.Circle();
        ringRenderer.color = RingColor;
        ringRenderer.sortingOrder = 3;
    }
}
