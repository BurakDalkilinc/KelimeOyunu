/// <summary>Karakterin o anki bekleme hareketi (<see cref="IdleAnimator"/> seçer, pozu <see cref="CharacterPoses"/> çizer).</summary>
public enum IdleMove
{
    /// <summary>Yürüyor ya da başka bir şey yapıyor: bekleme hareketi yok.</summary>
    None,
    /// <summary>Duruyor: hafifçe nefes alır, kollar hafif sallanır.</summary>
    Breathe,
    /// <summary>Sıkıldı: etrafına bakınır.</summary>
    LookAround,
    /// <summary>Sıkıldı: esner, gerinir.</summary>
    Yawn,
    /// <summary>Sıkıldı: ayağıyla tempo tutar.</summary>
    TapFoot,
    /// <summary>Sıkıldı: kafasını kaşır.</summary>
    ScratchHead,
    /// <summary>Sıkıldı: ıslık çalar (başında nota).</summary>
    Whistle,
    /// <summary>Çok sıkıldı: oturup uyuklar (Zzz).</summary>
    Sleep,
    /// <summary>Uyurken kımıldadı ya da vuruldu: irkilip kalkar ("!").</summary>
    Startle,
    /// <summary>Büyük tehdit uyarısı: panikle sağa sola bakar.</summary>
    Panic,
    /// <summary>Kazandı: zafer dansı.</summary>
    Victory,
    /// <summary>Yazı sırası onda: kâğıda kalemle karalıyormuş gibi.</summary>
    Scribble,
}
