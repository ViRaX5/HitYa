using System;
using UnityEngine;

public class SettingsService : ISettingsService
{
    private const string SoundOnKey = "soundOn";
    private const string MusicVolumeKey = "musicVolume";
    private const string HapticsOnKey = "hapticsOn";
    private const string AnalyticsConsentKey = "analyticsConsent";
    private const string RemindersOnKey = "remindersOn";
    private const string ReminderAskDayKey = "reminder.ask.day";
    private const string TutorialCompletedKey = "tutorialCompleted";
    private readonly ISaveService save;

    public event Action MusicVolumeChanged;

    public SettingsService(ISaveService saveService)
    {
        save = saveService ?? throw new ArgumentNullException(nameof(saveService));
    }

    // Saved as 1 (on) / 0 (off) because ISaveService only saves ints. Sound is on by default.
    public bool SoundOn
    {
        get => save.GetInt(SoundOnKey, 1) == 1;
        set
        {
            save.SetInt(SoundOnKey, value ? 1 : 0);
            AudioListener.pause = !value;    // sound off = pause all audio
        }
    }

    // 0-100, saved as an int. Full volume by default.
    public int MusicVolume
    {
        get => save.GetInt(MusicVolumeKey, 100);
        set
        {
            save.SetInt(MusicVolumeKey, Mathf.Clamp(value, 0, 100));
            MusicVolumeChanged?.Invoke();
        }
    }

    // Saved as 1 (on) / 0 (off) because ISaveService only saves ints. Haptics are on by default.
    public bool HapticsOn
    {
        get => save.GetInt(HapticsOnKey, 1) == 1;
        set => save.SetInt(HapticsOnKey, value ? 1 : 0);
    }

    // Saved as 1 (on) / 0 (off). On by default; Bootstrap and the Share Data toggle apply it to the consent state.
    public bool AnalyticsConsent
    {
        get => save.GetInt(AnalyticsConsentKey, 1) == 1;
        set => save.SetInt(AnalyticsConsentKey, value ? 1 : 0);
    }

    // Saved as 1 (on) / 0 (off). Off by default: only the player's own yes turns the reminder on.
    public bool RemindersOn
    {
        get => save.GetInt(RemindersOnKey, 0) == 1;
        set => save.SetInt(RemindersOnKey, value ? 1 : 0);
    }

    public int ReminderAskDay
    {
        get => save.GetInt(ReminderAskDayKey, 0);
        set => save.SetInt(ReminderAskDayKey, value);
    }

    // Saved as 1 (completed) / 0 (new player).
    public bool TutorialCompleted
    {
        get => save.GetInt(TutorialCompletedKey, 0) == 1;
        set => save.SetInt(TutorialCompletedKey, value ? 1 : 0);
    }
}
