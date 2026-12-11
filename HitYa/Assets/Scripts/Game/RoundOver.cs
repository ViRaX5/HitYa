using TMPro;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.SceneManagement;
using UnityEngine.Analytics;

public class RoundOver : MonoBehaviour
{
    [SerializeField] GameObject roundOver;

    [SerializeField] Launcher stickmanLauncher;

    [SerializeField] TextMeshProUGUI coinsText;
    [SerializeField] TextMeshProUGUI distanceText;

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

        if (coinsText != null)
        {
            coinsText.SetText("You've earned {0} coins!", coinsEarned);
        }

        if (distanceText != null)
        {
            distanceText.SetText("You reached distance of: {0}m", finalDistance);
        }

        EndRound();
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

        Services.Analytics.LevelCompleted(1, true, 15);

        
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
        Time.timeScale = 1;
        SceneManager.LoadScene("Home");
    }

    public void RetryButton()
    {
        Time.timeScale = 1;
        SceneManager.LoadScene("Level");
    }
}
