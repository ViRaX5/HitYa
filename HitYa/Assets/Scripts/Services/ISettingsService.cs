using System;

public interface ISettingsService
{
    bool SoundOn { get; set; }               // mute toggle, keeps the volume
    int MusicVolume { get; set; }            // 0-100
    bool HapticsOn { get; set; }             // vibration / haptic cues
    event Action MusicVolumeChanged;         // raised when MusicVolume changes
}
