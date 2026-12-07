using UnityEngine.InputSystem;

/// <summary>
/// Emote tuşları: çark tuşu (Ayarlar'dan seçilir, varsayılan T) basılı tutulunca çark açılır, bırakınca seçilen emote istenir;
/// 4-5-6-7 ilk dört emote'un hızlı tuşlarıdır (1-2-3 envanterde). Sahibi yazı sırası, menü ya da düşme gibi durumlarda
/// <c>allowed</c> = false verir; o zaman çark kapanır. İsteğin kendisini maç kuralı (tek kişilikte oyuncu, ağda host) işler.
/// </summary>
public static class EmoteInput
{
    /// <summary>Hızlı tuşu olan emote sayısı (4, 5, 6, 7).</summary>
    public const int QuickKeyCount = 4;

    /// <summary>İlk hızlı tuşun rakamı.</summary>
    public const int FirstQuickDigit = 4;

    /// <summary>Ayarlar'da seçilebilen çark tuşları (oyunun başka tuşlarıyla çakışmayanlar).</summary>
    public static readonly string[] WheelKeyOptions = { "T", "G", "B", "V", "Z", "X", "C", "Q" };

    public static bool IsValidWheelKey(string name) => !string.IsNullOrEmpty(name) && System.Array.IndexOf(WheelKeyOptions, name) >= 0;

    /// <summary>Seçili çark tuşu.</summary>
    public static Key WheelKey
    {
        get
        {
            string name = SettingsService.Current.emoteWheelKey;
            return IsValidWheelKey(name) && System.Enum.TryParse(name, out Key key) ? key : Key.T;
        }
    }

    /// <summary>
    /// Bu karede istenen emote'un listedeki numarası; istek yoksa -1. <paramref name="allowed"/> false ise (yazarken, menüde) çark
    /// kapanır ve hiçbir şey istenmez.
    /// </summary>
    public static int Read(bool allowed)
    {
        Keyboard keyboard = Keyboard.current;
        if (!allowed || keyboard == null || UiInputBlock.IsBlocked)
        {
            EmoteWheel.Close();
            return -1;
        }

        int count = EmoteCatalog.Default.Count;
        Key[] quick = { Key.Digit4, Key.Digit5, Key.Digit6, Key.Digit7 };
        Key[] numpad = { Key.Numpad4, Key.Numpad5, Key.Numpad6, Key.Numpad7 };
        for (int i = 0; i < QuickKeyCount && i < count; i++)
            if (keyboard[quick[i]].wasPressedThisFrame || keyboard[numpad[i]].wasPressedThisFrame) return i;

        var wheelKey = keyboard[WheelKey];
        if (wheelKey.wasPressedThisFrame) EmoteWheel.Open();
        if (EmoteWheel.IsOpen && !wheelKey.isPressed)
        {
            int chosen = EmoteWheel.Selected;
            EmoteWheel.Close();
            return chosen;
        }
        return -1;
    }
}
