using System;
using TMPro;
using Unity.Burst.Intrinsics;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.UIElements;
using static Unity.Burst.Intrinsics.X86.Avx;

public class RoundOver : MonoBehaviour
{
    [SerializeField] ButtonClickHandler ButtonClick;

    [SerializeField] GameObject roundOver;

    [SerializeField] Launcher stickmanLauncher;

    [SerializeField] TextMeshProUGUI coinsText;
    [SerializeField] TextMeshProUGUI distanceText;

    private Canvas _roundOverCanvas;
    private GraphicRaycaster _roundOverRaycaster;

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
        int coinsEarned = ButtonClick != null ? ButtonClick.FinishRun() : 0;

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
        ButtonClick.FinishRun();
        Time.timeScale = 1;
        UnityEngine.SceneManagement.SceneManager.LoadScene("Home");
    }

    public void RetryButton()
    {
        ButtonClick.FinishRun();
        Time.timeScale = 1;
        UnityEngine.SceneManagement.SceneManager.LoadScene("Level");
    }
}
