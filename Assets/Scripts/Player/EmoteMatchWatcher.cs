using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// Maçın emote/bekleme görüntüsüne gereken bilgisini her kare <see cref="EmoteWorld"/>'e yazar (kazanan, büyük tehdit, yazan,
/// elenen sayısı, yerel oyuncu hayalet mi) ve yerel oyuncunun emote olaylarını başarım defterine iletir (Kibar, Dans Pisti,
/// Ölü Taklidi). Tur kaynağının (<see cref="TurnViewSource"/>) yanına kendiliğinden eklenir; tek kişilikte ve ağda aynı çalışır.
/// </summary>
public class EmoteMatchWatcher : MonoBehaviour
{
    TurnViewSource source;
    readonly EmoteMatchCounter counter = new EmoteMatchCounter();
    TurnPhase lastPhase = TurnPhase.NotStarted;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void InstallHooks()
    {
        SceneManager.sceneLoaded -= OnSceneLoaded;
        SceneManager.sceneLoaded += OnSceneLoaded;
        AttachToSources();
    }

    static void OnSceneLoaded(Scene scene, LoadSceneMode mode) => AttachToSources();

    static void AttachToSources()
    {
        foreach (TurnViewSource found in FindObjectsByType<TurnViewSource>(FindObjectsInactive.Include))
            if (found.GetComponent<EmoteMatchWatcher>() == null) found.gameObject.AddComponent<EmoteMatchWatcher>();
    }

    void Awake() => source = GetComponent<TurnViewSource>();

    void OnEnable()
    {
        EmoteEvents.LocalEmoteStarted += OnEmoteStarted;
        EmoteEvents.LocalGroupDance += OnGroupDance;
        EmoteEvents.LocalPlayDeadFooled += OnPlayDeadFooled;
    }

    void OnDisable()
    {
        EmoteEvents.LocalEmoteStarted -= OnEmoteStarted;
        EmoteEvents.LocalGroupDance -= OnGroupDance;
        EmoteEvents.LocalPlayDeadFooled -= OnPlayDeadFooled;
        EmoteWorld.Reset();
    }

    void Update()
    {
        ITurnView view = source != null ? source.View : null;
        if (view == null) { EmoteWorld.Reset(); return; }

        TurnPhase phase = view.Phase;
        if (lastPhase == TurnPhase.MatchOver && phase != TurnPhase.MatchOver) counter.BeginMatch(); // Yeni maç
        lastPhase = phase;

        EmoteWorld.WinnerId = phase == TurnPhase.MatchOver && view.Winner != null ? view.Winner.Id : -1;
        EmoteWorld.ThreatWarning = MusicDirector.Choose(true, phase, view.CurrentWord) == MusicTrack.Threat;
        EmoteWorld.WriterId = (phase == TurnPhase.Dice || phase == TurnPhase.Typing) && view.Writer != null ? view.Writer.Id : -1;

        PlayerState local = source.LocalPlayer;
        EmoteWorld.LocalId = local != null ? local.Id : -1;
        EmoteWorld.LocalIsGhost = local != null && !local.IsAlive;

        int eliminated = 0;
        if (source.Players != null) foreach (PlayerState each in source.Players) if (!each.IsAlive) eliminated++;
        EmoteWorld.Eliminations = eliminated;
    }

    void OnEmoteStarted(string id)
    {
        int count = counter.Count(id);
        AchievementService.Book.RecordEmote(AchievementKind.EmotesUsed, id, count);
    }

    void OnGroupDance() => AchievementService.Book.RecordEmote(AchievementKind.GroupDance, null, 1);

    void OnPlayDeadFooled() => AchievementService.Book.RecordEmote(AchievementKind.PlayDeadFooled, null, 1);
}
