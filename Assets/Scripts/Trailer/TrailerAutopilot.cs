#if UNITY_EDITOR
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;

/// <summary>
/// Fragmanda "Sen" karakterini bot beyniyle (<see cref="BotBrain"/>) sürer: tehlikeden kaçar, tehdit varken sığınağa gider.
/// Karakteri doğrudan oynatmaz, klavyeye WASD basar; böylece oyuncu kodu normal yoldan çalışır.
/// </summary>
public class TrailerAutopilot
{
    readonly BotBrain brain;
    readonly List<Key> keys = new List<Key>(2);

    public TrailerAutopilot(GameConfig config, int seed)
    {
        brain = new BotBrain(config, new ArenaBounds(config.arenaSize), new System.Random(seed));
    }

    /// <summary>Bu karede basılacak tuşları hesaplar ve klavyeye uygular.</summary>
    public void Drive(float dt, PlayerState hero, Vector2 position, IReadOnlyList<DangerZone> dangers, IRefugeProvider refuge)
    {
        Vector2? shelter = null;
        bool sheltered = false;
        if (refuge != null && refuge.TryGetRefuge(hero, position, out Vector2 point))
        {
            shelter = point;
            sheltered = refuge.IsSheltered(hero);
        }

        Vector2 direction = brain.Think(dt, position, dangers, shelter, sheltered);
        Press(direction);
    }

    /// <summary>Yönü WASD'ye çevirip basar (sıfırsa tüm tuşlar bırakılır).</summary>
    public void Press(Vector2 direction)
    {
        Keyboard keyboard = Keyboard.current;
        if (keyboard == null) return;
        if (!keyboard.enabled) InputSystem.EnableDevice(keyboard); // Unity arka plandayken kapanmış olabilir

        keys.Clear();
        const float threshold = 0.38f; // ~22,5°: sekiz yönden en yakını
        if (direction.x > threshold) keys.Add(Key.D);
        else if (direction.x < -threshold) keys.Add(Key.A);
        if (direction.y > threshold) keys.Add(Key.W);
        else if (direction.y < -threshold) keys.Add(Key.S);

        InputState.Change(keyboard, new KeyboardState(keys.ToArray()));
    }

    /// <summary>Tüm tuşları bırakır.</summary>
    public void Release() => Press(Vector2.zero);
}
#endif
