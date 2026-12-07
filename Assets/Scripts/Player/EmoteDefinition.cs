using System;

/// <summary>
/// Bir emote'un (dans, alay, el salla...) verisi: Resources/Data/emotes.json içindeki bir satır. Yeni emote = JSON'a satır;
/// hareketin şekli <see cref="style"/>'dan gelir (pozları <see cref="CharacterPoses"/> çizer). Düz veri.
/// </summary>
[Serializable]
public class EmoteDefinition
{
    /// <summary>Kimlik ("dance", "wave"...). Başarımlar ve botlar bu adla ister.</summary>
    public string id;

    /// <summary>Çarkta görünen adın çeviri anahtarı ("emote.dance").</summary>
    public string nameKey;

    /// <summary>Hareketin şekli: dance, robot, taunt, wave, flex, cry, laugh, play_dead (bkz. <see cref="CharacterPoses"/>).</summary>
    public string style;

    /// <summary>Süre (sn). <see cref="untilCancelled"/> ise önemsizdir.</summary>
    public float seconds = 2f;

    /// <summary>Başlarken çalan ses (Resources/Audio adı); boşsa sessiz.</summary>
    public string sound;

    /// <summary>Yürürken de sürer mi (dans, ölü taklidi)? Değilse yürümeye başlayınca biter.</summary>
    public bool keepsWhileWalking;

    /// <summary>Kendiliğinden bitmez; aynı emote tekrar istenince (ya da saldırınca) biter (ölü taklidi).</summary>
    public bool untilCancelled;

    /// <summary>Yumruk yiyince komik "plak cızırtısı" ile kesilir (dans).</summary>
    public bool scratchOnHit;

    /// <summary>Yakındakiler aynı anda yaparsa ritmi eşlenir ve yerde disko ışıkları çıkar (dans).</summary>
    public bool groupDance;

    /// <summary>Çarktaki simge (Resources/Sprites adı).</summary>
    public string icon;

    /// <summary>Başın üstünde çıkan küçük resim (dil çıkaran yüz, parıltı...); boşsa yok.</summary>
    public string prop;

    /// <summary>Başın üstünde çıkan yazının çeviri anahtarı ("selam!", "HAHA"); boşsa yok.</summary>
    public string bubbleKey;
}
