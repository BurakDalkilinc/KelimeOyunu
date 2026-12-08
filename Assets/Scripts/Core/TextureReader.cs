using UnityEngine;

/// <summary>
/// Bir dokunun piksellerini okur. Doku okunabilir değilse (içe aktarmada "Read/Write" kapalı; piksel sanat dokuları böyle) ekran
/// kartında geçici bir hedefe kopyalayıp oradan okur. Normal map üretimi için; her doku bir kez okunur.
/// </summary>
public static class TextureReader
{
    /// <summary>Pikseller (alttan üste, satır satır); okunamazsa null.</summary>
    public static Color32[] Read(Texture2D texture)
    {
        if (texture == null) return null;
        if (texture.isReadable)
        {
            try { return texture.GetPixels32(); }
            catch (UnityException) { /* aşağıdaki yola düş */ }
        }

        RenderTexture previous = RenderTexture.active;
        RenderTexture temporary = RenderTexture.GetTemporary(texture.width, texture.height, 0, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB);
        try
        {
            Graphics.Blit(texture, temporary);
            RenderTexture.active = temporary;
            var copy = new Texture2D(texture.width, texture.height, TextureFormat.RGBA32, false);
            copy.ReadPixels(new Rect(0, 0, texture.width, texture.height), 0, 0);
            copy.Apply(false);
            Color32[] pixels = copy.GetPixels32();
            if (Application.isPlaying) Object.Destroy(copy);
            else Object.DestroyImmediate(copy);
            return pixels;
        }
        catch (System.Exception exception)
        {
            Debug.LogWarning("Doku okunamadı (normal map üretilmedi): " + exception.Message);
            return null;
        }
        finally
        {
            RenderTexture.active = previous;
            RenderTexture.ReleaseTemporary(temporary);
        }
    }
}
