using UnityEngine;

/// <summary>
/// Ohio (karıştırıcı) sürerken ekran hafif mor-yeşil titrer: her kare <see cref="ThreatAtmosphere"/>'e "ohio" temasıyla,
/// zamanla dalgalanan bir yoğunluk bildirilir. Tek kişilik sahne ve ağ istemcisi aynı yardımcıyı kullanır. Yalnızca görüntü.
/// </summary>
public static class ShuffleFx
{
    public const string FxName = "ohio";
    const float FlickerSpeed = 9f;   // Titreme hızı (radyan/sn)
    const float BaseLevel = 0.55f;   // Ortalama yoğunluk
    const float FlickerLevel = 0.35f; // Dalgalanma genliği

    /// <summary>Bu kare Ohio sürüyor (her kare çağrılır; çağrılmazsa ton söner).</summary>
    public static void Report()
    {
        ThreatAtmosphere atmosphere = ThreatAtmosphere.Instance;
        if (atmosphere == null) return;
        float level = BaseLevel + FlickerLevel * Mathf.Sin(Time.time * FlickerSpeed) * Mathf.Sin(Time.time * FlickerSpeed * 0.37f);
        atmosphere.Report(FxName, level);
    }

    /// <summary>Yaratığın görünen kelimesi değiştiyse yeni resmini takar (Ohio kılığı ya da eski hali). Değiştiyse true.</summary>
    public static bool SwapFrames(GameObject body, WordEntry from, WordEntry to)
    {
        if (body == null || from == to) return false;
        var animator = body.GetComponent<SpriteAnimator>();
        if (animator == null) return false;
        Sprite[] frames = SpriteLibrary.GetFrames(SpriteLibrary.NameFor(to));
        if (frames.Length == 0) return false;
        animator.SetFrames(frames);
        CreatureFx.Vanished(body.transform.position, 0.4f, false, false); // Dönüşürken küçük puf
        return true;
    }
}
