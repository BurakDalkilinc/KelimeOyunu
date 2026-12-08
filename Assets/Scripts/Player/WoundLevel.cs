/// <summary>
/// Karakterin ne kadar yaralı göründüğü (canın kendisi ekranda yazmaz). Eşikler <see cref="GameConfig"/>'in "Can ve hasar"
/// bölümündedir: 100-76 temiz, 75-51 hafif, 50-26 kötü, 25-1 parçalanmış. Hayalet (can 0) temiz görünür.
/// </summary>
public enum WoundLevel
{
    None = 0,
    Light = 1,
    Bad = 2,
    Brutal = 3,
}
