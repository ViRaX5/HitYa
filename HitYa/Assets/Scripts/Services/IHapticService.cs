// Haptics service contract so Game screens never call Android JNI directly.
public interface IHapticService
{
    void Play(Haptic kind);
    void PlayScaled(float normalizedStrength);
    void PlayHold(int durationMs, int amplitude);
    void Stop();
}
