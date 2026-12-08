using System;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Işık eşlemesi (düz C#, test edilebilir): etiketten yaratık ışığı, olaydan anlık ışık, harita/tehdit temasından ortam havası,
/// ışığın o anki parlaklığı (nabız, titreme, flaş sönmesi, yalnızca karanlıkta) ve sınırlı ışık bütçesinde hangi kaynakların yanacağı.
/// Veriler Resources/Data/lights.json'dadır; kelimeye özel kod yoktur.
/// </summary>
public sealed class LightRules
{
    readonly List<LightDefinition> tagRules = new List<LightDefinition>();
    readonly Dictionary<string, LightDefinition> events = new Dictionary<string, LightDefinition>(StringComparer.Ordinal);
    readonly Dictionary<string, AmbientDefinition> maps = new Dictionary<string, AmbientDefinition>(StringComparer.OrdinalIgnoreCase);
    readonly Dictionary<string, AmbientDefinition> threats = new Dictionary<string, AmbientDefinition>(StringComparer.Ordinal);

    public LightRules(LightFile file)
    {
        if (file == null) return;
        if (file.tags != null)
            foreach (LightDefinition rule in file.tags)
                if (rule != null && !string.IsNullOrEmpty(rule.id)) tagRules.Add(rule);
        if (file.events != null)
            foreach (LightDefinition rule in file.events)
                if (rule != null && !string.IsNullOrEmpty(rule.id)) events[rule.id] = rule;
        if (file.maps != null)
            foreach (AmbientDefinition each in file.maps)
                if (each != null && !string.IsNullOrEmpty(each.id)) maps[each.id] = each;
        if (file.threats != null)
            foreach (AmbientDefinition each in file.threats)
                if (each != null && !string.IsNullOrEmpty(each.id)) threats[each.id] = each;
    }

    /// <summary>JSON metninden kurar; boş ya da bozuk metinde hiç ışık yoktur (eski görünüm).</summary>
    public static LightRules FromJson(string json)
    {
        if (string.IsNullOrWhiteSpace(json)) return new LightRules(null);
        try { return new LightRules(JsonUtility.FromJson<LightFile>(json)); }
        catch (Exception) { return new LightRules(null); }
    }

    /// <summary>Resources'tan yükler (ör. "Data/lights"); dosya yoksa ışıksız.</summary>
    public static LightRules LoadFromResources(string path)
    {
        TextAsset asset = string.IsNullOrEmpty(path) ? null : Resources.Load<TextAsset>(path);
        return FromJson(asset != null ? asset.text : null);
    }

    /// <summary>Etiket kuralı sayısı (test ve hata ayıklama için).</summary>
    public int TagRuleCount => tagRules.Count;

    /// <summary>Etiketlerden ışık: listede sırayla ilk eşleşen kural; hiçbiri yoksa null (yaratık ışık yaymaz).</summary>
    public LightDefinition ForTags(IReadOnlyList<string> tags)
    {
        if (tags == null || tags.Count == 0) return null;
        foreach (LightDefinition rule in tagRules)
            for (int i = 0; i < tags.Count; i++)
                if (string.Equals(tags[i], rule.id, StringComparison.Ordinal)) return rule;
        return null;
    }

    /// <summary>Kelimenin ışığı (etiketlerinden); bilinmeyen kelime ya da ışıksız etiketler için null.</summary>
    public LightDefinition ForWord(WordEntry word) => word != null ? ForTags(word.tags) : null;

    /// <summary>Olay ışığı ("explosion", "muzzle", "lava_tile"...); tanımsızsa null.</summary>
    public LightDefinition Event(string id) => !string.IsNullOrEmpty(id) && events.TryGetValue(id, out LightDefinition rule) ? rule : null;

    /// <summary>Haritanın havası (tema kimliği); tanımsızsa null.</summary>
    public AmbientDefinition MapAmbient(string mapId) => !string.IsNullOrEmpty(mapId) && maps.TryGetValue(mapId.Trim(), out AmbientDefinition a) ? a : null;

    /// <summary>Tehdit temasının havası (words.json "fx"); tanımsızsa null.</summary>
    public AmbientDefinition ThreatAmbient(string fx) => !string.IsNullOrEmpty(fx) && threats.TryGetValue(fx, out AmbientDefinition a) ? a : null;

    /// <summary>
    /// Şu anki hava: haritanın havasından tehdidin havasına <paramref name="threatWeight"/> (0..1) kadar geçilir. Okunabilirlik için
    /// global ışık hiçbir zaman <paramref name="minIntensity"/>'nin altına inmez (gece bile oyuncular ve uyarılar görünür).
    /// </summary>
    public AmbientState Ambient(string mapId, string threatFx, float threatWeight, float minIntensity)
    {
        AmbientDefinition mapDefinition = MapAmbient(mapId);
        AmbientState state = mapDefinition != null ? AmbientState.From(mapDefinition) : AmbientState.Neutral;
        AmbientDefinition threat = ThreatAmbient(threatFx);
        if (threat != null && threatWeight > 0f) state = AmbientState.Lerp(state, AmbientState.From(threat), threatWeight);
        state.Intensity = Mathf.Max(Mathf.Max(0f, minIntensity), state.Intensity);
        return state;
    }

    /// <summary>
    /// Ortamın ne kadar karanlık olduğu (0 gündüz, 1 tam gece): global ışık <paramref name="dimFrom"/>'dan
    /// <paramref name="darkAt"/>'e indikçe artar. "Yalnızca karanlıkta" ışıklar bununla çarpılır.
    /// </summary>
    public static float Darkness(float globalIntensity, float dimFrom, float darkAt)
    {
        if (dimFrom <= darkAt) return globalIntensity <= darkAt ? 1f : 0f;
        return Mathf.Clamp01((dimFrom - globalIntensity) / (dimFrom - darkAt));
    }

    /// <summary>
    /// Işığın bu anki parlaklığı: tanımdaki parlaklık × nabız × titreme × flaş sönmesi × (yalnızca karanlıktaysa) karanlık.
    /// <paramref name="age"/> flaşın yaşı (sn), <paramref name="seed"/> her kaynağa ayrı titreme deseni verir.
    /// </summary>
    public static float Brightness(LightDefinition light, float time, float age, float seed, float darkness)
    {
        if (light == null) return 0f;
        float value = Mathf.Max(0f, light.intensity);
        if (light.pulse > 0f) value *= 0.8f + 0.2f * Mathf.Sin((time + seed) * light.pulse * Mathf.PI * 2f);
        if (light.flicker > 0f)
        {
            float noise = Mathf.PerlinNoise(seed * 13.1f, time * 9f); // 0..1
            value *= 1f - Mathf.Clamp01(light.flicker) * noise;
        }
        if (light.seconds > 0f)
        {
            float left = 1f - Mathf.Clamp01(age / light.seconds);
            value *= left * left; // Flaş hızla söner
        }
        if (light.onlyInDark) value *= Mathf.Clamp01(darkness);
        return value;
    }

    /// <summary>Flaş süresi doldu mu (kaynak kaldırılabilir)? Flaş olmayan ışık hiç dolmaz.</summary>
    public static bool Expired(LightDefinition light, float age) => light != null && light.seconds > 0f && age >= light.seconds;

    /// <summary>
    /// Sınırlı ışık bütçesi: <paramref name="positions"/> arasından en çok <paramref name="max"/> kaynağı seçer. Sönük (parlaklık 0)
    /// ve <paramref name="center"/>'a <paramref name="maxDistance"/>'tan uzak kaynaklar atlanır; kalanlar yakınlık / parlaklık
    /// oranına göre (yakın ve parlak önce) seçilir. Seçilenlerin sırası <paramref name="result"/>'a yazılır.
    /// </summary>
    public static void Select(IReadOnlyList<Vector2> positions, IReadOnlyList<float> brightness, Vector2 center, float maxDistance,
                              int max, List<int> result)
    {
        result.Clear();
        if (positions == null || brightness == null || max <= 0) return;

        int count = Mathf.Min(positions.Count, brightness.Count);
        float maxSqr = maxDistance * maxDistance;
        var scores = new List<KeyValuePair<float, int>>(count);
        for (int i = 0; i < count; i++)
        {
            float b = brightness[i];
            if (b <= 0.001f) continue;
            float sqr = (positions[i] - center).sqrMagnitude;
            if (sqr > maxSqr) continue;
            scores.Add(new KeyValuePair<float, int>(Mathf.Sqrt(sqr) / Mathf.Max(0.1f, b), i));
        }
        scores.Sort((a, b) => a.Key != b.Key ? a.Key.CompareTo(b.Key) : a.Value.CompareTo(b.Value));
        for (int i = 0; i < scores.Count && result.Count < max; i++) result.Add(scores[i].Value);
    }

    /// <summary>"#RRGGBB" ya da "#RRGGBBAA" metnini renge çevirir; olmazsa <paramref name="fallback"/>.</summary>
    public static Color ParseColor(string text, Color fallback)
    {
        if (string.IsNullOrWhiteSpace(text)) return fallback;
        string value = text.Trim();
        if (!value.StartsWith("#")) value = "#" + value;
        return ColorUtility.TryParseHtmlString(value, out Color color) ? color : fallback;
    }
}
