using UnityEngine;
using UnityEngine.SceneManagement;

public class PauseMenu : MonoBehaviour
{

    [SerializeField] GameObject pauseMenu;
    [SerializeField] Launcher stickmanLauncher;

    void Awake()
    {
        if (stickmanLauncher == null)
        {
            stickmanLauncher = FindAnyObjectByType<Launcher>();
        }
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
        int distance = stickmanLauncher != null ? stickmanLauncher.CurrentDistance : 0;
        Services.Analytics?.RunExitedEarly(ScreenFlow.CurrentLevelIndex, "home", distance);
        Time.timeScale = 1;
        SceneManager.LoadScene("Home");
    }

    public void RetryButton()
    {
        Services.Haptics?.Play(Haptic.Tick);
        int distance = stickmanLauncher != null ? stickmanLauncher.CurrentDistance : 0;
        Services.Analytics?.RunExitedEarly(ScreenFlow.CurrentLevelIndex, "retry", distance);
        Time.timeScale = 1;
        SceneManager.LoadScene("Level");
    }
}
