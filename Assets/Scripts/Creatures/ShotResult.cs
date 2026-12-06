using UnityEngine;

/// <summary>Bir menzilli atışın sonucu (bkz. <see cref="ShotTracker.TryShoot"/>): merminin gerçek yönü, silah, geri tepme ve mermi.</summary>
public struct ShotResult
{
    /// <summary>Sapma uygulandıktan sonra merminin uçtuğu yön (birim vektör).</summary>
    public Vector2 Direction;

    /// <summary>Ateş eden silahın kelimesi.</summary>
    public WordEntry Weapon;

    /// <summary>Atanı itecek geri tepme (atış yönünün tersine).</summary>
    public Vector2 Recoil;

    /// <summary>Sahneye konacak mermi.</summary>
    public CreatureModel Projectile;
}
