using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Oyuncunun silah envanteri: <see cref="SlotCount"/> yuva, biri elde. Silahlar süreyle yok olmaz; menzilli silahın şarjörü ve yedeği
/// vardır: şarjör bitince (ya da R ile) yedekten doldurulur, yedek de bitince silah boş kalır ama envanterde durur (mermi kutusuyla
/// dolar) ve el kullanılabilir başka bir silaha geçer. Yeni silah boş yuvaya girip ele alınır; aynı silah zaten varsa mermisi yedeğe
/// eklenir; yuvalar doluysa eldekinin yerine geçer (eski silah yere düşer, bkz. <see cref="TakeLost"/>). Kutu silahı yedeksizdir, mermisi
/// ya da tehdidi bitince kaybolur. Boş yuva da seçilebilir: boş yuva eldeyken el yumruktur (sol tık yumruk atar, bkz. <see cref="IsFistInHand"/>).
/// Düz C# sınıfı, test edilebilir; kurallar host'ta işler.
/// </summary>
public class WeaponInventory
{
    public const int SlotCount = 3;

    readonly WeaponSlot[] slots = new WeaponSlot[SlotCount];
    readonly List<WeaponSlot> lost = new List<WeaponSlot>();
    float shotWait;
    float reloadLeft;
    float reloadTotal;

    /// <summary>Eldeki yuvanın sırası (0..2).</summary>
    public int ActiveIndex { get; private set; }

    /// <summary>Eldeki silah (yuva boşsa null).</summary>
    public WeaponSlot Active => slots[ActiveIndex];

    public WeaponSlot this[int index] => index >= 0 && index < SlotCount ? slots[index] : null;

    /// <summary>Envanterdeki silah sayısı.</summary>
    public int Count
    {
        get
        {
            int n = 0;
            foreach (WeaponSlot slot in slots) if (slot != null) n++;
            return n;
        }
    }

    /// <summary>Şu an dolduruluyor mu?</summary>
    public bool IsReloading => reloadLeft > 0f;

    /// <summary>Doldurmanın ilerleyişi (0..1); doldurmuyorsa 0.</summary>
    public float ReloadProgress => reloadTotal > 0f && reloadLeft > 0f ? 1f - reloadLeft / reloadTotal : 0f;

    /// <summary>Elde silah yok mu (boş yuva seçili): el yumruktur.</summary>
    public bool IsFistInHand => Active == null;

    /// <summary>Eldeki silah kullanılabilir mi (yakın dövüş ya da mermisi var)?</summary>
    public bool ActiveUsable => Active != null && Active.IsUsable;

    /// <summary>Bu silah alınabilir mi? (Boş yuva var ya da aynı normal silah envanterde: mermisi eklenir.)</summary>
    public bool CanAccept(WordEntry word, object crate = null)
    {
        if (word == null) return false;
        if (crate == null && FindSame(word) >= 0) return true;
        return FirstEmpty() >= 0;
    }

    /// <summary>
    /// Silah ekler. Aynı normal silah varsa mermisi yedeğe eklenir (yakın dövüşte bir şey olmaz). Boş yuva varsa (önce eldeki boş yuva)
    /// oraya girer ve ele alınır.
    /// Yuvalar doluysa <paramref name="replaceIfFull"/> true ise eldekinin yerine geçer (eskisi <see cref="TakeLost"/>'a), değilse false.
    /// </summary>
    public bool Add(WeaponSlot weapon, bool replaceIfFull)
    {
        if (weapon == null || weapon.Word == null) return false;

        if (weapon.Crate == null)
        {
            int same = FindSame(weapon.Word);
            if (same >= 0)
            {
                WeaponSlot slot = slots[same];
                if (!slot.IsMelee) slot.Reserve = Mathf.Min(slot.ReserveCap, slot.Reserve + weapon.TotalAmmo);
                if (!ActiveUsable) Select(same);
                return true;
            }
        }

        int index = slots[ActiveIndex] == null ? ActiveIndex : FirstEmpty(); // Yumruk eldeyse silah o yuvaya
        if (index < 0)
        {
            if (!replaceIfFull) return false;
            index = ActiveIndex;
            Lose(slots[index]);
        }

        slots[index] = weapon;
        ActiveIndex = index;
        CancelReload();
        shotWait = 0f;
        return true;
    }

    /// <summary>Yuvayı ele alır (boş yuva = yumruk). Doldurma iptal olur.</summary>
    public bool Select(int index)
    {
        if (index < 0 || index >= SlotCount || index == ActiveIndex) return false;
        ActiveIndex = index;
        CancelReload();
        return true;
    }

    /// <summary>
    /// Sıradaki (ya da önceki) yuvaya geçer (fare tekerleği). Dolu yuvalar ve bir kez yumruk (boş yuva) dolaşılır: art arda iki boş
    /// yuvadan yalnızca ilki durak olur. Hiç silah yoksa bir şey olmaz.
    /// </summary>
    public bool Cycle(int direction)
    {
        if (Count == 0) return false;
        int step = direction >= 0 ? 1 : -1;
        for (int k = 1; k < SlotCount; k++)
        {
            int index = ((ActiveIndex + step * k) % SlotCount + SlotCount) % SlotCount;
            if (slots[index] != null) return Select(index);
            if (slots[ActiveIndex] != null) return Select(index); // Silahtan yumruğa
        }
        return false;
    }

    /// <summary>Eldeki silahı doldurmaya başlar (R). Şarjör doluysa, yedek yoksa ya da zaten dolduruyorsa false.</summary>
    public bool StartReload()
    {
        WeaponSlot slot = Active;
        if (slot == null || !slot.CanReload || IsReloading) return false;
        reloadTotal = Mathf.Max(0.05f, slot.ReloadSeconds);
        reloadLeft = reloadTotal;
        return true;
    }

    /// <summary>
    /// Bir atış harcar: eldeki silah yoksa, atış arası dolmadıysa, dolduruyorsa ya da şarjör boşsa false (şarjör boşsa doldurmaya
    /// başlar). Yakın dövüş mermi harcamaz. Şarjör biterse kendiliğinden doldurur; hiç mermi kalmazsa başka kullanılabilir silaha geçer,
    /// kutu silahı kaybolur.
    /// </summary>
    public bool TryUseShot(float shotInterval, out WordEntry weapon)
    {
        weapon = null;
        WeaponSlot slot = Active;
        if (slot == null || shotWait > 0f || IsReloading) return false;

        if (!slot.IsMelee)
        {
            if (slot.Magazine <= 0)
            {
                StartReload();
                return false;
            }
            slot.Magazine--;
        }

        weapon = slot.Word;
        shotWait = Mathf.Max(0f, shotInterval);

        if (!slot.IsMelee && slot.Magazine <= 0)
        {
            if (slot.Reserve > 0) StartReload();
            else if (slot.IsCrate) Remove(ActiveIndex);
            else SwitchToUsable();
        }
        return true;
    }

    /// <summary>Zaman ilerler: atış arası ve doldurma dolar, kutu silahının süresi biterse kaybolur.</summary>
    public void Tick(float dt)
    {
        dt = Mathf.Max(0f, dt);
        if (shotWait > 0f) shotWait = Mathf.Max(0f, shotWait - dt);

        if (reloadLeft > 0f)
        {
            reloadLeft -= dt;
            if (reloadLeft <= 0f) FinishReload();
        }

        for (int i = 0; i < SlotCount; i++)
        {
            WeaponSlot slot = slots[i];
            if (slot == null || !slot.IsCrate) continue;
            slot.CrateTimeLeft -= dt;
            if (slot.CrateTimeLeft <= 0f) Remove(i);
        }
    }

    /// <summary>Mermi kutusu: <paramref name="magazines"/> şarjörlük mermiyi eldeki (olmazsa ilk uygun) menzilli silahın yedeğine ekler.</summary>
    public bool AddAmmo(int magazines)
    {
        WeaponSlot target = Active != null && Active.CanTakeAmmo ? Active : null;
        if (target == null)
            foreach (WeaponSlot slot in slots)
                if (slot != null && slot.CanTakeAmmo) { target = slot; break; }
        if (target == null || magazines <= 0) return false;

        target.Reserve = Mathf.Min(target.ReserveCap, target.Reserve + magazines * Mathf.Max(1, target.MagazineSize));
        if (!ActiveUsable) SwitchToUsable();
        if (Active == target && target.Magazine <= 0) StartReload();
        return true;
    }

    /// <summary>Mermi kutusundan mermi alacak bir silah var mı?</summary>
    public bool CanTakeAmmo
    {
        get
        {
            foreach (WeaponSlot slot in slots) if (slot != null && slot.CanTakeAmmo) return true;
            return false;
        }
    }

    /// <summary>Eldeki silahı envanterden çıkarır (martı kaptı). Yoksa null.</summary>
    public WeaponSlot TakeActive()
    {
        WeaponSlot slot = Active;
        if (slot == null) return null;
        Remove(ActiveIndex);
        return slot;
    }

    /// <summary>Bu tehdidin kutusundan çıkan silahları kaldırır (tehdit bitti). Kaldırılan sayısı.</summary>
    public int RemoveCrate(object crate)
    {
        if (crate == null) return 0;
        int removed = 0;
        for (int i = 0; i < SlotCount; i++)
            if (slots[i] != null && slots[i].Crate == crate) { Remove(i); removed++; }
        return removed;
    }

    /// <summary>Envanteri boşaltır (elendi): normal silahlar yere düşmek üzere <see cref="TakeLost"/>'a geçer, kutu silahları kaybolur.</summary>
    public void LoseAll()
    {
        for (int i = 0; i < SlotCount; i++)
        {
            if (slots[i] != null) Lose(slots[i]);
            slots[i] = null;
        }
        ActiveIndex = 0;
        CancelReload();
        shotWait = 0f;
    }

    /// <summary>Elden çıkıp yere düşmesi gereken silahları verir ve listeyi boşaltır (maç onları ölüm/değiş yerine bırakır).</summary>
    public List<WeaponSlot> TakeLost()
    {
        if (lost.Count == 0) return null;
        var taken = new List<WeaponSlot>(lost);
        lost.Clear();
        return taken;
    }

    /// <summary>Yere düşmeyi bekleyen silah var mı?</summary>
    public bool HasLost => lost.Count > 0;

    void Lose(WeaponSlot slot)
    {
        if (slot != null && !slot.IsCrate) lost.Add(slot);
    }

    void Remove(int index)
    {
        slots[index] = null;
        if (index == ActiveIndex)
        {
            CancelReload();
            SwitchToUsable();
        }
    }

    /// <summary>El kullanılamıyorsa kullanılabilir bir yuvaya (yoksa herhangi bir dolu yuvaya) geçer.</summary>
    void SwitchToUsable()
    {
        if (ActiveUsable) return;
        for (int i = 0; i < SlotCount; i++)
            if (slots[i] != null && slots[i].IsUsable) { ActiveIndex = i; CancelReload(); return; }
        for (int i = 0; i < SlotCount; i++)
            if (slots[i] != null) { ActiveIndex = i; return; }
    }

    void FinishReload()
    {
        reloadLeft = 0f;
        reloadTotal = 0f;
        WeaponSlot slot = Active;
        if (slot == null || slot.IsMelee) return;
        int moved = Mathf.Min(slot.MagazineSize - slot.Magazine, slot.Reserve);
        if (moved <= 0) return;
        slot.Magazine += moved;
        slot.Reserve -= moved;
    }

    void CancelReload()
    {
        reloadLeft = 0f;
        reloadTotal = 0f;
    }

    int FirstEmpty()
    {
        for (int i = 0; i < SlotCount; i++) if (slots[i] == null) return i;
        return -1;
    }

    int FindSame(WordEntry word)
    {
        for (int i = 0; i < SlotCount; i++)
            if (slots[i] != null && slots[i].Crate == null && slots[i].Word != null && slots[i].Word.id == word.id) return i;
        return -1;
    }
}
