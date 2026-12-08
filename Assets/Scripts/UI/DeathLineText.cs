using System;

/// <summary>
/// Ölüm cümlesi ve ölüm bildirimi (kill feed) yazıları. Cümleler dil dosyasındadır (<c>death.&lt;tür&gt;.0..2</c>); burası nedene
/// göre anahtarı seçer ve adları yerleştirir: {0} kaynak oyuncu (yazan/atan/iten), {1} kelime. Türkçe ek sorunu olmasın diye
/// cümlelerde adlara ek gelmez ("Ahmet yazdı, Ejderha seni kızarttı"). Düz C# sınıfı, test edilebilir.
/// </summary>
public static class DeathLineText
{
    /// <summary>Her neden türü için dil dosyasındaki cümle sayısı.</summary>
    public const int Variants = 3;

    /// <summary>
    /// Nedenin cümle grubu: "self" (kendi kelimesiyle), "pushed_lava"/"pushed_chasm"/"pushed" (itildi), yoksa türün adı
    /// ("creature", "bullet", "lava"...). Kaynaklı tür ama kaynak bilinmiyorsa da aynı grup ({0} yerine "biri" yazılır).
    /// </summary>
    public static string Group(DamageCause cause, int victimId)
    {
        if (cause.Pushed)
        {
            if (DeathCauseRules.IsSelfInflicted(cause, victimId)) return KindName(cause.Kind);
            if (cause.Kind == DamageKind.Lava) return "pushed_lava";
            if (cause.Kind == DamageKind.Chasm) return "pushed_chasm";
            return "pushed";
        }
        if (DeathCauseRules.IsSelfInflicted(cause, victimId)) return "self";
        return KindName(cause.Kind);
    }

    /// <summary>Türün dil anahtarındaki adı.</summary>
    public static string KindName(DamageKind kind)
    {
        switch (kind)
        {
            case DamageKind.Creature: return "creature";
            case DamageKind.Bullet: return "bullet";
            case DamageKind.Shove: return "pushed";
            case DamageKind.Melee: return "melee";
            case DamageKind.Vehicle: return "vehicle";
            case DamageKind.Explosion: return "explosion";
            case DamageKind.Threat: return "threat";
            case DamageKind.Lava: return "lava";
            case DamageKind.Chasm: return "chasm";
            case DamageKind.Fire: return "fire";
            case DamageKind.Ground: return "ground";
            case DamageKind.Cactus: return "cactus";
            case DamageKind.RedLight: return "redlight";
            case DamageKind.Bleed: return "bleed";
            default: return "unknown";
        }
    }

    /// <summary>Seçilen cümlenin dil anahtarı. <paramref name="pick"/> herhangi bir sayı olabilir (rastgele; eksi de olur).</summary>
    public static string Key(DamageCause cause, int victimId, int pick)
    {
        int index = ((pick % Variants) + Variants) % Variants;
        return "death." + Group(cause, victimId) + "." + index;
    }

    /// <summary>
    /// Ölüm cümlesi. <paramref name="translate"/> anahtarın seçili dildeki metnini verir (oyunda <see cref="Loc.T"/>).
    /// Ad bilinmiyorsa "biri", kelime bilinmiyorsa "bir şey" yazılır. <paramref name="emphasize"/> adları süsler (kalın, renkli).
    /// </summary>
    public static string Sentence(DamageCause cause, int victimId, string sourceName, string wordName, int pick,
                                  Func<string, string> translate, Func<string, string> emphasize = null)
    {
        if (translate == null) throw new ArgumentNullException(nameof(translate));
        string source = string.IsNullOrWhiteSpace(sourceName) ? translate("death.someone") : sourceName;
        string word = string.IsNullOrWhiteSpace(wordName) ? translate("death.something") : wordName;
        if (emphasize != null) { source = emphasize(source); word = emphasize(word); }

        string template = translate(Key(cause, victimId, pick));
        try { return string.Format(template, source, word); }
        catch (FormatException) { return template; }
    }

    /// <summary>
    /// Ölüm bildirimi satırının ortası: silahın/yerin adı. Kelime varsa kelime, itildiyse ya da çevreyse yerin adı
    /// ("Lav", "Uçurum"...). Hiçbiri yoksa boş.
    /// </summary>
    public static string FeedMiddle(DamageCause cause, string wordName, Func<string, string> translate)
    {
        if (translate == null) throw new ArgumentNullException(nameof(translate));
        if (DeathCauseRules.IsEnvironmental(cause.Kind) || cause.Kind == DamageKind.RedLight || cause.Kind == DamageKind.Bleed)
        {
            if (cause.Kind == DamageKind.Threat && !string.IsNullOrWhiteSpace(wordName)) return wordName;
            return translate("death.place." + KindName(cause.Kind));
        }
        return string.IsNullOrWhiteSpace(wordName) ? string.Empty : wordName;
    }

    /// <summary>Ölüm bildiriminde gösterilecek kaynak oyuncu numarası: kendi kendine ölümde ve kaynaksızda yok (-1).</summary>
    public static int FeedSourceId(DamageCause cause, int victimId)
    {
        if (!cause.HasSource || cause.SourceId == victimId) return DamageCause.NoSource;
        return cause.SourceId;
    }
}
