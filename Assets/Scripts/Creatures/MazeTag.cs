/// <summary>
/// "maze": haritayı labirente çeviren küresel tehdit (ör. backrooms). Etki <see cref="MazeEffect"/>'tedir;
/// çözümü labirentin içinde çıkan çıkış kapılarıdır (counter "exits").
/// </summary>
public class MazeTag : ITagBehaviour, IThreatEffectTag
{
    public string Tag => "maze";

    public void Configure(CreatureModel creature, SpawnContext context) { }

    public IThreatEffect CreateEffect(WordEntry word) => new MazeEffect();
}
