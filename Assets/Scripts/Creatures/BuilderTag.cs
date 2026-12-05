/// <summary>
/// "builder": kurucu (ör. bober). Zarar vermez; hedefini kovalar ve yanına varınca onun önüne kırılabilir bir kütük duvar diker.
/// Duvarın boyu, ömrü ve kaç itişle kırıldığı <see cref="GameConfig"/> "Kurucu" ayarlarındadır. Kural <see cref="BuilderRules"/>'tadır.
/// </summary>
public class BuilderTag : ITagBehaviour
{
    public string Tag => "builder";

    public void Configure(CreatureModel creature, SpawnContext context)
    {
        creature.IsBuilder = true;
        creature.Damage = 0;
        // Sürü üyeleri aynı anda dikmesin: ilk duvar sıraya göre biraz kayar.
        float interval = context.Config != null ? context.Config.builderIntervalSeconds : 3f;
        creature.BuildCooldownLeft = interval * (0.5f + 0.5f * context.Index / context.Count);
    }
}
