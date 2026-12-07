/// <summary>Bekleme animasyonunun her karede bildiği durum (sahibi doldurur; <see cref="IdleAnimator.Tick"/>).</summary>
public struct IdleInput
{
    /// <summary>Yürüyor ya da itiliyor.</summary>
    public bool Moving;

    /// <summary>Emote, araç, düşme gibi başka bir şey oynuyor: bekleme hareketi yapılmaz (süre de sayılmaz).</summary>
    public bool Busy;

    /// <summary>Yazı sırası onda.</summary>
    public bool Typing;

    /// <summary>Büyük tehdit uyarısı sürüyor.</summary>
    public bool Panic;

    /// <summary>Maçı kazandı.</summary>
    public bool Won;
}
