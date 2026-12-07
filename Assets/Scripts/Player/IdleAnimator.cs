/// <summary>
/// Bekleme animasyonunun beyni (yalnızca görüntü): karakter ne kadar süredir hareketsiz, hangi bekleme hareketini yapsın?
/// Durunca nefes alır; <c>boredSeconds</c> hareketsiz kalınca ara ara rastgele bir sıkılma hareketi (bakınma, esneme, tempo,
/// kaşınma, ıslık) yapar; <c>sleepSeconds</c> sonra uyuklar. Uyurken kımıldar ya da vurulursa irkilir. Kazanınca zafer dansı,
/// büyük tehditte panik, yazarken karalama. Rastgelelik oyuncu kimliğinden tohumlanır: her istemcide aynı karakter aynı
/// hareketi seçer ama karakterler birbirinden farklı zamanda oynar. Düz C#, test edilebilir.
/// </summary>
public class IdleAnimator
{
    static readonly IdleMove[] Fidgets = { IdleMove.LookAround, IdleMove.Yawn, IdleMove.TapFoot, IdleMove.ScratchHead, IdleMove.Whistle };

    readonly System.Random random;
    float boredSeconds = 3f;
    float sleepSeconds = 10f;
    float fidgetSeconds = 1.6f;
    float gapMin = 1.5f;
    float gapMax = 4f;
    float startleSeconds = 0.6f;

    float still;
    float nextFidgetAt;
    float fidgetLeft;
    float startleLeft;
    IdleMove fidget = IdleMove.None;
    IdleMove previousFidget = IdleMove.None;

    public IdleAnimator(int seed)
    {
        random = new System.Random(unchecked(seed * 7919 + 17));
        ScheduleFirstFidget();
    }

    /// <summary>Süreleri değiştirir (ayar dosyasından; oyun açıkken değişebilir).</summary>
    public void Configure(float bored, float sleep, float fidgetDuration, float gapMinimum, float gapMaximum, float startle)
    {
        boredSeconds = System.Math.Max(0f, bored);
        sleepSeconds = System.Math.Max(boredSeconds, sleep);
        fidgetSeconds = System.Math.Max(0.1f, fidgetDuration);
        gapMin = System.Math.Max(0f, gapMinimum);
        gapMax = System.Math.Max(gapMin, gapMaximum);
        startleSeconds = System.Math.Max(0f, startle);
    }

    /// <summary>Şu anki hareket.</summary>
    public IdleMove Current { get; private set; } = IdleMove.Breathe;

    /// <summary>Şu anki hareket başlayalı geçen süre (sn); poz bunu kullanır.</summary>
    public float MoveTime { get; private set; }

    /// <summary>Hareketsiz geçen süre (sn).</summary>
    public float StillSeconds => still;

    /// <summary>Vuruldu: uyuyorsa irkilir, hareketsizlik sıfırlanır.</summary>
    public void Hurt()
    {
        if (Current == IdleMove.Sleep) startleLeft = startleSeconds;
        ResetStill();
    }

    /// <summary>Zamanı ilerletir ve hareketi seçer.</summary>
    public IdleMove Tick(float dt, IdleInput input)
    {
        if (dt < 0f) dt = 0f;
        IdleMove next = Choose(dt, input);
        if (next != Current)
        {
            Current = next;
            MoveTime = 0f;
        }
        else
        {
            MoveTime += dt;
        }
        return Current;
    }

    IdleMove Choose(float dt, IdleInput input)
    {
        if (input.Won) { ResetStill(); return IdleMove.Victory; }

        if (input.Moving || input.Busy || input.Typing)
        {
            if (Current == IdleMove.Sleep) startleLeft = startleSeconds; // Uyurken kımıldadı: irkilir
            ResetStill();
        }

        if (startleLeft > 0f)
        {
            startleLeft -= dt;
            return IdleMove.Startle;
        }
        if (input.Busy) return IdleMove.None;
        if (input.Typing) return IdleMove.Scribble;
        if (input.Moving) return IdleMove.None;
        if (input.Panic) { ResetStill(); return IdleMove.Panic; }

        still += dt;
        if (still >= sleepSeconds) return IdleMove.Sleep;
        if (still < boredSeconds) return IdleMove.Breathe;

        if (fidgetLeft > 0f)
        {
            fidgetLeft -= dt;
            if (fidgetLeft > 0f) return fidget;
            nextFidgetAt = still + Range(gapMin, gapMax); // Bitti: bir süre sadece nefes
        }
        if (still >= nextFidgetAt)
        {
            fidget = PickFidget();
            fidgetLeft = fidgetSeconds;
            return fidget;
        }
        return IdleMove.Breathe;
    }

    void ResetStill()
    {
        still = 0f;
        fidgetLeft = 0f;
        ScheduleFirstFidget();
    }

    /// <summary>İlk sıkılma hareketi <c>boredSeconds</c>'tan biraz sonra, karaktere göre değişen bir anda (senkron olmasın).</summary>
    void ScheduleFirstFidget() => nextFidgetAt = boredSeconds + Range(0f, gapMin);

    IdleMove PickFidget()
    {
        IdleMove pick = Fidgets[random.Next(Fidgets.Length)];
        if (pick == previousFidget) pick = Fidgets[(System.Array.IndexOf(Fidgets, pick) + 1 + random.Next(Fidgets.Length - 1)) % Fidgets.Length];
        previousFidget = pick;
        return pick;
    }

    float Range(float min, float max) => min + (float)random.NextDouble() * (max - min);
}
