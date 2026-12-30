using UnityEngine;

// Editor / non-Android implementation of IHapticService so every haptic cue and toggle check is visible in Console.
public class LogHaptics : IHapticService
{
    public void Play(Haptic kind)
    {
        if (Services.Settings != null && !Services.Settings.HapticsOn) return;
        GameLog.LogDev($"[Haptics] Play: {kind}");
    }

    public void PlayScaled(float normalizedStrength)
    {
        if (Services.Settings != null && !Services.Settings.HapticsOn) return;

        float clamped = Mathf.Clamp01(normalizedStrength);
        int tier = clamped < 0.25f ? 1 : clamped < 0.50f ? 2 : clamped < 0.75f ? 3 : 4;
        GameLog.LogDev($"[Haptics] PlayScaled: {clamped * 100f:F0}% (tier {tier}/4)");
    }

    public void PlayHold(int durationMs, int amplitude)
    {
        if (Services.Settings != null && !Services.Settings.HapticsOn) return;
        GameLog.LogDev($"[Haptics] PlayHold: {durationMs}ms, amp={amplitude}");
    }

    public void Stop()
    {
        GameLog.LogDev("[Haptics] Stop");
    }
}
