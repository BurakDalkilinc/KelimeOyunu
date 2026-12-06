using System.Collections.Generic;

/// <summary>
/// Tek bir maçı yerel oyuncu açısından izler ve başarım defterine olay gönderir: yazma süresi, küresel tehditten sağ çıkma,
/// yeniden canlanma, can kaybı ve maç sonu. Unity'den bağımsızdır; zaman ve can bilgisi dışarıdan verilir (testte elle).
/// </summary>
public class AchievementMatchTracker
{
    readonly AchievementBook book;
    readonly float threatGraceSeconds;
    /// <summary>Sürmekte olan, sağ çıkılırsa sayılacak bir küresel tehdit.</summary>
    class PendingThreat
    {
        public float End;
        public WordEntry Word;
        public bool Harmed;
    }

    readonly List<PendingThreat> pendingThreats = new List<PendingThreat>();

    float turnStart = -1f;
    bool localWriter;
    int lastHealth = -1;
    bool wasGhost;
    bool lostLife;
    bool ended;
    int threatsSurvived;

    /// <param name="threatGraceSeconds">Tehdidin süresi bittikten sonra sağ sayılmak için beklenen ek süre (son vuruşlar, patlama).</param>
    public AchievementMatchTracker(AchievementBook book, float threatGraceSeconds)
    {
        this.book = book;
        this.threatGraceSeconds = threatGraceSeconds < 0f ? 0f : threatGraceSeconds;
    }

    /// <summary>Maç bitti mi (yeni maç başlayana kadar olaylar sayılmaz)?</summary>
    public bool Ended => ended;

    /// <summary>Bu maçta sağ çıkılan küresel tehdit sayısı.</summary>
    public int ThreatsSurvived => threatsSurvived;

    /// <summary>Bu maçta can kaybedildi mi?</summary>
    public bool LostLife => lostLife;

    /// <summary>Yeni maç: maça özel sayaçlar sıfırlanır.</summary>
    public void BeginMatch()
    {
        pendingThreats.Clear();
        turnStart = -1f;
        localWriter = false;
        lastHealth = -1;
        wasGhost = false;
        lostLife = false;
        ended = false;
        threatsSurvived = 0;
    }

    /// <summary>Zar birini seçti (zar animasyonu henüz sürüyor).</summary>
    public void WriterSelected(bool isLocal)
    {
        localWriter = isLocal;
        turnStart = -1f;
    }

    /// <summary>Yazma aşaması başladı; yazan yerel oyuncuysa yazma süresi buradan sayılır.</summary>
    public void TypingStarted(float time)
    {
        if (ended) return;
        turnStart = localWriter ? time : -1f;
    }

    /// <summary>Bir kelime kabul edildi (yazan kim olursa olsun).</summary>
    public void WordPlayed(bool isLocal, WordEntry word, float time, bool localAlive)
    {
        if (ended || word == null) return;

        if (isLocal)
        {
            float seconds = turnStart >= 0f ? time - turnStart : -1f;
            book.RecordWord(word, seconds);
            turnStart = -1f;
        }

        // Küresel tehdit: uyarı + süre + pay bittiğinde hâlâ hayattaysa sağ çıkmış sayılır.
        if (word.scope == WordEntry.ScopeGlobal && localAlive)
        {
            float warning = word.stats != null ? word.stats.warningSeconds : 0f;
            float duration = word.stats != null ? word.stats.duration : 0f;
            pendingThreats.Add(new PendingThreat { End = time + warning + duration + threatGraceSeconds, Word = word });
        }
    }

    /// <summary>Her karede: yerel oyuncunun canı ve hayatta olup olmadığı.</summary>
    public void Tick(float time, bool hasLocal, bool alive, int health)
    {
        if (ended || !hasLocal) return;

        if (lastHealth >= 0 && health < lastHealth)
        {
            lostLife = true;
            foreach (PendingThreat pending in pendingThreats) pending.Harmed = true; // Tehdit sürerken can gitti
        }
        lastHealth = health;

        if (!alive)
        {
            wasGhost = true;
            pendingThreats.Clear(); // Elenen tehditten sağ çıkmış sayılmaz.
            return;
        }

        if (wasGhost)
        {
            wasGhost = false;
            book.RecordRevive();
        }

        for (int i = pendingThreats.Count - 1; i >= 0; i--)
        {
            PendingThreat pending = pendingThreats[i];
            if (time < pending.End) continue;
            pendingThreats.RemoveAt(i);
            Survive(pending);
        }
    }

    /// <summary>Maç bitti. Süresi dolmamış tehditlerden de hayatta bitirildiyse sağ çıkılmış sayılır.</summary>
    public void MatchEnded(bool won, bool alive, int finalHealth, int playerCount)
    {
        if (ended) return;

        if (alive)
            foreach (PendingThreat pending in pendingThreats) Survive(pending);
        pendingThreats.Clear();

        ended = true;
        book.RecordMatchEnd(new MatchOutcome { Won = won, FinalHealth = finalHealth, LostLife = lostLife, PlayerCount = playerCount });
    }

    void Survive(PendingThreat pending)
    {
        threatsSurvived++;
        book.RecordThreatSurvived(threatsSurvived, pending.Word, !pending.Harmed);
    }
}
