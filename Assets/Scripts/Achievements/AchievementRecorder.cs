using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// Maçtaki olayları başarım defterine iletir (yalnızca bu bilgisayardaki oyuncunun yaptıkları sayılır).
/// Tur kaynağının (<see cref="TurnViewSource"/>) yanına kendiliğinden eklenir; sahneye elle koymak gerekmez.
/// Kurallar <see cref="AchievementMatchTracker"/> ve <see cref="AchievementBook"/> içindedir; burası yalnızca bağlantı.
/// </summary>
public class AchievementRecorder : MonoBehaviour
{
    TurnViewSource source;
    ITurnView subscribed;
    AchievementMatchTracker tracker;
    bool collectionDirty;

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
            if (found.GetComponent<AchievementRecorder>() == null) found.gameObject.AddComponent<AchievementRecorder>();
    }

    void Awake()
    {
        source = GetComponent<TurnViewSource>();
        tracker = new AchievementMatchTracker(AchievementService.Book, GameConfigLoader.Get().achievementThreatGraceSeconds);
        tracker.BeginMatch();
        collectionDirty = true; // Önceki sürümlerden kalan defter ilerlemesi de sayılsın.
    }

    /// <summary>Ağ maçında tur görünümü sonradan oluşur (ya da yenilenir); her karede kontrol edip aboneliği tazeler.</summary>
    void Update()
    {
        ITurnView view = source != null ? source.View : null;
        if (view != subscribed)
        {
            Unsubscribe();
            subscribed = view;
            if (subscribed != null)
            {
                subscribed.WriterSelected += OnWriterSelected;
                subscribed.WordPlayed += OnWordPlayed;
                subscribed.MatchEnded += OnMatchEnded;
                subscribed.PhaseChanged += OnPhaseChanged;
            }
        }

        PlayerState local = source != null ? source.LocalPlayer : null;
        if (local != null) tracker.Tick(Time.time, true, local.IsAlive, local.Health.Current);
    }

    /// <summary>Defter kendi kaydını kelime olayında yapar; sayıyı bir kare sonra okumak sıranın önemini ortadan kaldırır.</summary>
    void LateUpdate()
    {
        if (!collectionDirty) return;
        collectionDirty = false;
        AchievementService.Book.RecordCollection(CollectionService.Book.DiscoveredCount);
    }

    void OnDisable()
    {
        Unsubscribe();
        AchievementService.Save();
    }

    void Unsubscribe()
    {
        if (subscribed == null) return;
        subscribed.WriterSelected -= OnWriterSelected;
        subscribed.WordPlayed -= OnWordPlayed;
        subscribed.MatchEnded -= OnMatchEnded;
        subscribed.PhaseChanged -= OnPhaseChanged;
        subscribed = null;
    }

    bool IsLocal(PlayerState player)
    {
        // Ağda oyuncu nesneleri yeniden kurulabilir; bu yüzden nesne değil kimlik karşılaştırılır.
        PlayerState local = source.LocalPlayer;
        return player != null && local != null && player.Id == local.Id;
    }

    void OnWriterSelected(PlayerState writer) => tracker.WriterSelected(IsLocal(writer));

    void OnWordPlayed(PlayerState writer, WordEntry word)
    {
        if (word == null) return;
        PlayerState local = source.LocalPlayer;
        tracker.WordPlayed(IsLocal(writer), word, Time.time, local != null && local.IsAlive);
        collectionDirty = true;
    }

    void OnMatchEnded(PlayerState winner)
    {
        PlayerState local = source.LocalPlayer;
        if (local == null) return;
        int players = source.Players != null ? source.Players.Count : 0;
        tracker.MatchEnded(IsLocal(winner), local.IsAlive, local.Health.Current, players);
        collectionDirty = true;
        AchievementService.Save();
    }

    /// <summary>Maç bittikten sonra yeni maç hazırlandıysa maça özel sayaçlar sıfırlanır; yazma aşaması süre sayacını başlatır.</summary>
    void OnPhaseChanged(TurnPhase phase)
    {
        if (tracker.Ended && phase != TurnPhase.MatchOver) tracker.BeginMatch();
        if (phase == TurnPhase.Typing) tracker.TypingStarted(Time.time);
    }
}
