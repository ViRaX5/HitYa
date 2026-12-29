using System;
using System.Collections.Concurrent;
using GoogleMobileAds.Api;
using UnityEngine;

// Android implementation of IAdsService backed by Google Mobile Ads (AdMob).
// This is the only file in the project that imports GoogleMobileAds.
public class AdMobAdsService : MonoBehaviour, IAdsService
{
    // Google's official Android test rewarded ad unit ID (never commit a real AdMob ID).
    private const string RewardedUnitId = "ca-app-pub-3940256099942544/5224354917";
    private const int MaxRetries = 3;
    private const float RetryDelaySeconds = 30f;

    private readonly ConcurrentQueue<Action> mainThreadQueue = new ConcurrentQueue<Action>();

    private RewardedAd rewardedAd;
    private bool initialized;
    private bool sdkReady;
    private bool isLoading;
    private bool isShowing;
    private int retries;
    private bool retryPending;
    private float retryTimer;

    public event Action ReadyChanged;

    public bool IsRewardedReady => rewardedAd != null && !isShowing && rewardedAd.CanShowAd();

    public void Initialize()
    {
        if (initialized) return;
        initialized = true;

        MobileAds.Initialize(_ => Enqueue(OnSdkInitialized));
    }

    public void ShowRewarded(Action onReward)
    {
        if (!IsRewardedReady) return;

        RewardedAd adToShow = rewardedAd;
        isShowing = true;
        ReadyChanged?.Invoke();

        try
        {
            // Reward is paid only inside Google's reward callback (never on tap or early close).
            adToShow.Show((Reward reward) =>
            {
                string rewardType = reward != null ? reward.Type : string.Empty;
                double rewardAmount = reward != null ? reward.Amount : 0d;
                Enqueue(() =>
                {
                    GameLog.LogDev($"[Ads] Reward earned ({rewardType}: {rewardAmount}).");
                    onReward?.Invoke();
                });
            });
        }
        catch (Exception e)
        {
            GameLog.LogWarning($"[Ads] Failed showing rewarded ad: {e.Message}");
            isShowing = false;
            DestroyCurrentAd();
            ReadyChanged?.Invoke();
            LoadRewarded();
        }
    }

    void Update()
    {
        while (mainThreadQueue.TryDequeue(out Action action))
        {
            action?.Invoke();
        }

        if (retryPending)
        {
            retryTimer -= Time.unscaledDeltaTime;
            if (retryTimer <= 0f)
            {
                retryPending = false;
                LoadRewarded();
            }
        }
    }

    void OnApplicationPause(bool paused)
    {
        // If offline exhausted retries earlier, try loading again when the player returns.
        if (!paused && sdkReady && !isLoading && !isShowing && rewardedAd == null)
        {
            retries = 0;
            retryPending = false;
            LoadRewarded();
        }
    }

    void OnDestroy()
    {
        retryPending = false;
        DestroyCurrentAd();
    }

    private void OnSdkInitialized()
    {
        sdkReady = true;
        GameLog.LogDev("[Ads] Google Mobile Ads initialized.");
        LoadRewarded();
    }

    private void LoadRewarded()
    {
        if (!sdkReady || isLoading || isShowing) return;

        retryPending = false;
        DestroyCurrentAd();
        ReadyChanged?.Invoke();

        isLoading = true;
        RewardedAd.Load(RewardedUnitId, new AdRequest(), (RewardedAd ad, LoadAdError error) =>
            Enqueue(() => OnRewardedLoaded(ad, error)));
    }

    private void OnRewardedLoaded(RewardedAd ad, LoadAdError error)
    {
        isLoading = false;

        if (error != null || ad == null)
        {
            string reason = error != null ? error.GetMessage() : "ad was null";
            GameLog.LogWarning($"[Ads] Rewarded ad failed to load: {reason}");

            if (retries < MaxRetries)
            {
                retries++;
                retryPending = true;
                retryTimer = RetryDelaySeconds;
            }

            ReadyChanged?.Invoke();
            return;
        }

        retries = 0;
        rewardedAd = ad;
        ad.OnAdFullScreenContentClosed += () => Enqueue(HandleAdClosed);
        ad.OnAdFullScreenContentFailed += (AdError err) => Enqueue(() => HandleAdFailedToShow(err));

        GameLog.LogDev("Rewarded ad loaded.");
        ReadyChanged?.Invoke();
    }

    private void HandleAdClosed()
    {
        isShowing = false;
        DestroyCurrentAd();
        ReadyChanged?.Invoke();
        LoadRewarded();
    }

    private void HandleAdFailedToShow(AdError error)
    {
        string reason = error != null ? error.GetMessage() : "unknown error";
        GameLog.LogWarning($"[Ads] Rewarded ad failed to show: {reason}");
        isShowing = false;
        DestroyCurrentAd();
        ReadyChanged?.Invoke();
        LoadRewarded();
    }

    private void DestroyCurrentAd()
    {
        if (rewardedAd != null)
        {
            rewardedAd.Destroy();
            rewardedAd = null;
        }
    }

    private void Enqueue(Action action)
    {
        if (action != null)
        {
            mainThreadQueue.Enqueue(action);
        }
    }
}
