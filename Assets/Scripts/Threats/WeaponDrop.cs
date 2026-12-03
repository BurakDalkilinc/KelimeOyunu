using UnityEngine;

/// <summary>
/// Global tehdidin çözümü olarak yere düşen tek bir silah ("weapons" counter'ı: anahtar istilası).
/// Üstüne yürüyen ilk uygun oyuncu kapar (bkz. <see cref="WeaponDropField"/>). Düz C# sınıfı.
/// </summary>
public class WeaponDrop
{
    /// <summary>Kapanın eline geçecek silahın kelimesi (words.json'daki "weapon" etiketli kelime).</summary>
    public WordEntry Weapon { get; }

    public Vector2 Position { get; }

    /// <summary>Kapma yarıçapı (birim): oyuncunun merkezi bu daireye girince kapar.</summary>
    public float Radius { get; }

    /// <summary>Biri kaptı mı?</summary>
    public bool IsTaken { get; private set; }

    /// <summary>Kapan oyuncu; kapılmadıysa null.</summary>
    public PlayerState TakenBy { get; private set; }

    public WeaponDrop(WordEntry weapon, Vector2 position, float radius)
    {
        Weapon = weapon;
        Position = position;
        Radius = Mathf.Max(0.1f, radius);
    }

    /// <summary>Silahı <paramref name="player"/> kaptı olarak işaretler.</summary>
    public void Take(PlayerState player)
    {
        IsTaken = true;
        TakenBy = player;
    }
}
