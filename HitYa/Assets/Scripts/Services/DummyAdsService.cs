using System;
using UnityEngine;

// Editor / non-Android implementation of IAdsService: simulates async loading, showing, reward callback, and reload without Google's SDK.
public class DummyAdsService : MonoBehaviour, IAdsService
{
    private const float LoadDelaySeconds = 1.0f;
    private const float WatchDelaySeconds = 0.5f;

    private bool initialized;
    private bool isReady;
    private bool isLoading;
    private bool isShowing;
    private float timer;
    private Action pendingReward;

    public event Action ReadyChanged;

    public bool IsRewardedReady => isReady && !isShowing;

    public void Initialize()
    {
        if (initialized) return;
        initialized = true;

        GameLog.LogDev("[Ads][Dummy] Initialized.");
        StartLoading();
    }

    public void ShowRewarded(Action onReward)
    {
        if (!IsRewardedReady) return;

        isReady = false;
        isShowing = true;
        pendingReward = onReward;
        timer = WatchDelaySeconds;
        GameLog.LogDev("[Ads][Dummy] Showing rewarded ad...");
        ReadyChanged?.Invoke();
    }

    void Update()
    {
        if (isShowing)
        {
            timer -= Time.unscaledDeltaTime;
            if (timer <= 0f)
            {
                Action rewardCallback = pendingReward;
                pendingReward = null;
                isShowing = false;

                GameLog.LogDev("[Ads][Dummy] Reward earned; ad closed.");
                rewardCallback?.Invoke();
                StartLoading();
            }
            return;
        }

        if (isLoading)
        {
            timer -= Time.unscaledDeltaTime;
            if (timer <= 0f)
            {
                isLoading = false;
                isReady = true;
                GameLog.LogDev("[Ads][Dummy] Rewarded ad loaded.");
                ReadyChanged?.Invoke();
            }
        }
    }

    private void StartLoading()
    {
        isReady = false;
        isLoading = true;
        timer = LoadDelaySeconds;
        ReadyChanged?.Invoke();
    }
}
