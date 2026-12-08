using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Eski düz yazı göstergesi (yedek): can sayısı gösterilmez (ne kadar yaralı olduğun karakterin üstünden anlaşılır,
/// <see cref="WoundVisual"/>); yalnızca elenince "Elendin: hayalet olarak izliyorsun" yazar. Can düşükken yazı kalp atışıyla
/// kırmızıya nabız atar (zamanlama <see cref="HitFeelDirector"/>'de). Sol üst piksel gösterge (<see cref="PlayerHud"/>) açıkken gizlenir.
/// </summary>
public class HealthDisplay : MonoBehaviour
{
    [SerializeField] TurnViewSource runner;
    [SerializeField] Text label;

    GameConfig config;
    RectTransform labelRect;
    Vector2 basePosition;
    Color baseColor = Color.white;

    void Awake()
    {
        // Uzun "Elendin..." yazısı alt satıra kayıp altındaki satırla çakışmasın: tek satırda sağa taşsın.
        if (label != null)
        {
            label.horizontalOverflow = HorizontalWrapMode.Overflow;
            labelRect = label.rectTransform;
            basePosition = labelRect.anchoredPosition;
            baseColor = label.color;
        }
        config = GameConfigLoader.Get();
    }

    void Update()
    {
        if (runner == null || label == null) return;
        // Piksel gösterge (PlayerHud) açıkken eski düz yazı gizlenir; sahne dosyası değişmez.
        label.enabled = !PlayerHud.IsShowing;
        if (!label.enabled) return;

        PlayerState player = runner.LocalPlayer;
        if (player == null)
        {
            label.text = string.Empty;
            return;
        }

        Health health = player.Health;
        label.text = health.Current > 0 ? string.Empty : Loc.T("health.ghost"); // Can sayısı hiçbir yerde yazmaz
        ApplyHurtFeel();
    }

    /// <summary>Vurulunca sallanma ve kırmızı parlama; düşük canda kırmızı nabız.</summary>
    void ApplyHurtFeel()
    {
        if (config == null || labelRect == null) return;

        float age = HitFeelDirector.LocalHitAge;
        float seconds = config.healthShakeSeconds;
        float hurt = seconds > 0f && age < seconds && !HitFeelDirector.LastLocalHitBlocked ? 1f - age / seconds : 0f;

        // Sönen, hızlı sağ-sol sallanma (ayarlarda sarsıntı kapalıysa sallanmaz, yalnızca renk).
        float shake = hurt * hurt * config.healthShakePixels * SettingsService.ScreenShakeScale;
        labelRect.anchoredPosition = basePosition + new Vector2(Mathf.Sin(age * 70f) * shake, Mathf.Cos(age * 53f) * shake * 0.4f);

        float red = Mathf.Max(hurt, HitFeelDirector.LowHealthPulse * 0.8f);
        label.color = Color.Lerp(baseColor, config.healthHurtColor, red);
    }
}
