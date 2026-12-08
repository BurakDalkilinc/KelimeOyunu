using System;

/// <summary>
/// Resources/Data/lights.json dosyasının biçimi: etiket → ışık, olay → ışık, harita ve tehdit teması → ortam havası.
/// Kurallar sırayla denenir: yaratığın taşıdığı etiketlerden listede ilk eşleşenin ışığı yanar.
/// </summary>
[Serializable]
public class LightFile
{
    public int version;
    public LightDefinition[] tags;
    public LightDefinition[] events;
    public AmbientDefinition[] maps;
    public AmbientDefinition[] threats;
}
