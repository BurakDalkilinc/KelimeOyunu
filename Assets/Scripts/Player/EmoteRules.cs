/// <summary>
/// Emote kuralları (düz hesap, test edilebilir): ne zaman başlar, ne zaman biter. Bekleme süresi spam'i engeller; yürümek dans ve
/// ölü taklidi dışındaki emote'ları bitirir; silah/yumruk kullanmak hepsini bitirir; süreli emote süresi dolunca biter.
/// </summary>
public static class EmoteRules
{
    /// <summary>Yeni emote istenebilir mi (bekleme bitti mi)? Süresiz emote'u kapatmak için bekleme gerekmez.</summary>
    public static bool CanStart(float cooldownLeft) => cooldownLeft <= 0f;

    /// <summary>Bu istek oynayan süresiz emote'u kapatır mı (ölü taklidinde tekrar basınca kalkar)?</summary>
    public static bool IsToggleOff(EmoteDefinition playing, EmoteDefinition requested)
        => playing != null && requested != null && playing.untilCancelled && playing.id == requested.id;

    /// <summary>Yürümeye başlayınca biter mi?</summary>
    public static bool EndsWhenMoving(EmoteDefinition emote) => emote != null && !emote.keepsWhileWalking;

    /// <summary>Süresi doldu mu? Süresiz emote kendiliğinden bitmez.</summary>
    public static bool IsOver(EmoteDefinition emote, float elapsed)
        => emote == null || (!emote.untilCancelled && elapsed >= System.Math.Max(0.1f, emote.seconds));

    /// <summary>Yumruk yiyince plak cızırtısıyla mı kesilir?</summary>
    public static bool ScratchesOnHit(EmoteDefinition emote) => emote != null && emote.scratchOnHit;
}
