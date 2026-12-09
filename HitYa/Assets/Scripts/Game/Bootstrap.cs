using UnityEngine;
using UnityEngine.SceneManagement;

// The only script in the Bootstrap scene, the first scene in the Scene List.
public class Bootstrap : MonoBehaviour
{
    [SerializeField] EconomyConfig economy;        // drag the asset here

    [Header("Frame Rate")]
    [SerializeField] bool enableAdaptiveFallback = true;    // here so we can turn off during profiling and testing.
    [SerializeField] int minRamMbFor60Fps = 4096;
    [SerializeField] int minCoresFor60Fps = 4;
    [SerializeField] float fallbackFpsThreshold = 45f;
    [SerializeField] float requiredSlowDuration = 4f;
    [SerializeField] float graceDuration = 2f;

    void Awake()
    {
        DontDestroyOnLoad(gameObject);       // Services survives every scene change

        Debug.unityLogger.logEnabled = Debug.isDebugBuild;

        ConfigureFrameRate();    // Start by checking phone specs, 30 fps for old, 60 fps for new, then monitor if 60 to make sure hardware can handle it, and revert to 30 if it cant

        // Start every service here, in order (next follow-along)
        var progressKeys = new string[BatCatalog.Count + 1];
        progressKeys[0] = CoinService.CoinsKey;
        progressKeys[1] = BatCatalog.EquippedKey;
        for (int bat = 1; bat < BatCatalog.Count; bat++)
        {
            progressKeys[bat + 1] = BatCatalog.OwnershipKey(bat);
        }

        var save = new PlayerPrefsSaveService(progressKeys);
        Services.Save = save;
        Services.Settings = new SettingsService(Services.Save);
        GameSystems.Coins = new CoinService(Services.Save);

        AudioListener.pause = !Services.Settings.SoundOn;    // apply the saved sound setting on start

        // Bootstrap.cs: a field, and one line right after Save
        Services.Config = new ScriptableObjectConfigService(economy);   // 2 · config

        gameObject.AddComponent<ProgressSync>().Configure(save);

        GameLog.Log("Bootstrap: services ready");
        SceneManager.LoadScene("Home");      // only now: the first screen
    }

    private void ConfigureFrameRate()
    {
        QualitySettings.vSyncCount = 0;

        if (CanTarget60Fps())
        {
            Application.targetFrameRate = 60;

            // Skip runtime fallback in the Editor so compiling, pausing, or inspecting
            // the Profiler does not accidentally cap Play Mode to 30 FPS.
            if (!Application.isEditor && enableAdaptiveFallback)
            {
                AdaptiveFrameRate monitor = gameObject.AddComponent<AdaptiveFrameRate>();
                monitor.Configure(fallbackFpsThreshold, requiredSlowDuration, graceDuration);
            }
        }
        else
        {
            Application.targetFrameRate = 30;
        }
    }

    private bool CanTarget60Fps()
    {
        //double screenHz = Screen.currentResolution.refreshRateRatio.value;
        //bool lowSpecDevice = SystemInfo.systemMemorySize <= minRamMbFor60Fps
        //                     || SystemInfo.processorCount <= minCoresFor60Fps;

        //return !lowSpecDevice && screenHz >= 55.0;

        bool lowSpecDevice = SystemInfo.systemMemorySize <= minRamMbFor60Fps
                         || SystemInfo.processorCount <= minCoresFor60Fps;
        bool target60 = !lowSpecDevice;

        GameLog.LogDev($"[Bootstrap] RAM={SystemInfo.systemMemorySize}MB, Cores={SystemInfo.processorCount}, ScreenHz={Screen.currentResolution.refreshRateRatio.value:F1}, Target60={target60}");

        return target60;
    }
}
