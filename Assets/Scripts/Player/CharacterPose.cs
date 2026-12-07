using UnityEngine;

/// <summary>
/// Karakterin bir andaki pozu (yalnızca görüntü): gövdenin ölçeği (ezilme/şişme), yana yatışı, yönüne eklenen dönüş, yerden
/// kalkışı ve kolların hedefleri. <see cref="CharacterPoses"/> hesaplar, <see cref="CharacterStackVisual"/> uygular.
/// </summary>
public struct CharacterPose
{
    /// <summary>Gövde ölçeği (1,1 = normal). x genişlik, y boy.</summary>
    public Vector2 Scale;

    /// <summary>Ekranda yana yatış (derece; 90 = sola devrik).</summary>
    public float Tilt;

    /// <summary>Gövdenin baktığı yöne eklenen dönüş (derece).</summary>
    public float Turn;

    /// <summary>Yerden kalkış (birim, zıplama); eksi ise çökme (oturma).</summary>
    public float Lift;

    /// <summary>Ekranda yana kayma (birim; titreme, sarsılma).</summary>
    public float Shift;

    public ArmPose Left;
    public ArmPose Right;

    /// <summary>Hiçbir şey yapmayan poz.</summary>
    public static CharacterPose Neutral => new CharacterPose { Scale = Vector2.one };

    /// <summary>Kol pozunu verir (0 = sol, 1 = sağ; <see cref="PunchAnimation.LeftHand"/>).</summary>
    public ArmPose Arm(int hand) => hand == PunchAnimation.LeftHand ? Left : Right;
}
