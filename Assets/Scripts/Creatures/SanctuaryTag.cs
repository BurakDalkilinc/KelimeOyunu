/// <summary>
/// "sanctuary": sığınak yaratığı (ör. kapibara). Arenanın ortasına oturur, kımıldamaz, itilemez ve zarar vermez;
/// çevresindeki (kelimenin "stats.radius" değeri, yazmıyorsa <see cref="GameConfig.sanctuaryDefaultRadius"/>) oyunculara
/// hiçbir hasar işlemez. Herkes yanına koşar, itişme çıkar. Kural <see cref="CreatureModel.TickSanctuary"/>'dedir.
/// </summary>
public class SanctuaryTag : ITagBehaviour
{
    public string Tag => "sanctuary";

    public void Configure(CreatureModel creature, SpawnContext context)
    {
        creature.IsSanctuary = true;
        creature.Speed = 0f;
        creature.Damage = 0;
        creature.SanctuaryRadius = RadiusFor(creature.Word, context.Config);
    }

    /// <summary>
    /// Güvenli alanın yarıçapı: kelimenin "stats.radius" değeri, yazmıyorsa ayardaki varsayılan.
    /// Ağda istemci halkayı aynı hesapla çizer (yarıçap fotoğrafla gitmez).
    /// </summary>
    public static float RadiusFor(WordEntry word, GameConfig config)
    {
        float written = word?.stats != null ? word.stats.radius : 0f;
        if (written > 0f) return written;
        return config != null ? config.sanctuaryDefaultRadius : 2f;
    }
}
