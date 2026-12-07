/// <summary>Emote isteğinin sonucu (<see cref="EmoteState.Request"/>).</summary>
public enum EmoteRequestResult
{
    /// <summary>Kabul edilmedi (bekleme sürüyor ya da emote yok).</summary>
    Rejected,
    /// <summary>Emote başladı.</summary>
    Started,
    /// <summary>Süresiz emote (ölü taklidi) tekrar istendi: bitti, karakter kalktı.</summary>
    Stopped,
}
