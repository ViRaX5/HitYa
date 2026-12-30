using System;

public interface ISettingsService
{
    bool SoundOn { get; set; }               // mute toggle, keeps the volume
    int MusicVolume { get; set; }            // 0-100
    bool HapticsOn { get; set; }             // vibration / haptic cues
    bool AnalyticsConsent { get; set; }      // the player agrees to share analytics data
    bool RemindersOn { get; set; }           // the player wants the return reminder
    int ReminderAskDay { get; set; }         // the UTC day from which Round Over may ask "Want a reminder?"
    bool TutorialCompleted { get; set; }     // true once the player finishes the first-time tutorial
    event Action MusicVolumeChanged;         // raised when MusicVolume changes
}
