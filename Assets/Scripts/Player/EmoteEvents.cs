using System;

/// <summary>
/// Bu bilgisayardaki oyuncunun emote olayları (başarımlar dinler): emote başlattı, ortak dansa katıldı, ölü taklidiyle bir yaratığı
/// "kandırdı". <see cref="EmotePlayer"/> yollar, <see cref="EmoteMatchWatcher"/> başarım defterine iletir.
/// </summary>
public static class EmoteEvents
{
    /// <summary>Yerel oyuncu bir emote başlattı (kimliğiyle).</summary>
    public static event Action<string> LocalEmoteStarted;

    /// <summary>Yerel oyuncu ortak dansa katıldı.</summary>
    public static event Action LocalGroupDance;

    /// <summary>Yerel oyuncu ölü taklidi yaparken bir yaratık yanından geçip vurmadan gitti.</summary>
    public static event Action LocalPlayDeadFooled;

    public static void RaiseEmoteStarted(string id) => LocalEmoteStarted?.Invoke(id);
    public static void RaiseGroupDance() => LocalGroupDance?.Invoke();
    public static void RaisePlayDeadFooled() => LocalPlayDeadFooled?.Invoke();
}
