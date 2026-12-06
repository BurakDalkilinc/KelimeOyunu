using System;

/// <summary>
/// Mermi isabeti bildirimi: bir oyuncunun mermisi birine (ya da vurulabilen yaratığa) değince <see cref="Hit"/> atanın numarasıyla
/// çağrılır. Tek kişilik sahnede nişangâh (<see cref="CrosshairView"/>) dinler; ağda host dinler ve atanın istemcisine iletir.
/// Kural değiştirmez, yalnızca vuruş hissi içindir.
/// </summary>
public static class ShotEvents
{
    /// <summary>Atanın oyuncu numarası.</summary>
    public static event Action<int> Hit;

    public static void RaiseHit(int shooterId) => Hit?.Invoke(shooterId);
}
