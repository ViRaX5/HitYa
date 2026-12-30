using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UnityConsent;

// The only script in the Bootstrap scene, the first scene in the Scene List.
public class Bootstrap : MonoBehaviour
{
    [SerializeField] EconomyConfig economy;        // drag the asset here
    [SerializeField] GameObject backgroundMusic;   // inactive in Bootstrap; enabled once Services.Settings is ready

    [Header("Frame Rate")]
    [SerializeField] bool enableAdaptiveFallback = true;    // here so we can turn off during profiling and testing.
    [SerializeField] int minRamMbFor60Fps = 4096;
    [SerializeField] int minCoresFor60Fps = 4;
    [SerializeField] float fallbackFpsThreshold = 45f;
    [SerializeField] float requiredSlowDuration = 4f;
    [SerializeField] float graceDuration = 2f;

    [Header("Return Reminder")]
    [SerializeField] int reminderTestSeconds = 0;   // 0 = the real 24 hours and 3 days. Set 10 to test on a phone (Development Build only)

    void Awake()
    {
        DontDestroyOnLoad(gameObject);       // Services survives every scene change

        Debug.unityLogger.logEnabled = Debug.isDebugBuild;

        ConfigureFrameRate();    // Start by checking phone specs, 30 fps for old, 60 fps for new, then monitor if 60 to make sure hardware can handle it, and revert to 30 if it cant
    }

    async void Start()
    {
        string environment = Debug.isDebugBuild ? "development" : "production";
        await BackendInit.InitializeAsync(environment);
        var configService = new OurRemoteConfigService(economy, environment);
        await configService.FetchAsync();
        Services.Config = configService;

        var saveService = new OurCloudSaveService(environment);
        await saveService.LoadAsync();
        Services.Save = saveService;
        _ = Services.Save.PushAsync();

        Services.Settings = new SettingsService(Services.Save);
#if UNITY_ANDROID && !UNITY_EDITOR
        Services.Haptics = new AndroidHaptics();
        Services.Notifications = new AndroidNotifications(Debug.isDebugBuild ? reminderTestSeconds : 0);
#else
        Services.Haptics = new LogHaptics();
        Services.Notifications = new LogNotifications(reminderTestSeconds);
#endif
        Services.Notifications.CancelAll();      // after a kill the game starts here, without OnApplicationPause(false)
        GameSystems.Coins = new CoinService(Services.Save);
        GameSystems.Gems = new GemService(Services.Save);      // gives the starting gems to a new player
        AudioListener.pause = !Services.Settings.SoundOn;    // apply the saved sound setting on start

        // Consent comes from the saved Share Data setting (on by default), changed in the settings panel
        ConsentStatus consent = Services.Settings.AnalyticsConsent ? ConsentStatus.Granted : ConsentStatus.Denied;
        EndUserConsent.SetConsentState(new ConsentState{AnalyticsIntent = consent});
        Services.Analytics = new UgsAnalyticsService();

        // Ads start once, after consent (future UMP ad-consent flow plugs in right before Initialize).
#if UNITY_ANDROID && !UNITY_EDITOR
        Services.Ads = gameObject.AddComponent<AdMobAdsService>();
#else
        Services.Ads = gameObject.AddComponent<DummyAdsService>();
#endif
        Services.Ads.Initialize();

        if (configService.LastFetchSucceeded)
        {
            Services.Analytics.ConfigAssigned(configService.LastAssignmentId, configService.Economy.metersPerCoin);
        }

        if (backgroundMusic != null)
        {
            backgroundMusic.SetActive(true);       // starts music now that Services.Settings exists (plays through the tutorial too)
        }

        GameLog.Log("Bootstrap: services ready");

        if (!Services.Settings.TutorialCompleted)
        {
            ScreenFlow.CurrentLevelIndex = 1;
            ScreenFlow.IsTutorialRun = true;
            ScreenFlow.IsTutorialReplay = false;
            SceneManager.LoadScene("Level");       // new players go straight into the guided tutorial run
        }
        else
        {
            ScreenFlow.IsTutorialRun = false;
            ScreenFlow.IsTutorialReplay = false;
            SceneManager.LoadScene("Home");        // returning players start on Home
        }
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
        bool lowSpecDevice = SystemInfo.systemMemorySize <= minRamMbFor60Fps
                         || SystemInfo.processorCount <= minCoresFor60Fps;
        bool target60 = !lowSpecDevice;

        GameLog.LogDev($"[Bootstrap] RAM={SystemInfo.systemMemorySize}MB, Cores={SystemInfo.processorCount}, ScreenHz={Screen.currentResolution.refreshRateRatio.value:F1}, Target60={target60}");

        return target60;
    }

    private void OnApplicationFocus(bool hasFocus)
    {
        if (!hasFocus)
        {
            Services.Haptics?.Stop();
            Services.Save?.SaveNow();
        }
        else if (Services.Save != null)
        {
            _ = Services.Save.PushAsync();
        }
    }

    private void OnApplicationPause(bool paused)
    {
        if (paused)
        {
            Services.Haptics?.Stop();
            Services.Save?.SaveNow();
            Services.Notifications?.ScheduleReminders();
            if (Services.Save != null)
            {
                _ = Services.Save.PushAsync();
            }
        }
        else
        {
            Services.Notifications?.CancelAll();
        }
    }

    private void OnApplicationQuit()
    {
        Services.Haptics?.Stop();
        Services.Save?.SaveNow();
        if (Services.Save != null)
        {
            _ = Services.Save.PushAsync();
        }
    }
}