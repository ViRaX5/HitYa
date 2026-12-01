using UnityEngine;
using UnityEngine.SceneManagement;

// Put it on an empty GameObject in each scene, e.g. one called "ScreenFlow".
public class ScreenFlow : MonoBehaviour
{
    private bool loadingLevel;

    public void Play()                     // Play button → On Click () → ScreenFlow.Play
    {
        if (loadingLevel) return;
        loadingLevel = true;
        SceneManager.LoadScene("Loading");
    }

    public void Back()                     // Back button → On Click () → ScreenFlow.Back
    {
        SceneManager.LoadScene("Home");
    }

    public void Shop()                     // Shop button on Home
    {
        SceneManager.LoadScene("Shop");
    }
}

// Both scenes must be in File → Build Profiles → Scene List. The first one opens on the phone.
