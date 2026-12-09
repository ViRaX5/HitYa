using UnityEngine;
using UnityEngine.SceneManagement;

public class PauseMenu : MonoBehaviour
{

    [SerializeField] GameObject pauseMenu;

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
        Time.timeScale = 1;
        SceneManager.LoadScene("Home");
    }

    public void RetryButton()
    {
        Time.timeScale = 1;
        SceneManager.LoadScene("Level");
    }
}
