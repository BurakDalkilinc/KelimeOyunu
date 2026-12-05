/// <summary>
/// "thief": hırsız (ör. simitçi martı). Zarar vermez; elinde silah, kalkan ya da araç olan en yakın oyuncuya dalar,
/// değince eşyayı kapar ve kenara uçup kaybolur. Vurulursa kaptığı eşya yere düşer, kim kaparsa onun olur.
/// Kural <see cref="ThiefRules"/>'tadır.
/// </summary>
public class ThiefTag : ITagBehaviour
{
    public string Tag => "thief";

    public void Configure(CreatureModel creature, SpawnContext context)
    {
        creature.IsThief = true;
        creature.Damage = 0;
    }
}
