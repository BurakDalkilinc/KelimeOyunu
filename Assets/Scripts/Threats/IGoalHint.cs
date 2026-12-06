using UnityEngine;

/// <summary>
/// Çözümü bir sığınak dairesi olmayan tehdit etkisi (kırmızı ışık: bitiş çizgisi) botlara nereye gideceğini kendisi söyler.
/// Nokta botun kendi yeriyse bot durur. <see cref="RefugeFinder"/> önce buna bakar.
/// </summary>
public interface IGoalHint
{
    /// <summary>Şu an yol gösteriyor mu (etki sürüyor mu)?</summary>
    bool IsGuiding { get; }

    /// <summary>Oyuncunun şimdi gitmesi gereken nokta; söyleyecek bir şey yoksa false.</summary>
    bool TryGetGoal(PlayerState player, Vector2 position, out Vector2 point);
}
