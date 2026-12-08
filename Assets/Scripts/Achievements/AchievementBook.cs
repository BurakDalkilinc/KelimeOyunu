using System;
using System.Collections.Generic;
using System.Globalization;

/// <summary>
/// Başarımların ilerlemesi ve açılması. Unity'den bağımsız düz C# sınıfı: olayları (<see cref="RecordWord"/>, <see cref="RecordMatchEnd"/>...)
/// alır, ilgili başarımların ilerlemesini artırır, hedefe ulaşanı açar ve <see cref="Unlocked"/> olayını yayar.
/// Açılan başarım bir daha kilitlenmez; ilerleme hedefte durur.
/// </summary>
public class AchievementBook
{
    readonly List<AchievementDefinition> definitions = new List<AchievementDefinition>();
    readonly Dictionary<string, AchievementRecord> records = new Dictionary<string, AchievementRecord>();
    readonly Func<DateTime> clock;

    /// <summary>Bir başarım açıldığında (her başarım için bir kez).</summary>
    public event Action<AchievementDefinition> Unlocked;

    public AchievementBook(IEnumerable<AchievementDefinition> allAchievements, AchievementSaveData saved = null, Func<DateTime> clock = null)
    {
        this.clock = clock ?? (() => DateTime.UtcNow);

        var seen = new HashSet<string>();
        if (allAchievements != null)
            foreach (AchievementDefinition each in allAchievements)
                if (each != null && !string.IsNullOrEmpty(each.id) && seen.Add(each.id)) definitions.Add(each);

        foreach (AchievementDefinition each in definitions)
            records[each.id] = new AchievementRecord { id = each.id };

        // Kayıttaki bilinmeyen başarımlar (dosyadan çıkarılmış) yok sayılır.
        if (saved?.records != null)
            foreach (AchievementRecord old in saved.records)
            {
                if (old == null || string.IsNullOrEmpty(old.id) || !records.TryGetValue(old.id, out AchievementRecord record)) continue;
                record.progress = Math.Max(0, old.progress);
                record.unlocked = old.unlocked;
                record.unlockedUtc = old.unlockedUtc;
            }

        // Hedefi düşürülmüş başarımda kayıttaki ilerleme yeterliyse açık sayılır (olay yayılmaz: oyuncu zaten kazanmıştı).
        foreach (AchievementDefinition each in definitions)
        {
            AchievementRecord record = records[each.id];
            if (!record.unlocked && record.progress >= Target(each))
            {
                record.unlocked = true;
                record.unlockedUtc = Now();
            }
        }
    }

    /// <summary>Bütün başarımlar, dosyadaki sırayla.</summary>
    public IReadOnlyList<AchievementDefinition> Definitions => definitions;

    public int TotalCount => definitions.Count;

    public int UnlockedCount
    {
        get
        {
            int count = 0;
            foreach (AchievementRecord record in records.Values) if (record.unlocked) count++;
            return count;
        }
    }

    public bool IsUnlocked(string id) => id != null && records.TryGetValue(id, out AchievementRecord r) && r.unlocked;

    /// <summary>İlerleme (hedefi geçmez).</summary>
    public int Progress(string id)
    {
        if (id == null || !records.TryGetValue(id, out AchievementRecord r)) return 0;
        AchievementDefinition definition = Find(id);
        return definition == null ? r.progress : Math.Min(r.progress, Target(definition));
    }

    /// <summary>Açıldığı zaman (UTC, ISO 8601); açılmadıysa null.</summary>
    public string UnlockedUtc(string id) => id != null && records.TryGetValue(id, out AchievementRecord r) && r.unlocked ? r.unlockedUtc : null;

    public AchievementDefinition Find(string id)
    {
        foreach (AchievementDefinition each in definitions) if (each.id == id) return each;
        return null;
    }

    public static int Target(AchievementDefinition definition) => Math.Max(1, definition.target);

    // ---- Olaylar ----

    /// <summary>Yerel oyuncu bir kelime yazdı (kabul edildi). <paramref name="secondsTaken"/>: sıra gelişinden kabule kadar; bilinmiyorsa negatif.</summary>
    public List<AchievementDefinition> RecordWord(WordEntry word, float secondsTaken)
    {
        var unlocked = new List<AchievementDefinition>();
        if (word == null) return unlocked;

        foreach (AchievementDefinition each in definitions)
        {
            if (each.kind != AchievementKind.WordsWritten || !each.MatchesTags(word)) continue;
            if (each.maxSeconds > 0f && (secondsTaken < 0f || secondsTaken > each.maxSeconds)) continue;
            Add(each, 1, unlocked);
        }
        return unlocked;
    }

    /// <summary>Maç bitti.</summary>
    public List<AchievementDefinition> RecordMatchEnd(MatchOutcome outcome)
    {
        var unlocked = new List<AchievementDefinition>();
        foreach (AchievementDefinition each in definitions)
        {
            if (each.minPlayers > 0 && outcome.PlayerCount < each.minPlayers) continue;

            if (each.kind == AchievementKind.MatchesPlayed)
            {
                Add(each, 1, unlocked);
            }
            else if (each.kind == AchievementKind.Wins && outcome.Won)
            {
                if (each.maxHealth > 0 && outcome.FinalHealth > each.maxHealth) continue;
                if (each.flawless && outcome.LostLife) continue;
                Add(each, 1, unlocked);
            }
        }
        return unlocked;
    }

    /// <summary>
    /// Yerel oyuncu küresel bir tehditten sağ çıktı; <paramref name="survivedThisMatch"/> bu maçta bununla birlikte kaçıncı.
    /// <paramref name="threat"/> tehdidin kelimesi (etiket şartı için), <paramref name="unharmed"/> tehdit sürerken can kaybedilmedi mi.
    /// </summary>
    public List<AchievementDefinition> RecordThreatSurvived(int survivedThisMatch, WordEntry threat = null, bool unharmed = false)
    {
        var unlocked = new List<AchievementDefinition>();
        foreach (AchievementDefinition each in definitions)
        {
            if (each.kind != AchievementKind.ThreatsSurvived) continue;
            if (!each.MatchesTags(threat)) continue;         // "Lav Ustası" yalnızca yer lavda
            if (each.unharmed && !unharmed) continue;        // Hiç yanmadan / kapıyı bularak
            if (each.perMatch) Raise(each, survivedThisMatch, unlocked);
            else Add(each, 1, unlocked);
        }
        return unlocked;
    }

    /// <summary>Yerel oyuncu elendikten sonra yeniden canlandı.</summary>
    public List<AchievementDefinition> RecordRevive()
    {
        var unlocked = new List<AchievementDefinition>();
        foreach (AchievementDefinition each in definitions)
            if (each.kind == AchievementKind.Revived) Add(each, 1, unlocked);
        return unlocked;
    }

    /// <summary>Defterde keşfedilen kelime sayısı değişti.</summary>
    public List<AchievementDefinition> RecordCollection(int discovered)
    {
        var unlocked = new List<AchievementDefinition>();
        foreach (AchievementDefinition each in definitions)
            if (each.kind == AchievementKind.CollectionDiscovered) Raise(each, discovered, unlocked);
        return unlocked;
    }

    /// <summary>
    /// Yerel oyuncunun emote olayı (<see cref="AchievementKind.EmotesUsed"/>, <see cref="AchievementKind.GroupDance"/>,
    /// <see cref="AchievementKind.PlayDeadFooled"/>). <paramref name="emoteId"/> yapılan emote (etiket şartı için),
    /// <paramref name="countThisMatch"/> bu maçta kaçıncı (<c>perMatch</c> başarımları için).
    /// </summary>
    public List<AchievementDefinition> RecordEmote(string kind, string emoteId, int countThisMatch)
    {
        var unlocked = new List<AchievementDefinition>();
        foreach (AchievementDefinition each in definitions)
        {
            if (each.kind != kind) continue;
            if (each.tags != null && each.tags.Length > 0 && Array.IndexOf(each.tags, emoteId) < 0) continue;
            if (each.perMatch) Raise(each, countThisMatch, unlocked);
            else Add(each, 1, unlocked);
        }
        return unlocked;
    }

    /// <summary>Şartsız tek olay (+1): ölüm başarımları (<see cref="AchievementKind.SelfElimination"/> gibi).</summary>
    public List<AchievementDefinition> RecordEvent(string kind)
    {
        var unlocked = new List<AchievementDefinition>();
        foreach (AchievementDefinition each in definitions)
            if (each.kind == kind) Add(each, 1, unlocked);
        return unlocked;
    }

    // ---- Kayıt ----

    public AchievementSaveData ToSaveData()
    {
        var data = new AchievementSaveData { version = AchievementSaveData.CurrentVersion };
        foreach (AchievementDefinition each in definitions)
        {
            AchievementRecord r = records[each.id];
            if (r.progress == 0 && !r.unlocked) continue;
            data.records.Add(new AchievementRecord { id = r.id, progress = r.progress, unlocked = r.unlocked, unlockedUtc = r.unlockedUtc });
        }
        return data;
    }

    // ---- İç ----

    void Add(AchievementDefinition definition, int amount, List<AchievementDefinition> unlocked)
    {
        AchievementRecord record = records[definition.id];
        if (record.unlocked) return;
        record.progress = Math.Min(Target(definition), record.progress + amount);
        CheckUnlock(definition, record, unlocked);
    }

    void Raise(AchievementDefinition definition, int value, List<AchievementDefinition> unlocked)
    {
        AchievementRecord record = records[definition.id];
        if (record.unlocked || value <= record.progress) return;
        record.progress = Math.Min(Target(definition), value);
        CheckUnlock(definition, record, unlocked);
    }

    void CheckUnlock(AchievementDefinition definition, AchievementRecord record, List<AchievementDefinition> unlocked)
    {
        if (record.progress < Target(definition)) return;
        record.unlocked = true;
        record.unlockedUtc = Now();
        unlocked.Add(definition);
        Unlocked?.Invoke(definition);
    }

    string Now() => clock().ToString("o", CultureInfo.InvariantCulture);
}
