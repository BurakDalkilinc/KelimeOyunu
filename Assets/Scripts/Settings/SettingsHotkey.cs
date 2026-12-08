using UnityEngine;
using UnityEngine.InputSystem;

/// <summary>
/// Esc tuşunun tek sahibi: ölüm tekrarı oynuyorsa geçer, koleksiyon defteri açıksa onu kapatır, değilse ayarlar ekranını açar/kapatır.
/// Esc'yi tek yerde dinlemek, iki ekranın aynı basışta birden tepki vermesini önler. Kalıcı servis nesnesinde durur.
/// </summary>
public class SettingsHotkey : MonoBehaviour
{
    void Update()
    {
        Keyboard keyboard = Keyboard.current;
        if (keyboard == null || !keyboard.escapeKey.wasPressedThisFrame) return;

        if (DeathReplayScreen.IsShowing && !SettingsScreen.IsOpen)
        {
            DeathReplayScreen.SkipActive(); // Ölüm tekrarını geçer (ayarları açmaz)
            return;
        }

        if (CollectionBookScreen.IsOpen)
        {
            GameAudio.Click();
            CollectionBookScreen.Close();
            return;
        }

        if (AchievementScreen.IsOpen)
        {
            GameAudio.Click();
            AchievementScreen.Close();
            return;
        }

        GameAudio.Click();
        SettingsScreen.Toggle();
    }
}
