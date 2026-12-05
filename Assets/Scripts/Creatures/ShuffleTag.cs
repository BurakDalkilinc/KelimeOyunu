/// <summary>
/// "shuffle": karıştırıcı (ör. ohio). Ortada kımıldamadan durur; ömrü boyunca her <see cref="GameConfig.shuffleIntervalSeconds"/>
/// saniyede haritadaki bütün yaratıkları rastgele başka yaratıklara dönüştürür (görüntü ve hız), ömrü bitince herkes eski hâline döner.
/// Haritada yaratık yoksa birkaç rastgele yaratık doğar (<see cref="ShuffleRules.BuildExtras"/>). Kural <see cref="ShuffleRules"/>'tadır.
/// </summary>
public class ShuffleTag : ITagBehaviour
{
    public string Tag => "shuffle";

    public void Configure(CreatureModel creature, SpawnContext context)
    {
        creature.IsShuffler = true;
        creature.Speed = 0f;
        creature.Damage = 0;
        creature.ShuffleCooldownLeft = 0f; // İlk karede hemen karıştırır
    }
}
