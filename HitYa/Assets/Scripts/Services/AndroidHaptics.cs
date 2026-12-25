#if UNITY_ANDROID && !UNITY_EDITOR
using System;
using UnityEngine;
using UnityEngine.Android;

// Android implementation of IHapticService using VibrationEffect through AndroidJavaObject (API 29+).
public class AndroidHaptics : IHapticService
{
    private const int DefaultAmplitude = -1;
    // 40ms silent break after any stopped cue, then 3 strong pulses at max amplitude.
    private static readonly long[] ErrorPatternMs = { 40, 75, 70, 75, 70, 120 };
    private static readonly int[] ErrorAmplitudes = { 0, 255, 0, 255, 0, 255 };

    private readonly AndroidJavaObject vibrator;
    private readonly AndroidJavaClass effects;
    private readonly bool hasVibrator;
    private readonly bool hasAmplitudeControl;

    public AndroidHaptics()
    {
        try
        {
            AndroidJavaObject activity = AndroidApplication.currentActivity;
            if (activity == null) return;

            vibrator = activity.Call<AndroidJavaObject>("getSystemService", "vibrator");
            if (vibrator == null) return;

            hasVibrator = vibrator.Call<bool>("hasVibrator");
            if (!hasVibrator) return;

            hasAmplitudeControl = vibrator.Call<bool>("hasAmplitudeControl");
            effects = new AndroidJavaClass("android.os.VibrationEffect");
        }
        catch (Exception e)
        {
            GameLog.LogWarning($"[Haptics] Failed initializing Android vibrator: {e.Message}");
            hasVibrator = false;
        }
    }

    public void Play(Haptic kind)
    {
        if (!CanVibrate()) return;

        try
        {
            if (kind == Haptic.Error)
            {
                using AndroidJavaObject errorEffect = hasAmplitudeControl
                    ? effects.CallStatic<AndroidJavaObject>("createWaveform", ErrorPatternMs, ErrorAmplitudes, -1)
                    : effects.CallStatic<AndroidJavaObject>("createWaveform", ErrorPatternMs, -1);
                vibrator.Call("vibrate", errorEffect);
                return;
            }

            string effectName = kind switch
            {
                Haptic.Tick => "EFFECT_TICK",
                Haptic.HeavyClick => "EFFECT_HEAVY_CLICK",
                Haptic.DoubleClick => "EFFECT_DOUBLE_CLICK",
                _ => "EFFECT_CLICK"
            };

            int effectId = effects.GetStatic<int>(effectName);
            using AndroidJavaObject effect = effects.CallStatic<AndroidJavaObject>("createPredefined", effectId);
            vibrator.Call("vibrate", effect);
        }
        catch (Exception e)
        {
            GameLog.LogWarning($"[Haptics] Play({kind}) failed: {e.Message}");
        }
    }

    // Maps 0..1 launch power into 4 progressively stronger vibration tiers.
    public void PlayScaled(float normalizedStrength)
    {
        float clamped = Mathf.Clamp01(normalizedStrength);
        if (clamped < 0.25f)
        {
            PlayHold(15, 70);
        }
        else if (clamped < 0.50f)
        {
            PlayHold(25, 130);
        }
        else if (clamped < 0.75f)
        {
            PlayHold(35, 195);
        }
        else
        {
            PlayHold(50, 255);
        }
    }

    public void PlayHold(int durationMs, int amplitude)
    {
        if (!CanVibrate()) return;

        try
        {
            int safeAmplitude = hasAmplitudeControl
                ? Mathf.Clamp(amplitude, 1, 255)
                : DefaultAmplitude;
            using AndroidJavaObject effect = effects.CallStatic<AndroidJavaObject>(
                "createOneShot",
                (long)Mathf.Max(1, durationMs),
                safeAmplitude);
            vibrator.Call("vibrate", effect);
        }
        catch (Exception e)
        {
            GameLog.LogWarning($"[Haptics] PlayHold({durationMs}ms, amp={amplitude}) failed: {e.Message}");
        }
    }

    public void Stop()
    {
        if (!hasVibrator || vibrator == null) return;

        try
        {
            vibrator.Call("cancel");
        }
        catch (Exception e)
        {
            GameLog.LogWarning($"[Haptics] Stop failed: {e.Message}");
        }
    }

    private bool CanVibrate()
    {
        if (Services.Settings != null && !Services.Settings.HapticsOn) return false;
        return hasVibrator && vibrator != null && effects != null;
    }
}
#endif
