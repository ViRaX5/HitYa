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

    private Canvas _roundOverCanvas;
    private GraphicRaycaster _roundOverRaycaster;
    private bool _rewardClaimed;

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
        
        SetVisible(false);

    }

    private void OnEnable()
    {
        if(stickmanLauncher != null)
        {
            stickmanLauncher.OnLanded += HandleLanded;
        }
    }

    private void OnDisable()
    {
        if(stickmanLauncher != null)
        {
            stickmanLauncher.OnLanded -= HandleLanded;
        }
    }

    private void HandleLanded(int finalDistance)
    {
        int coinsEarned = FinishRun(finalDistance);

        if (coinCounter != null)
        {
            coinCounter.Show();             // show the balance with this run's coins
        }

        if (gemCounter != null)
        {
            gemCounter.Show();              // show the current gem balance
        }

        if (coinsText != null)
        {
            coinsText.SetText("You've earned {0} coins!", coinsEarned);
        }

        if (distanceText != null)
        {
            distanceText.SetText("You reached distance of: {0}m", finalDistance);
        }

        EndRound();

        if (reminderPrompt != null)
        {
            reminderPrompt.ShowIfNeeded();
        }
    }

    private int FinishRun(int finalDistance)
    {
        if (_rewardClaimed) return 0;

        if (GameSystems.Coins == null)
        {
            GameLog.LogError("Coin service is unavailable. Start the game from Bootstrap.");
            return 0;
        }

        int reward = GameSystems.Coins.AwardForDistance(finalDistance);
        _rewardClaimed = true;
        GameLog.Log($"Run finished at distance {finalDistance}: earned {reward} coins.");

        if (Services.Save != null)
        {
            _ = Services.Save.PushAsync();
        }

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

    public void HomeButton()
    {
        Services.Haptics?.Play(Haptic.Tick);
        Time.timeScale = 1;
        SceneManager.LoadScene("Home");
    }

    public void RetryButton()
    {
        Services.Haptics?.Play(Haptic.Tick);
        Time.timeScale = 1;
        SceneManager.LoadScene("Level");
    }

    public void ShopButton()                // Shop button: On Click → RoundOver.ShopButton
    {
        Services.Haptics?.Play(Haptic.Tick);
        Time.timeScale = 1;
        ScreenFlow.LastShopSource = "game_over";   // sent as the source of shop_opened
        ScreenFlow.OpenShopOnCoins = false;        // opens on the BATS tab
        SceneManager.LoadScene("Shop");
    }
}
