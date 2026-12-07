using System;

/// <summary>emotes.json dosyasının kökü (JsonUtility ile okunur).</summary>
[Serializable]
public class EmoteFile
{
    public int version;
    public EmoteDefinition[] emotes;
}
