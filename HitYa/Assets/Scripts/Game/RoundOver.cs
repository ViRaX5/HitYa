using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.SceneManagement;

public class RoundOver : MonoBehaviour
{
    [SerializeField] GameObject roundOver;

    [SerializeField] Launcher stickmanLauncher;

    [SerializeField] TextMeshProUGUI coinsText;
    [SerializeField] TextMeshProUGUI distanceText;
    [SerializeField] CoinCounter coinCounter;   // the coin display at the top of the round over screen
    [SerializeField] GemCounter gemCounter;     // the gem display at the top of the round over screen
    [SerializeField] ReminderPrompt reminderPrompt;   // asks "Want a reminder?" after the run

    [Header("Revive Ad")]
    [SerializeField] GameObject reviveButtonObject;   // shown on Round Over when the player missed the perfect bounce and an ad is ready
    [SerializeField] Button reviveButton;             // On Click () → RoundOver.ReviveButton
    [SerializeField] float revivePulseSpeed = 4f;
    [SerializeField] float revivePulseScale = 1.07f;

    private Canvas _roundOverCanvas;
    private GraphicRaycaster _roundOverRaycaster;
    private bool _rewardClaimed;
    private int _coinsPaid;                     // coins already added for this run, so a revived flight adds only the extra
    private bool _hasPendingRun;
    private int _pendingFinalDistance;
    private bool _revivedThisRun;
    private bool _isWatchingReviveAd;
    private Vector3 _reviveBaseScale = Vector3.one;

    public event Action OnRoundOverShown;

    private void Awake()
    {
        if(roundOver == null)
        {
            return;
        }

        // Keep container active so Awake() and TMP mesh buffers initialize during scene load.
        if (!roundOver.activeSelf)
        {
            roundOver.SetActive(true);
        }
        _roundOverCanvas = roundOver.GetComponent<Canvas>();
        if (_roundOverCanvas == null)
        {
            _roundOverCanvas = roundOver.AddComponent<Canvas>();
        }
        _roundOverRaycaster = roundOver.GetComponent<GraphicRaycaster>();
        if(_roundOverRaycaster == null)
        {
            _roundOverRaycaster = roundOver.AddComponent<GraphicRaycaster>();
        }

        // Pre-warm TMP internal character/mesh buffers during load instead of on landing.
        TextMeshProUGUI[] labels = roundOver.GetComponentsInChildren<TextMeshProUGUI>(true);
        for (int i = 0; i < labels.Length; i++)
        {
            labels[i].ForceMeshUpdate();
        }
        
        if (reviveButtonObject != null)
        {
            _reviveBaseScale = reviveButtonObject.transform.localScale;
            reviveButtonObject.SetActive(false);
        }

        SetVisible(false);

    }

    private void OnEnable()
    {
        if (stickmanLauncher != null)
        {
            stickmanLauncher.OnLanded += HandleLanded;
        }
        if (Services.Ads != null)
        {
            Services.Ads.ReadyChanged += HandleAdsReadyChanged;
        }
    }

    private void OnDisable()
    {
        if (stickmanLauncher != null)
        {
            stickmanLauncher.OnLanded -= HandleLanded;
        }
        if (Services.Ads != null)
        {
            Services.Ads.ReadyChanged -= HandleAdsReadyChanged;
        }
    }

    private void Update()
    {
        if (reviveButtonObject == null || !reviveButtonObject.activeSelf) return;
        if (_roundOverCanvas == null || !_roundOverCanvas.enabled) return;

        // Use unscaled time because Time.timeScale is 0 while Round Over is visible.
        float pulse = 1f + (revivePulseScale - 1f) * (0.5f + 0.5f * Mathf.Sin(Time.unscaledTime * revivePulseSpeed));
        reviveButtonObject.transform.localScale = _reviveBaseScale * pulse;
    }

    private void OnApplicationPause(bool paused)
    {
        // Do not finalize while Google's full-screen ad Activity pauses the game.
        if (paused && _hasPendingRun && !_isWatchingReviveAd)
        {
            FinalizePendingRunIfNeeded();
            HideReviveButton();
            if (coinCounter != null) coinCounter.Show();
        }
    }

    private void OnApplicationQuit()
    {
        FinalizePendingRunIfNeeded();
    }

    private void HandleLanded(int finalDistance)
    {
        // Settings tutorial replay is a practice run: no coins, no analytics, no Round Over panel.
        if (ScreenFlow.IsTutorialReplay)
        {
            return;
        }

        bool canOfferRevive = CanOfferRevive();
        int coinsToDisplay;

        if (canOfferRevive)
        {
            // The coins are added now, so the balance shows them and a kill during the ad can't lose them.
            // Only level_ended waits until the player leaves Round Over or the revived flight lands.
            _hasPendingRun = true;
            _pendingFinalDistance = finalDistance;
            coinsToDisplay = PayRunCoins(finalDistance);
            ShowReviveButton();
        }
        else
        {
            _hasPendingRun = false;
            HideReviveButton();
            coinsToDisplay = FinishRun(finalDistance);
        }

        if (coinCounter != null)
        {
            coinCounter.Show();
        }

        if (gemCounter != null)
        {
            gemCounter.Show();
        }

        if (coinsText != null)
        {
            coinsText.SetText("You've earned {0} coins!", coinsToDisplay);
        }

        if (distanceText != null)
        {
            distanceText.SetText("You reached distance of: {0}m", finalDistance);
        }

        EndRound();
        OnRoundOverShown?.Invoke();

        // Don't pop the reminder dialog over the first-ever tutorial's Shop guidance.
        if (!canOfferRevive && !ScreenFlow.IsTutorialRun && reminderPrompt != null)
        {
            reminderPrompt.ShowIfNeeded();
        }
    }

    private bool CanOfferRevive()
    {
        if (_revivedThisRun || reviveButtonObject == null || stickmanLauncher == null) return false;
        if (Services.Ads == null || !Services.Ads.IsRewardedReady) return false;

        PerfectBounce perfectBounce = stickmanLauncher.GetComponent<PerfectBounce>();
        return perfectBounce != null && perfectBounce.MaxBounces > 0 && perfectBounce.SuccessfulBounces < perfectBounce.MaxBounces;
    }

    private static int PreviewCoinsForDistance(int distance)
    {
        EconomyConfig economy = Services.Config?.Economy;
        if (economy == null || economy.metersPerCoin <= 0) return 0;
        return distance / economy.metersPerCoin * economy.coinsPerStep;
    }

    // Adds the coins for the run's distance that weren't added yet, and returns the run's total
    private int PayRunCoins(int distance)
    {
        if (GameSystems.Coins == null)
        {
            GameLog.LogError("Coin service is unavailable. Start the game from Bootstrap.");
            return 0;
        }

        int total = PreviewCoinsForDistance(distance);
        if (total > _coinsPaid)
        {
            GameSystems.Coins.AddCoins(total - _coinsPaid);
            _coinsPaid = total;
            if (Services.Save != null)
            {
                _ = Services.Save.PushAsync();
            }
        }
        return total;
    }

    private void ShowReviveButton()
    {
        if (reviveButtonObject == null) return;
        reviveButtonObject.transform.localScale = _reviveBaseScale;
        reviveButtonObject.SetActive(true);
        if (reviveButton != null) reviveButton.interactable = true;
    }

    private void HideReviveButton()
    {
        if (reviveButtonObject == null) return;
        reviveButtonObject.transform.localScale = _reviveBaseScale;
        reviveButtonObject.SetActive(false);
    }

    private void HandleAdsReadyChanged()
    {
        if (_isWatchingReviveAd && _hasPendingRun && !_revivedThisRun)
        {
            // Ad closed early without earning the reward: leave Round Over open so the player can go on with Retry/Shop/Home.
            _isWatchingReviveAd = false;
            HideReviveButton();
        }
    }

    private void FinalizePendingRunIfNeeded()
    {
        if (!_hasPendingRun) return;
        _hasPendingRun = false;
        FinishRun(_pendingFinalDistance);
    }

    private int FinishRun(int finalDistance)
    {
        if (_rewardClaimed) return 0;

        if (GameSystems.Coins == null)
        {
            GameLog.LogError("Coin service is unavailable. Start the game from Bootstrap.");
            return 0;
        }

        int reward = PayRunCoins(finalDistance);
        _rewardClaimed = true;
        GameLog.Log($"Run finished at distance {finalDistance}: earned {reward} coins.");

        int launchAngle = stickmanLauncher != null ? stickmanLauncher.LaunchAngleDegrees : 0;
        int launchPower = stickmanLauncher != null ? stickmanLauncher.LaunchPower : 0;
        int durationSec = stickmanLauncher != null ? stickmanLauncher.FlightDurationSec : 0;
        PerfectBounce perfectBounce = stickmanLauncher != null ? stickmanLauncher.GetComponent<PerfectBounce>() : null;
        int perfectBounces = perfectBounce != null ? perfectBounce.SuccessfulBounces : 0;
        int maxBounces = perfectBounce != null ? perfectBounce.MaxBounces : 0;

        // TODO: Replace hardcoded 0 when post-completion star collection (0-3) is implemented.
        int stars = 0;
        // TODO: Replace hardcoded false when distance-based map unlocking is implemented.
        bool nextMapUnlocked = false;

        Services.Analytics?.LevelEnded(
            ScreenFlow.CurrentLevelIndex,
            finalDistance,
            reward,
            launchAngle,
            launchPower,
            perfectBounces,
            maxBounces,
            durationSec,
            stars,
            nextMapUnlocked);

        
        return reward;
    }

    public void EndRound()
    {
        Time.timeScale = 0;
        SetVisible(true);
        
    }

    private void SetVisible(bool visible)
    {
        if (_roundOverCanvas != null)
        {
            _roundOverCanvas.enabled = visible;
        }
        if (_roundOverRaycaster != null)
        {
            _roundOverRaycaster.enabled = visible;
        }
    }

    public void ReviveButton()              // Revive button: On Click → RoundOver.ReviveButton
    {
        if (_revivedThisRun || _isWatchingReviveAd || !_hasPendingRun) return;
        if (Services.Ads == null || !Services.Ads.IsRewardedReady)
        {
            HideReviveButton();
            return;
        }

        Services.Haptics?.Play(Haptic.Tick);
        if (reviveButton != null) reviveButton.interactable = false;

        // Rewarded revive runs only inside OnReviveRewarded if Google confirms the ad was watched.
        Services.Ads.ShowRewarded(OnReviveRewarded);
        _isWatchingReviveAd = true;
    }

    private void OnReviveRewarded()
    {
        _isWatchingReviveAd = false;
        _revivedThisRun = true;
        _hasPendingRun = false;

        HideReviveButton();
        SetVisible(false);
        Time.timeScale = 1;

        Services.Haptics?.Play(Haptic.DoubleClick);
        PerfectBounce perfectBounce = stickmanLauncher != null ? stickmanLauncher.GetComponent<PerfectBounce>() : null;
        if (perfectBounce != null)
        {
            perfectBounce.TriggerReviveBounce();
        }
    }

    public void HomeButton()
    {
        FinalizePendingRunIfNeeded();
        ScreenFlow.IsTutorialRun = false;
        ScreenFlow.IsTutorialReplay = false;
        Services.Haptics?.Play(Haptic.Tick);
        Time.timeScale = 1;
        SceneManager.LoadScene("Home");
    }

    public void RetryButton()
    {
        FinalizePendingRunIfNeeded();
        ScreenFlow.IsTutorialRun = false;
        ScreenFlow.IsTutorialReplay = false;
        Services.Haptics?.Play(Haptic.Tick);
        Time.timeScale = 1;
        SceneManager.LoadScene("Level");
    }

    public void ShopButton()                // Shop button: On Click → RoundOver.ShopButton
    {
        FinalizePendingRunIfNeeded();
        ScreenFlow.IsTutorialRun = false;
        ScreenFlow.IsTutorialReplay = false;
        Services.Haptics?.Play(Haptic.Tick);
        Time.timeScale = 1;
        ScreenFlow.LastShopSource = "game_over";   // sent as the source of shop_opened
        ScreenFlow.OpenShopOnCoins = false;        // opens on the BATS tab
        SceneManager.LoadScene("Shop");
    }
}
