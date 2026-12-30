// TutorialPrompt.cs (Assets/Scripts/Game): asks a newly logged-out or switched account on Home if they want to play the tutorial
using UnityEngine;
using UnityEngine.SceneManagement;

public class TutorialPrompt : MonoBehaviour
{
    [SerializeField] GameObject panel;       // the TutorialPromptPanel in Home, hidden at the start

    void Start()
    {
        if (!ScreenFlow.PromptTutorialOnHome) return;
        ScreenFlow.PromptTutorialOnHome = false;

        if (Services.Settings == null || Services.Settings.TutorialCompleted) return;
        if (panel != null) panel.SetActive(true);
    }

    public void Yes()                        // YES button: On Click → TutorialPrompt.Yes
    {
        Services.Haptics?.Play(Haptic.Tick);
        if (panel != null) panel.SetActive(false);

        ScreenFlow.CurrentLevelIndex = 1;
        ScreenFlow.IsTutorialRun = true;
        ScreenFlow.IsTutorialReplay = false;
        SceneManager.LoadScene("Level");
    }

    public void Skip()                       // SKIP button: On Click → TutorialPrompt.Skip
    {
        Services.Haptics?.Play(Haptic.Tick);
        if (panel != null) panel.SetActive(false);

        if (Services.Settings != null)
        {
            Services.Settings.TutorialCompleted = true;
            _ = Services.Save?.PushAsync();
        }
    }
}
