/// <summary>
/// "heal": yazana can verir (kelimenin "stats.heal" değeri kadar, yazmıyorsa <see cref="GameConfig.defaultHealAmount"/>). Başlangıç canını aşmaz.
/// Elenmiş oyuncu iyileşmez.
/// </summary>
public class HealTag : ITagBehaviour, ISelfEffectTag
{
    public string Tag => "heal";

    public void Configure(CreatureModel creature, SpawnContext context) { }

    public void ApplySelf(SelfEffectContext context)
    {
        int amount = context.Word?.stats != null ? UnityEngine.Mathf.RoundToInt(context.Word.stats.heal) : 0;
        int fallback = context.Config != null ? context.Config.defaultHealAmount : 1;
        context.Writer.Health.Heal(amount > 0 ? amount : fallback);
    }
}
