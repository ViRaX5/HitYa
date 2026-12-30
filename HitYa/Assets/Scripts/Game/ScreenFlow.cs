using UnityEngine;
using UnityEngine.SceneManagement;

// Put it on an empty GameObject in each scene, e.g. one called "ScreenFlow".
public class ScreenFlow : MonoBehaviour
{
    // Shared navigation context read by Level and Shop analytics events.
    // Update CurrentLevelIndex when adding more maps/planets on the Map screen.
    public static int CurrentLevelIndex { get; set; } = 1;
    // "home" from the Home screen, "game_over" from the round over screen. Set it in any new Shop button.
    public static string LastShopSource { get; set; } = "home";
    // True when Level should run the guided tutorial (either first launch or a replay from Settings).
    public static bool IsTutorialRun { get; set; }
    // True when replaying the tutorial from Settings (practice run: skips coins, Round Over, and gameplay analytics).
    public static bool IsTutorialReplay { get; set; }
    // True after logging out or switching accounts so Home can ask a fresh account if they want the tutorial.
    public static bool PromptTutorialOnHome { get; set; }

    private bool loadingLevel;

    public void Play()                     // Play button → On Click () → ScreenFlow.Play
    {
        Services.Haptics?.Play(Haptic.Tick);
        SceneManager.LoadScene("Map");
    }

    public void PlayValley()               // Valley planet on Map
    {
        if (loadingLevel) return;
        loadingLevel = true;
        Services.Haptics?.Play(Haptic.Tick);
        CurrentLevelIndex = 1;
        SceneManager.LoadScene("Loading");
    }

    public void Back()                     // Back button → On Click () → ScreenFlow.Back
    {
        Services.Haptics?.Play(Haptic.Tick);
        SceneManager.LoadScene("Home");
    }

    // The Shop opens on its COINS tab when this is true
    public static bool OpenShopOnCoins { get; set; }

    public void Shop()                     // Shop button on Home
    {
        Services.Haptics?.Play(Haptic.Tick);
        LastShopSource = "home";
        OpenShopOnCoins = false;
        SceneManager.LoadScene("Shop");
    }

    public void ShopCoins()                // coin and gem "+" buttons on Home
    {
        Services.Haptics?.Play(Haptic.Tick);
        LastShopSource = "home_currency";
        OpenShopOnCoins = true;
        SceneManager.LoadScene("Shop");
    }
}

// Scenes must be in File → Build Profiles → Scene List.
