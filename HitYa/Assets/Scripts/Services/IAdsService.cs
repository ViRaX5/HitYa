using System;

// Wrapper interface for rewarded ads so screens never reference Google Mobile Ads directly.
public interface IAdsService
{
    bool IsRewardedReady { get; }
    event Action ReadyChanged;               // raised on Unity's main thread when IsRewardedReady may have changed
    void Initialize();
    void ShowRewarded(Action onReward);      // calls onReward on Unity's main thread only if the player earned it
}
