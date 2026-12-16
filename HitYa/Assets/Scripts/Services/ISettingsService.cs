using System;

public interface ISettingsService
{
    bool SoundOn { get; set; }               // mute toggle, keeps the volume
    int MusicVolume { get; set; }            // 0-100
    bool HapticsOn { get; set; }             // vibration / haptic cues
    bool AnalyticsConsent { get; set; }      // the player agrees to share analytics data
    event Action MusicVolumeChanged;         // raised when MusicVolume changes
}
