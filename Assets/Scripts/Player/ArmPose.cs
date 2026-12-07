/// <summary>
/// Bir kolun poz hedefi (gövdenin yönüne göre, birim): ileri ve yana uzaklık, ekranda yukarı kalkış. <see cref="Active"/> değilse
/// kol her zamanki gibi yürüme ritmiyle sallanır.
/// </summary>
public struct ArmPose
{
    public bool Active;
    /// <summary>Baktığı yöne doğru uzaklık.</summary>
    public float Forward;
    /// <summary>Gövdenin yanına doğru uzaklık (dışarı artı).</summary>
    public float Side;
    /// <summary>Ekranda yukarı kalkış (kol havada).</summary>
    public float Lift;

    public static ArmPose At(float forward, float side, float lift)
        => new ArmPose { Active = true, Forward = forward, Side = side, Lift = lift };
}
