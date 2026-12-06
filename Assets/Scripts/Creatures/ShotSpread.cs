using UnityEngine;

/// <summary>
/// Bir atıcının isabeti: silahın kendi sapması + art arda atışla büyüyen nişan açılması (bloom) + koşarken ateşin cezası.
/// Her atış açılmayı büyütür (<see cref="GameConfig.weaponBloomPerShot"/>, en çok <see cref="GameConfig.weaponBloomMax"/>);
/// ateş kesilince <see cref="GameConfig.weaponBloomRecoverSeconds"/> içinde toparlanır. Nişangâh bu açıyla açılıp kapanır.
/// Düz C# sınıfı, test edilebilir; host ve tek kişilik sahne aynı hesabı kullanır (istemci yalnızca nişangâhı çizmek için tahmin eder).
/// </summary>
public class ShotSpread
{
    /// <summary>Şu an biriken açılma (derece).</summary>
    public float Bloom { get; private set; }

    /// <summary>Atış yaptığı anda koşuyor muydu (son bildirim; nişangâh için)?</summary>
    public bool Moving { get; set; }

    /// <summary>Bu silahla bir sonraki merminin en büyük sapması (derece, ±).</summary>
    public float Current(WordEntry weapon, bool moving, GameConfig config)
    {
        return BaseSpread(weapon, config) + Bloom + (moving ? config.weaponMovingSpread : 0f);
    }

    /// <summary>Bir atış yapıldı: açılma büyür.</summary>
    public void OnShot(GameConfig config)
    {
        Bloom = Mathf.Min(config.weaponBloomMax, Bloom + config.weaponBloomPerShot);
    }

    /// <summary>Zaman ilerler: açılma, en büyük değerden <see cref="GameConfig.weaponBloomRecoverSeconds"/>'da sıfıra inecek hızla toparlanır.</summary>
    public void Tick(float dt, GameConfig config)
    {
        if (Bloom <= 0f || dt <= 0f) return;
        float rate = Mathf.Max(config.weaponBloomPerShot, config.weaponBloomMax) / Mathf.Max(0.01f, config.weaponBloomRecoverSeconds);
        Bloom = Mathf.Max(0f, Bloom - rate * dt);
    }

    public void Reset() => Bloom = 0f;

    /// <summary>Silahın kendi sapması: kelimenin "spread"i, yazmıyorsa <see cref="GameConfig.weaponDefaultSpread"/>.</summary>
    public static float BaseSpread(WordEntry weapon, GameConfig config)
    {
        WordStats stats = weapon?.stats;
        return stats != null && stats.spread > 0f ? stats.spread : config.weaponDefaultSpread;
    }

    /// <summary>
    /// Yönü ± <paramref name="maxDegrees"/> içinde rastgele (eşit dağılımlı) çevirir. <paramref name="random"/> host'un rastgelesidir;
    /// istemci sapmayı seçemez.
    /// </summary>
    public static Vector2 Deviate(Vector2 direction, float maxDegrees, System.Random random)
    {
        Vector2 dir = direction.sqrMagnitude > 0.0001f ? direction.normalized : Vector2.up;
        if (maxDegrees <= 0f || random == null) return dir;
        float degrees = ((float)random.NextDouble() * 2f - 1f) * maxDegrees;
        return Rotate(dir, degrees);
    }

    /// <summary>Birim vektörü <paramref name="degrees"/> kadar (saat yönünün tersine) çevirir.</summary>
    public static Vector2 Rotate(Vector2 direction, float degrees)
    {
        float radians = degrees * Mathf.Deg2Rad;
        float cos = Mathf.Cos(radians), sin = Mathf.Sin(radians);
        return new Vector2(direction.x * cos - direction.y * sin, direction.x * sin + direction.y * cos);
    }
}
