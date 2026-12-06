/// <summary>Silah envanterinde oyuncunun istediği iş (tuşlardan okunur, ağda host'a bir bayt olarak gider).</summary>
public enum InventoryAction : byte
{
    None = 0,
    /// <summary>1. yuvayı ele al (1 tuşu).</summary>
    Slot1 = 1,
    /// <summary>2. yuvayı ele al (2 tuşu).</summary>
    Slot2 = 2,
    /// <summary>3. yuvayı ele al (3 tuşu).</summary>
    Slot3 = 3,
    /// <summary>Sıradaki dolu yuva (fare tekerleği aşağı).</summary>
    Next = 4,
    /// <summary>Önceki dolu yuva (fare tekerleği yukarı).</summary>
    Previous = 5,
    /// <summary>Eldeki silahı doldur (R).</summary>
    Reload = 6,
}
