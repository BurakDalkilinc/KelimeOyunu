using UnityEngine;

/// <summary>
/// Bir menzilli atışın görüntüsü ve sesi (kural değiştirmez): silah türüne göre ateş sesi, ateşli silahta namlu alevi ve yana fırlayan
/// kovan. Atan yerel oyuncuysa kamera geri tepme yönünde kısa itilir ve nişangâh yukarı seker. Tek kişilik sahne atış anında,
/// ağ istemcileri host'un atış bildiriminde çağırır. Ses servisi yoksa (EditMode testi) sessiz geçer.
/// </summary>
public static class WeaponShotFx
{
    const float FlashLife = 0.06f;
    const float FlashGrowth = 1.6f;

    public static void Play(Vector2 from, Vector2 direction, WordEntry weapon, bool local)
    {
        GameConfig config = GameConfigLoader.Get();
        if (config == null || direction.sqrMagnitude < 0.0001f) return;
        Vector2 dir = direction.normalized;
        Vector2 muzzle = from + dir * WeaponFire.MuzzleOffset;

        AudioService service = AudioService.Instance;
        if (service != null)
        {
            string sound = WeaponFire.ShotSound(weapon, config);
            float volume = local ? config.weaponShotVolume : config.weaponOtherShotVolume;
            if (!string.IsNullOrEmpty(sound)) service.Play(sound, volume, config.weaponShotSoundCooldown);
        }

        if (WeaponFire.IsFirearm(weapon) && config.muzzleFlashSize > 0f)
        {
            PulseSprite.Spawn(muzzle, config.muzzleFlashColor, config.muzzleFlashSize * 0.5f, config.muzzleFlashSize * FlashGrowth,
                              FlashLife, Gore.AirOrder + 3);
            LightEmitter.Flash(muzzle, "muzzle"); // Namlu alevi çevreyi bir an aydınlatır
            if (config.casingSize > 0f) EjectedCasing.Spawn(from, dir, config.casingSize);
        }

        if (!local) return;
        float recoil = Recoil.Distance(weapon, config);
        CameraShake.Kick(-dir, recoil * config.weaponRecoilCameraKick);
        CrosshairView.Kick(recoil);
    }
}
