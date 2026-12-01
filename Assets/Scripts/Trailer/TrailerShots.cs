#if UNITY_EDITOR
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Fragmanın sahneleri: her biri ayrı bir Play'de, kendi haritası ve tohumuyla kaydedilir (bkz. <see cref="TrailerDirector"/>).
/// Kurgu (kesme, yazı, müzik) Remotion projesindedir: Steam/Trailer/remotion.
/// </summary>
public static class TrailerShots
{
    /// <summary>Fragmanda oyun dili (ekrandaki oyun yazıları).</summary>
    public const string Language = "en";

    /// <summary>Sahne adları, kayıt sırasıyla.</summary>
    public static readonly string[] All = { "opening", "typing", "chaos", "dragon", "nuke", "finale" };

    public static TrailerShotSettings SettingsFor(string shot)
    {
        switch (shot)
        {
            case "opening": return new TrailerShotSettings(MapTheme.VillageId, 1101);
            case "typing": return new TrailerShotSettings(MapTheme.VillageId, 2202) { HeroWritesFirst = true };
            case "chaos": return new TrailerShotSettings(MapTheme.SnowId, 3303);
            case "dragon": return new TrailerShotSettings(MapTheme.DesertId, 4404);
            case "nuke": return new TrailerShotSettings(MapTheme.VillageId, 5505);
            case "finale": return new TrailerShotSettings(MapTheme.SnowId, 6606);
            default: return null;
        }
    }

    public static IEnumerator Run(string shot, TrailerDirector d)
    {
        switch (shot)
        {
            case "opening": return Opening(d);
            case "typing": return Typing(d);
            case "chaos": return Chaos(d);
            case "dragon": return Threat(d, "ejderha", 18f);
            case "nuke": return Threat(d, "atom_bombasi", 14f);
            case "finale": return Finale(d);
            default: return null;
        }
    }

    /// <summary>Tüm arena, 20 oyuncu, zar dönüyor.</summary>
    static IEnumerator Opening(TrailerDirector d)
    {
        d.ForceOverview = true;
        d.StartRecording();
        yield return d.Wait(6f);
    }

    /// <summary>Zar seni seçer, kelimeyi harf harf yazarsın, yaratık çıkar ve kaçarsın.</summary>
    static IEnumerator Typing(TrailerDirector d)
    {
        d.StartRecording();
        while (d.Runner.Turns.Phase != TurnPhase.Typing) yield return null;
        d.Runner.Turns.DebugForcedWriter = d.FirstBot(); // Sonraki zarlar bota

        yield return d.Wait(d.Config.typingInputGraceSeconds + 0.7f);
        yield return d.Type("DINOSAUR", 0.11f);
        d.AutopilotOn = true;
        yield return d.Wait(11f);
    }

    /// <summary>Kısa aralıklarla yazılan kelimeler: kurtlar, zombi, hortum, bomba, tank, yeti; sen kaçıyorsun.</summary>
    static IEnumerator Chaos(TrailerDirector d)
    {
        d.AutopilotOn = true;
        yield return d.Wait(0.5f); // Kamera yerine otursun
        d.StartRecording();

        var beats = new (float wait, string word)[]
        {
            (0.4f, "kurt"), (2.0f, "zombi"), (2.0f, "kasirga"), (1.6f, "bomba"), (1.6f, "tank"), (1.6f, "yeti"),
        };
        foreach ((float wait, string word) in beats)
        {
            yield return d.Wait(wait);
            d.Play(word, d.NearbyBot());
        }
        yield return d.Wait(5f);
    }

    /// <summary>Küresel tehdit ve çözümü (mağara, sığınak): herkes çözüme koşar.</summary>
    static IEnumerator Threat(TrailerDirector d, string word, float seconds)
    {
        d.AutopilotOn = true;
        yield return d.Wait(0.5f);
        d.StartRecording();
        yield return d.Wait(1f);
        d.Play(word, d.NearbyBot());
        yield return d.Wait(seconds);
    }

    /// <summary>Son iki oyuncu: sen ve bir rakip. Kelimelerinle rakip düşer, kazanma ekranı gelir.</summary>
    static IEnumerator Finale(TrailerDirector d)
    {
        // Hazırlık (kaydedilmez): en yakın bot dışında herkes elenir.
        PlayerState rival = d.NearbyBot();
        foreach (PlayerState player in d.Runner.Players)
            if (player.IsBot && player != rival) d.Eliminate(player);

        yield return d.Wait(3f); // Eleme animasyonları bitsin

        d.AutopilotOn = true;
        d.StartRecording();
        var words = new[] { "kurt", "kurt", "yildirim", "bomba" };
        float elapsed = 0f;
        float sinceWord = 2f;
        int next = 0;
        while (d.Runner.Turns.Phase != TurnPhase.MatchOver)
        {
            yield return null;
            elapsed += Time.deltaTime;
            sinceWord += Time.deltaTime;
            if (sinceWord >= 3f && next < words.Length)
            {
                sinceWord = 0f;
                d.Play(words[next++], d.Hero.State);
            }
            if (elapsed >= 14f) d.Eliminate(rival); // Kurgu süresi sınırlı: rakip hâlâ ayaktaysa düşer
        }
        yield return d.Wait(6f); // Kazanma ekranı
    }
}
#endif
