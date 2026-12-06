using UnityEngine;

/// <summary>
/// Geri tepme: atan karakter atış yönünün tersine hafifçe itilir (tüfekte belirgin, kartopunda yok denecek kadar az).
/// Mesafe kelimenin "recoil"i, yazmıyorsa <see cref="GameConfig.weaponDefaultRecoil"/>. İtiş mevcut fırlatma sistemiyle uygulanır
/// (host'ta), kamera sarsıntısı ve nişangâh sekmesi yalnızca görüntüdür. Düz C# sınıfı, test edilebilir.
/// </summary>
public static class Recoil
{
    /// <summary>Silahın geri tepme mesafesi (birim).</summary>
    public static float Distance(WordEntry weapon, GameConfig config)
    {
        WordStats stats = weapon?.stats;
        return stats != null && stats.recoil > 0f ? stats.recoil : config.weaponDefaultRecoil;
    }

    /// <summary>Atanı itecek yer değiştirme: atış yönünün tersine <see cref="Distance"/> kadar. Yön yoksa sıfır.</summary>
    public static Vector2 Push(Vector2 shotDirection, WordEntry weapon, GameConfig config)
    {
        if (shotDirection.sqrMagnitude < 0.0001f) return Vector2.zero;
        return -shotDirection.normalized * Distance(weapon, config);
    }
}
