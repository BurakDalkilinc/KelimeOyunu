using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Karıştırıcı yaratığın (ohio) kuralları: dönüşüm havuzu (global olmayan, kovalayan yaratık kelimeleri; etiketlerden seçilir),
/// her aralıkta haritadaki yaratıkları rastgele başka yaratıklara dönüştürme, bitince eski hâllerine döndürme ve
/// haritada yaratık yoksa birkaç rastgele yaratık doğurma. Düz C# sınıfı, test edilebilir.
/// </summary>
public static class ShuffleRules
{
    /// <summary>Havuza giremeyen etiketler: yerinde duran, anında vuran ya da yaratık olmayan türler.</summary>
    static readonly string[] ExcludedTags =
    {
        "trap", "pull", "instant", "area", "sanctuary", "shuffle", "boss", "weapon", "melee", "vehicle", "explosive", "sky",
    };

    /// <summary>Kelime dönüşüm havuzuna girer mi? (Saldırı kelimesi, global değil, kendi hızıyla koşan yaratık.)</summary>
    public static bool IsPoolWord(WordEntry word)
    {
        if (word == null || word.category != WordEntry.CategoryAttack || word.scope != WordEntry.ScopeTarget) return false;
        if (word.stats == null || word.stats.speed <= 0f) return false;
        foreach (string tag in ExcludedTags)
            if (word.HasTag(tag)) return false;
        return true;
    }

    /// <summary>Kelime listesinden dönüşüm havuzunu kurar.</summary>
    public static List<WordEntry> BuildPool(IEnumerable<WordEntry> words)
    {
        var pool = new List<WordEntry>();
        if (words == null) return pool;
        foreach (WordEntry word in words)
            if (IsPoolWord(word)) pool.Add(word);
        return pool;
    }

    /// <summary>Karıştırıcının dönüştürebileceği yaratık mı? (Mermi, başka karıştırıcı ve bitenler değil.)</summary>
    public static bool CanShuffle(CreatureModel creature)
    {
        return creature != null && !creature.IsFinished && !creature.IsProjectile && !creature.IsShuffler && creature.Word != null;
    }

    /// <summary>
    /// Bir kare: ömrü ilerler; aralık dolunca <paramref name="creatures"/> içindeki her yaratığa havuzdan (kendisinden farklı)
    /// rastgele bir kılık giydirir. Ömrü bitince dönüştürdüklerinin hepsi eski hâline döner. Dönüştürülen yaratık sayısı.
    /// </summary>
    public static int Tick(CreatureModel shuffler, float deltaSeconds, IEnumerable<CreatureModel> creatures, GameConfig config)
    {
        if (shuffler == null || !shuffler.IsShuffler || shuffler.IsFinished) return 0;

        shuffler.Age(deltaSeconds);
        if (shuffler.IsFinished)
        {
            Restore(shuffler);
            return 0;
        }

        shuffler.ShuffleCooldownLeft -= Mathf.Max(0f, deltaSeconds);
        if (shuffler.ShuffleCooldownLeft > 0f) return 0;
        shuffler.ShuffleCooldownLeft = config.shuffleIntervalSeconds;

        IReadOnlyList<WordEntry> pool = shuffler.ShufflePool;
        if (pool == null || pool.Count == 0 || creatures == null) return 0;
        System.Random random = shuffler.ShuffleRandom ?? (shuffler.ShuffleRandom = new System.Random(1));

        int changed = 0;
        foreach (CreatureModel creature in creatures)
        {
            if (!CanShuffle(creature)) continue;

            WordEntry disguise = Pick(pool, creature.ShownWord, random);
            if (disguise == null) continue;
            creature.PutOnDisguise(disguise, config.shuffleSpeedScaleMin, config.shuffleSpeedScaleMax);
            if (!shuffler.Shuffled.Contains(creature)) shuffler.Shuffled.Add(creature);
            changed++;
        }
        return changed;
    }

    /// <summary>Karıştırıcının dönüştürdüğü bütün yaratıkları eski hâllerine döndürür.</summary>
    public static void Restore(CreatureModel shuffler)
    {
        if (shuffler == null) return;
        foreach (CreatureModel creature in shuffler.Shuffled) creature.TakeOffDisguise();
        shuffler.Shuffled.Clear();
    }

    /// <summary>
    /// Karıştırıcı kelimesi oynandığında haritada dönüştürülecek yaratık yoksa doğacak rastgele yaratıklar
    /// (<see cref="GameConfig.shuffleExtraCreatures"/> tane, havuzdan, aynı hedefe). Yaratık varsa boş liste.
    /// </summary>
    public static List<CreatureModel> BuildExtras(IEnumerable<CreatureModel> existing, IReadOnlyList<WordEntry> pool, PlayerState target,
                                                  Vector2 targetPosition, GameConfig config, ArenaBounds arena, System.Random random,
                                                  TerrainMap map = null)
    {
        var extras = new List<CreatureModel>();
        if (pool == null || pool.Count == 0 || target == null) return extras;
        if (existing != null)
            foreach (CreatureModel creature in existing)
                if (CanShuffle(creature)) return extras;

        for (int i = 0; i < config.shuffleExtraCreatures; i++)
        {
            WordEntry word = pool[random.Next(pool.Count)];
            List<CreatureModel> models = CreatureBuilder.BuildAttack(word, target, targetPosition, config, arena, random, map);
            if (models.Count > 0) extras.Add(models[0]); // Sürü kelimesinden tek üye
        }
        return extras;
    }

    static WordEntry Pick(IReadOnlyList<WordEntry> pool, WordEntry current, System.Random random)
    {
        if (pool.Count == 1) return pool[0] == current ? null : pool[0];
        for (int attempt = 0; attempt < 8; attempt++)
        {
            WordEntry candidate = pool[random.Next(pool.Count)];
            if (candidate != current) return candidate;
        }
        return null;
    }
}
