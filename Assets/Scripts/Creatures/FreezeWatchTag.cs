/// <summary>
/// "freeze_watch": izlenirken kımıldayana hasar veren küresel tehdit (ör. kırmızı ışık). Etki <see cref="FreezeWatchEffect"/>'tedir;
/// çözümü haritanın karşı kenarında çıkan bitiş çizgisidir (counter "finish_line").
/// </summary>
public class FreezeWatchTag : ITagBehaviour, IThreatEffectTag
{
    public string Tag => "freeze_watch";

    public void Configure(CreatureModel creature, SpawnContext context) { }

    public IThreatEffect CreateEffect(WordEntry word) => new FreezeWatchEffect();
}
