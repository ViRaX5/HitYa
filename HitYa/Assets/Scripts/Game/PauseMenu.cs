using UnityEngine;
using UnityEngine.SceneManagement;

public class PauseMenu : MonoBehaviour
{

    [SerializeField] GameObject pauseMenu;
    [SerializeField] Launcher stickmanLauncher;
    [SerializeField] ButtonClickHandler buttonClickHandler;   // stops the distance counter while paused

    public bool IsOpen => pauseMenu.activeSelf;               // LevelTutorial waits while the pause menu is open

    void Awake()
    {
        if (stickmanLauncher == null)
        {
            stickmanLauncher = FindAnyObjectByType<Launcher>();
        }
        if (buttonClickHandler == null)
        {
            buttonClickHandler = FindAnyObjectByType<ButtonClickHandler>();
        }
    }

    // Leaving the app during a level (Home button, a call, pulling down the notifications) opens the pause menu,
    // so the player comes back to a paused game
    void OnApplicationPause(bool paused)
    {
        if (paused) PauseOnLeave();
    }

    void OnApplicationFocus(bool hasFocus)
    {
        if (!hasFocus) PauseOnLeave();
    }

    private void PauseOnLeave()
    {
        if (Time.timeScale == 0) return;   // already paused, or Round Over is showing
        Time.timeScale = 0;
        pauseMenu.SetActive(true);
        if (buttonClickHandler != null) buttonClickHandler.PausedClicked();
    }

    public void Pause()
    {
        Services.Haptics?.Stop();
        Services.Haptics?.Play(Haptic.Tick);
        Time.timeScale = 0;
        pauseMenu.SetActive(true);
    }

    public void ResumeButton()
    {
        Services.Haptics?.Play(Haptic.Tick);
        pauseMenu.SetActive(false);
        Time.timeScale = 1;
    }

    public void HomeButton()
    {
        Services.Haptics?.Play(Haptic.Tick);
        if (!ScreenFlow.IsTutorialReplay)
        {
            int distance = stickmanLauncher != null ? stickmanLauncher.CurrentDistance : 0;
            Services.Analytics?.RunExitedEarly(ScreenFlow.CurrentLevelIndex, "home", distance);
        }
        ScreenFlow.IsTutorialRun = false;
        ScreenFlow.IsTutorialReplay = false;
        Time.timeScale = 1;
        SceneManager.LoadScene("Home");
    }

    public void RetryButton()
    {
        Services.Haptics?.Play(Haptic.Tick);
        if (!ScreenFlow.IsTutorialReplay)
        {
            int distance = stickmanLauncher != null ? stickmanLauncher.CurrentDistance : 0;
            Services.Analytics?.RunExitedEarly(ScreenFlow.CurrentLevelIndex, "retry", distance);
        }
        ScreenFlow.IsTutorialRun = false;
        ScreenFlow.IsTutorialReplay = false;
        Time.timeScale = 1;
        SceneManager.LoadScene("Level");
    }
}
