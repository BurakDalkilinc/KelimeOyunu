using System;

/// <summary>
/// Bir hasarın (ve ölümün) nedeni: tür, kelime ve kelimeyi yazan/silahı kullanan/iten oyuncu. Host'ta hesaplanır,
/// ağda <see cref="PackKind"/> (1 bayt) + kelime kimliği + oyuncu numarası olarak gider; istemci yalnızca gösterir.
/// Düz C# değeri; <see cref="Unknown"/> "neden bilinmiyor" demektir.
/// </summary>
public readonly struct DamageCause : IEquatable<DamageCause>
{
    /// <summary>Kaynak oyuncu yoksa (arazi, bilinmeyen) <see cref="SourceId"/> değeri.</summary>
    public const int NoSource = -1;

    const byte PushedBit = 0x80;

    public static readonly DamageCause Unknown = new DamageCause(DamageKind.Unknown);

    /// <summary>Hasarın türü (lav, yaratık, mermi...).</summary>
    public DamageKind Kind { get; }

    /// <summary>Hasarı veren kelimenin kimliği (ejderha, tüfek...); yoksa null.</summary>
    public string WordId { get; }

    /// <summary>Kelimeyi yazan, silahı kullanan ya da iten oyuncu; yoksa <see cref="NoSource"/>.</summary>
    public int SourceId { get; }

    /// <summary>
    /// İtilerek mi öldü? true ise <see cref="SourceId"/> iten oyuncudur, <see cref="Kind"/> düştüğü yer (lav, uçurum, tehdit),
    /// <see cref="WordId"/> iten kelime (boks eldiveni gibi; düz yumrukta null).
    /// </summary>
    public bool Pushed { get; }

    public bool HasSource => SourceId >= 0;
    public bool HasWord => !string.IsNullOrEmpty(WordId);
    public bool IsUnknown => Kind == DamageKind.Unknown && !HasSource && !HasWord;

    public DamageCause(DamageKind kind, string wordId = null, int sourceId = NoSource, bool pushed = false)
    {
        Kind = kind;
        WordId = string.IsNullOrEmpty(wordId) ? null : wordId;
        SourceId = sourceId < 0 ? NoSource : sourceId;
        Pushed = pushed;
    }

    /// <summary>Tür ve itilme bilgisini tek bayta sığdırır (ağ için): alt 7 bit tür, üst bit itilme.</summary>
    public byte PackKind() => (byte)(((byte)Kind & 0x7F) | (Pushed ? PushedBit : 0));

    /// <summary>Ağdan gelen bilgiden nedeni kurar. Bilinmeyen tür <see cref="DamageKind.Unknown"/> olur.</summary>
    public static DamageCause Unpack(byte packedKind, string wordId, int sourceId)
    {
        byte raw = (byte)(packedKind & 0x7F);
        DamageKind kind = Enum.IsDefined(typeof(DamageKind), raw) ? (DamageKind)raw : DamageKind.Unknown;
        return new DamageCause(kind, wordId, sourceId, (packedKind & PushedBit) != 0);
    }

    public bool Equals(DamageCause other) =>
        Kind == other.Kind && WordId == other.WordId && SourceId == other.SourceId && Pushed == other.Pushed;

    public override bool Equals(object obj) => obj is DamageCause other && Equals(other);

    public override int GetHashCode()
    {
        unchecked
        {
            int hash = (int)Kind;
            hash = hash * 31 + (WordId != null ? WordId.GetHashCode() : 0);
            hash = hash * 31 + SourceId;
            return hash * 31 + (Pushed ? 1 : 0);
        }
    }

    public override string ToString() => $"{Kind} word={WordId ?? "-"} source={SourceId}{(Pushed ? " (itildi)" : "")}";
}
