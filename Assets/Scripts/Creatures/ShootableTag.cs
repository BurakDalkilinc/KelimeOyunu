/// <summary>
/// "shootable": tek yaratıklı büyük tehdit (ejderha, anka kuşu, ateş devi) mermiyle vurulabilir olur. Canı kelimenin "stats.hp" değeri
/// (yazmıyorsa GameConfig'teki boss canı); her mermi kelimenin hasarı kadar düşürür, bitiren boss ödülü alır (bkz. <see cref="BossRules.Reward"/>).
/// Boss'tan farkı: davranışı değişmez (kovalamaz, ev yıkmaz, itişle vurulmaz). Silah kutuları ("counter.crates") bunun içindir.
/// </summary>
public class ShootableTag : ITagBehaviour
{
    public string Tag => "shootable";

    public void Configure(CreatureModel creature, SpawnContext context)
    {
        WordStats stats = creature.Word?.stats;
        int health = stats != null && stats.hp > 0 ? stats.hp : context.Config != null ? context.Config.bossDefaultHealth : 10;
        creature.MakeShootable(health);
    }
}
