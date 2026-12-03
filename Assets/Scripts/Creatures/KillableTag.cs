/// <summary>
/// "killable": tek mermiyle ya da itişle ölen yaratık (ör. anahtar istilasının anahtarları). Boss gibi can barı yoktur;
/// ilk isabette ölür. Mermi çarpışması <see cref="CreatureModel.TickProjectile"/>'da, itiş <see cref="BossRules.HitBosses"/>'tadır.
/// </summary>
public class KillableTag : ITagBehaviour
{
    public string Tag => "killable";

    public void Configure(CreatureModel creature, SpawnContext context)
    {
        creature.IsKillable = true;
    }
}
