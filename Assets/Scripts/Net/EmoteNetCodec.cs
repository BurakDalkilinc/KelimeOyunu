/// <summary>
/// Ağda karakterin emote durumu tek bir tam sayıyla yayılır (host yazar, herkes okur): sıra numarası (her başlama/bitişte artar),
/// emote numarası (yoksa -1) ve "plak cızırtısıyla kesildi" bayrağı. Düz C#, test edilebilir.
/// </summary>
public static class EmoteNetCodec
{
    const int ScratchBit = 0x80;
    const int IndexMask = 0x7F;

    /// <summary>Hiç emote olmadı.</summary>
    public const int None = 0;

    public static int Encode(int sequence, int index, bool scratched)
    {
        int code = index >= 0 && index < IndexMask ? index + 1 : 0;
        if (scratched) code |= ScratchBit;
        return ((sequence & 0x7FFFFF) << 8) | code;
    }

    /// <summary>Yalnızca emote numarası (yoksa -1).</summary>
    public static int Decode(int token)
    {
        Decode(token, out _, out int index, out _);
        return index;
    }

    public static void Decode(int token, out int sequence, out int index, out bool scratched)
    {
        sequence = (token >> 8) & 0x7FFFFF;
        int code = token & 0xFF;
        scratched = (code & ScratchBit) != 0;
        index = (code & IndexMask) - 1;
    }
}
