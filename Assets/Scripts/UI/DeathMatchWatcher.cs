using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// Ölüm tekrarı parçalarını maça bağlar: tur kaynağının (<see cref="TurnViewSource"/>) yanına ekran kaydını
/// (<see cref="ReplayRecorder"/>), tekrar ekranını (<see cref="DeathReplayScreen"/>) ve ölüm bildirimini (<see cref="KillFeed"/>)
/// kendiliğinden ekler; sahneye elle bir şey koymak gerekmez. Ölümleri başarım defterine de iletir (Kendi Kuyunu Kazdın,
/// Nezaket, Çok Ani). Tek kişilikte ve ağda aynı çalışır.
/// </summary>
public class DeathMatchWatcher : MonoBehaviour
{
    TurnViewSource source;
    readonly List<string> kinds = new List<string>();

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
        {
            GameObject host = found.gameObject;
            if (host.GetComponent<ReplayRecorder>() == null) host.AddComponent<ReplayRecorder>(); // Tekrar ekranından önce
            if (host.GetComponent<DeathReplayScreen>() == null) host.AddComponent<DeathReplayScreen>();
            if (host.GetComponent<KillFeed>() == null) host.AddComponent<KillFeed>();
            if (host.GetComponent<DeathMatchWatcher>() == null) host.AddComponent<DeathMatchWatcher>();
        }
    }

    void Awake() => source = GetComponent<TurnViewSource>();

    void OnEnable() => DeathEvents.Died += OnDied;
    void OnDisable() => DeathEvents.Died -= OnDied;

    void OnDied(int victimId, DamageCause cause)
    {
        if (source == null) return;
        PlayerState local = source.LocalPlayer;
        if (local == null || local.IsBot) return;

        ITurnView view = source.View;
        int turn = view != null ? view.TurnNumber : -1;
        DeathAchievementRules.Collect(cause, victimId, local.Id, turn, kinds);
        foreach (string kind in kinds) AchievementService.Book.RecordEvent(kind);
    }
}
