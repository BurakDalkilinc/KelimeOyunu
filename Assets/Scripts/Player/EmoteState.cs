/// <summary>
/// Bir karakterin o anki emote'u (dans, el salla...). Kuralları <see cref="EmoteRules"/> uygular; tek kişilikte karakter, ağda host
/// işletir. Ağ istemcisi görüntü için <see cref="Show"/> ile kopyasını tutar. <see cref="Sequence"/> her başlama/bitişte artar
/// (görüntü yeni emote'u, ağ yayını değişikliği buradan anlar). Düz C#, test edilebilir.
/// </summary>
public class EmoteState
{
    /// <summary>Oynayan emote; yoksa null.</summary>
    public EmoteDefinition Current { get; private set; }

    /// <summary>Oynayan emote'un listedeki numarası; yoksa -1.</summary>
    public int Index { get; private set; } = -1;

    /// <summary>Emote başlayalı geçen süre (sn).</summary>
    public float Elapsed { get; private set; }

    /// <summary>Yeni emote için kalan bekleme (sn).</summary>
    public float CooldownLeft { get; private set; }

    /// <summary>Her başlama ve bitişte bir artar.</summary>
    public int Sequence { get; private set; }

    /// <summary>Son bitiş yumrukla kesilen bir dans mıydı (plak cızırtısı)?</summary>
    public bool LastStopScratched { get; private set; }

    public bool IsPlaying => Current != null;

    /// <summary>Şu an bu kimlikteki emote mu oynuyor?</summary>
    public bool IsPlayingId(string id) => Current != null && Current.id == id;

    /// <summary>
    /// Oyuncunun isteği: <paramref name="index"/> sıradaki emote'u başlatır (bekleme bitmişse). Oynayan süresiz emote tekrar
    /// istenirse biter. <paramref name="cooldown"/> başarılı istekten sonraki bekleme (sn).
    /// </summary>
    public EmoteRequestResult Request(int index, EmoteCatalog catalog, float cooldown)
    {
        EmoteDefinition wanted = catalog != null ? catalog.At(index) : null;
        if (wanted == null) return EmoteRequestResult.Rejected;

        if (EmoteRules.IsToggleOff(Current, wanted))
        {
            Stop();
            return EmoteRequestResult.Stopped;
        }
        if (!EmoteRules.CanStart(CooldownLeft)) return EmoteRequestResult.Rejected;

        Begin(wanted, index);
        CooldownLeft = cooldown < 0f ? 0f : cooldown;
        return EmoteRequestResult.Started;
    }

    /// <summary>Kural bakmadan gösterir (ağ istemcisi: host kabul etti). Null ise durdurur.</summary>
    public void Show(EmoteDefinition emote, int index, bool scratched = false)
    {
        if (emote == null) { Stop(scratched); return; }
        Begin(emote, index);
    }

    /// <summary>Zamanı ilerletir; süresi dolan emote biter.</summary>
    public void Tick(float dt)
    {
        if (dt < 0f) dt = 0f;
        if (CooldownLeft > 0f) CooldownLeft = System.Math.Max(0f, CooldownLeft - dt);
        if (Current == null) return;
        Elapsed += dt;
        if (EmoteRules.IsOver(Current, Elapsed)) Stop();
    }

    /// <summary>Karakter yürüyor: dans ve ölü taklidi dışındaki emote biter.</summary>
    public void OnMoved()
    {
        if (EmoteRules.EndsWhenMoving(Current)) Stop();
    }

    /// <summary>Silah ya da yumruk kullandı: emote biter.</summary>
    public void OnAction()
    {
        if (Current != null) Stop();
    }

    /// <summary>Yumruk/itiş yedi: emote biter. Dans kesildiyse true (plak cızırtısı).</summary>
    public bool OnHit()
    {
        if (Current == null) return false;
        bool scratch = EmoteRules.ScratchesOnHit(Current);
        Stop(scratch);
        return scratch;
    }

    /// <summary>Emote'u bitirir (oynamıyorsa bir şey yapmaz).</summary>
    public void Stop(bool scratched = false)
    {
        if (Current == null) return;
        Current = null;
        Index = -1;
        Elapsed = 0f;
        LastStopScratched = scratched;
        Sequence++;
    }

    /// <summary>Yeni maç: emote ve bekleme silinir.</summary>
    public void Reset()
    {
        Stop();
        CooldownLeft = 0f;
    }

    void Begin(EmoteDefinition emote, int index)
    {
        Current = emote;
        Index = index;
        Elapsed = 0f;
        LastStopScratched = false;
        Sequence++;
    }
}
