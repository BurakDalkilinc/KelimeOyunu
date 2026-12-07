/// <summary>
/// Botların ara sıra yaptığı emote'lar (düz hesap, tohumlu rastgele, test edilebilir): biri elenince bazen alay eder, kazanınca
/// dans eder, uzun süre güvende kalınca bazen el sallar. İki emote arasında en az <c>cooldown</c> geçer. Sonuç emote kimliğidir
/// (yoksa null); botun sahibi (tek kişilikte bot, ağda host) isteği normal emote kuralıyla uygular.
/// </summary>
public class BotEmotes
{
    public const string TauntId = "taunt";
    public const string DanceId = "dance";
    public const string WaveId = "wave";

    readonly System.Random random;
    readonly float tauntChance;
    readonly float waveChance;
    readonly float safeSeconds;
    readonly float cooldown;
    float cooldownLeft;
    float safeFor;
    bool celebrated;

    public BotEmotes(int seed, float tauntChance, float waveChance, float safeSeconds, float cooldown)
    {
        random = new System.Random(unchecked(seed * 31 + 7));
        this.tauntChance = tauntChance;
        this.waveChance = waveChance;
        this.safeSeconds = System.Math.Max(0.1f, safeSeconds);
        this.cooldown = System.Math.Max(0f, cooldown);
    }

    /// <summary>
    /// Zamanı ilerletir. <paramref name="safe"/>: yakında tehlike yok ve bot duruyor. Uzun süre güvendeyse bazen el sallar.
    /// </summary>
    public string Tick(float dt, bool safe)
    {
        if (dt < 0f) dt = 0f;
        if (cooldownLeft > 0f) cooldownLeft -= dt;
        safeFor = safe ? safeFor + dt : 0f;
        if (safeFor < safeSeconds) return null;

        safeFor = 0f;
        return Roll(waveChance) ? Use(WaveId) : null;
    }

    /// <summary>Başka bir oyuncu elendi: bazen alay eder.</summary>
    public string OnElimination() => Roll(tauntChance) ? Use(TauntId) : null;

    /// <summary>Bot maçı kazandı: bir kez dans eder (beklemeye bakmaz).</summary>
    public string OnWin()
    {
        if (celebrated) return null;
        celebrated = true;
        return Use(DanceId);
    }

    /// <summary>Hiçbir tehlike <paramref name="distance"/> kadar yakında değil mi (bot durup emote yapabilir mi)?</summary>
    public static bool IsSafe(UnityEngine.Vector2 at, System.Collections.Generic.IReadOnlyList<DangerZone> dangers, float distance)
    {
        if (dangers == null) return true;
        foreach (DangerZone danger in dangers)
            if (UnityEngine.Vector2.Distance(at, danger.Position) - danger.Radius < distance) return false;
        return true;
    }

    /// <summary>Yeni maç.</summary>
    public void Reset()
    {
        celebrated = false;
        cooldownLeft = 0f;
        safeFor = 0f;
    }

    bool Roll(float chance) => cooldownLeft <= 0f && random.NextDouble() < chance;

    string Use(string id)
    {
        cooldownLeft = cooldown;
        return id;
    }
}
