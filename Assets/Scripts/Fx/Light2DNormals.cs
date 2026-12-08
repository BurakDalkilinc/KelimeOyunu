using System.Reflection;
using UnityEngine;
using UnityEngine.Rendering.Universal;

/// <summary>
/// 2D ışığın normal map kullanıp kullanmayacağını ve ışığın yerden yüksekliğini ayarlar. URP bu iki ayarı kodla değiştirmeye
/// açmadığı için (yalnızca Inspector'da) ışığın kendi kayıtlı alanlarına yazılır. Alan bulunamazsa (URP sürümü değişti) hiçbir şey
/// yapmaz: ışık normal map'siz yanmaya devam eder.
/// </summary>
public static class Light2DNormals
{
    const BindingFlags Flags = BindingFlags.Instance | BindingFlags.NonPublic;

    static readonly FieldInfo QualityField = typeof(Light2D).GetField("m_NormalMapQuality", Flags);
    static readonly FieldInfo DistanceField = typeof(Light2D).GetField("m_NormalMapDistance", Flags);

    /// <summary>Bu URP sürümünde ayarlanabiliyor mu?</summary>
    public static bool Supported => QualityField != null && DistanceField != null;

    /// <summary>
    /// Normal map'i açar/kapatır; açıkken <paramref name="height"/> ışığın yüzeyden yüksekliğidir (küçük = yan yüzler daha keskin aydınlanır).
    /// </summary>
    public static void Apply(Light2D light, bool enabled, float height)
    {
        if (light == null || !Supported) return;
        Light2D.NormalMapQuality wanted = enabled ? Light2D.NormalMapQuality.Accurate : Light2D.NormalMapQuality.Disabled;
        if (light.normalMapQuality != wanted) QualityField.SetValue(light, wanted);
        float distance = Mathf.Max(0.01f, height);
        if (enabled && !Mathf.Approximately(light.normalMapDistance, distance)) DistanceField.SetValue(light, distance);
    }
}
