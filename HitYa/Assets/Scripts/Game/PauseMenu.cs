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
        Time.timeScale = 0;
        pauseMenu.SetActive(true);
    }

    public void ResumeButton()
    {
        pauseMenu.SetActive(false);
        Time.timeScale = 1;
    }

    public void HomeButton()
    {
        int distance = stickmanLauncher != null ? stickmanLauncher.CurrentDistance : 0;
        Services.Analytics?.RunExitedEarly(ScreenFlow.CurrentLevelIndex, "home", distance);
        Time.timeScale = 1;
        SceneManager.LoadScene("Home");
    }

    public void RetryButton()
    {
        int distance = stickmanLauncher != null ? stickmanLauncher.CurrentDistance : 0;
        Services.Analytics?.RunExitedEarly(ScreenFlow.CurrentLevelIndex, "retry", distance);
        Time.timeScale = 1;
        SceneManager.LoadScene("Level");
    }
}
