using UnityEngine;
using UnityEngine.SceneManagement;

public class AdaptiveFrameRate : MonoBehaviour
{
    private const float MaxValidDelta = 0.25f; // ignore OS stalls, app switching, or long pauses

    private float slowFrameThreshold = 1f / 45f; // ~22.2 ms
    private float requiredSlowDuration = 4f;
    private float graceDuration = 2f;

    private float slowTimer = 0f;
    private float graceTimer = 0f;

    public void Configure(float fpsThreshold, float slowDuration, float loadGraceDuration)
    {
        slowFrameThreshold = 1f / Mathf.Max(1f, fpsThreshold);
        requiredSlowDuration = Mathf.Max(0.5f, slowDuration);
        graceDuration = Mathf.Max(0f, loadGraceDuration);
        ResetGracePeriod();
    }

    private void OnEnable()
    {
        ResetGracePeriod();
        SceneManager.sceneLoaded += OnSceneLoaded;
    }

    private void OnDisable()
    {
        SceneManager.sceneLoaded -= OnSceneLoaded;
    }

    private void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        ResetGracePeriod();
    }

    private void OnApplicationFocus(bool hasFocus)
    {
        if (hasFocus)
            ResetGracePeriod();
    }

    private void OnApplicationPause(bool isPaused)
    {
        if (!isPaused)
            ResetGracePeriod();
    }

    private void ResetGracePeriod()
    {
        graceTimer = graceDuration;
        slowTimer = 0f;
    }

    private void Update()
    {
        float dt = Time.unscaledDeltaTime;

        if (dt > MaxValidDelta)
            return;

        if (graceTimer > 0f)
        {
            graceTimer -= dt;
            return;
        }

        if (dt > slowFrameThreshold)
        {
            slowTimer += dt;
            if (slowTimer >= requiredSlowDuration)
            {
                CapTo30Fps();
            }
        }
        else
        {
            slowTimer = Mathf.Max(0f, slowTimer - dt * 0.5f);
        }
    }

    private void CapTo30Fps()
    {
        Application.targetFrameRate = 30;

        GameLog.LogDev("[AdaptiveFrameRate] Sustained drop below threshold — capping targetFrameRate to 30.");

        // Disable synchronously (unsubscribes immediately via OnDisable) and remove the component.
        enabled = false;
        Destroy(this);
    }
}