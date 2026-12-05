/// <summary>
/// "reveal": açığa çıkaran yaratık (ör. casus kuşlar). Yaşadıkça herkesin görünmezliği ve kılığı (çalı) işlemez,
/// her oyuncunun yeri ekranda işaretlenir. Yaratıklar ölünce (vurulunca ya da süre bitince) etki kısa sürede biter.
/// Kural <see cref="CreatureModel.RevealPlayers"/>'dadır.
/// </summary>
public class RevealTag : ITagBehaviour
{
    public string Tag => "reveal";

    public void Configure(CreatureModel creature, SpawnContext context)
    {
        creature.Reveals = true;
    }
}
