using System;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;

// Attached to the stickman alongside Launcher. Handles the timed perfect-bounce window,
// visual flash, optional haptic cue, and rapid-tap anti-spam check.
[RequireComponent(typeof(Launcher))]
[RequireComponent(typeof(Rigidbody2D))]
[RequireComponent(typeof(Collider2D))]
public class PerfectBounce : MonoBehaviour
{
    [Header("References")]
    [SerializeField] Collider2D groundCollider;

    [Header("Timing Window")]
    [SerializeField] float preLandingWindow = 0.15f;     // seconds before ground touch
    [SerializeField] float postLandingWindow = 0.10f;    // seconds after ground touch (combined = 0.25s)
    [SerializeField] float minAirTimeBeforeArming = 0.15f;
    [SerializeField] float minFallSpeed = 1.0f;
    [SerializeField] bool consumeAttemptOnMiss = true;    // a miss ends the run; the bounces left stay for the next one

    [Header("Anti-Spam")]
    [SerializeField] float antiSpamLeadTime = 0.40f;     // starts watching this long before window opens
    [SerializeField] int spamTapThreshold = 3;           // 3+ rapid taps within spamTapInterval trigger block (2 taps allowed)
    [SerializeField] float spamTapInterval = 0.35f;
    [SerializeField] float spamConfirmDelay = 0.16f;     // sliding hold after each buffered tap to catch rapid 3-tap mashing

    [Header("Bounce Strength")]
    [SerializeField] bool includeBatBonusInBounce = true;

    [Header("Fallback Config (used if Services.Config is unavailable)")]
    [SerializeField] int fallbackMaxBounces = 1;
    [SerializeField] float fallbackAngleSpread = 15f;    // random angle in [45 - spread, 45 + spread]
    [SerializeField] float fallbackFlatPower = 15f;
    [SerializeField] float fallbackInitialPowerPercent = 60f;

    [Header("Visual Flash")]
    [SerializeField] Color flashColor = new Color(1f, 0.88f, 0.15f, 1f);
    [SerializeField] Color flashPeakColor = new Color(1f, 0.98f, 0.75f, 1f);
    [SerializeField] float flashSpeed = 16f;
    [SerializeField] float glowBaseScale = 1.0f;
    [SerializeField] float glowPulseScale = 1.3f;
    [SerializeField] float flashScalePop = 1.2f;         // set to 1 to disable stickman scale pop

    [Header("Haptics (Android)")]
    [SerializeField] int hapticAmplitude = 100;          // 1-255, gentle hum so spam error (255) stands out clearly

    private const float IdealBounceAngle = 45f;

    private Launcher launcher;
    private Rigidbody2D rb;
    private Collider2D stickmanCollider;
    private Transform visualTransform;
    private Vector3 originalVisualScale = Vector3.one;
    private SpriteRenderer glowRenderer;
    private Texture2D glowTexture;
    private Sprite glowSprite;
    private Material glowMaterial;

    // Optional runtime overrides so future Shop/Upgrade systems can adjust stats directly.
    private int? maxBouncesOverride;
    private float? angleSpreadOverride;
    private float? flatPowerOverride;
    private float? initialPowerPercentOverride;

    private int attemptsRemaining;
    private int runFreeBounces;
    private int bounceAttemptCount;
    private float lastLaunchOrBounceTime;
    private int launchFrame = -1;

    private bool isInGuardZone;
    private bool isWindowOpen;
    private bool isInPostLanding;
    private float postLandingTimer;
    private bool bounceBuffered;
    private float lastBufferedTapTime = -10f;
    private bool hasTouchedGround;
    private bool isBlockedBySpam;
    private int guardZoneTapCount;
    private float lastGuardTapTime = -10f;
    private bool hapticTriggeredForLanding;
    private bool hapticActiveForLanding;
    private bool isFlashing;

    public event Action<float, float> OnPerfectBounce;   // (bounceAngleDegrees, bounceSpeed)
    public event Action OnTimingWindowOpened;            // raised when the glow & haptic window starts
    public bool TutorialFreezeMode { get; set; }         // holds the bounce window open while the tutorial pauses time

    public int MaxBounces
    {
        get
        {
            if (maxBouncesOverride.HasValue) return Mathf.Max(0, maxBouncesOverride.Value);
            EconomyConfig economy = Services.Config?.Economy;
            int free = FreeBounces;
            if (ScreenFlow.IsTutorialRun || economy == null) return free;
            return Mathf.Max(free, Mathf.Min(free + BounceCatalog.BouncesLeft, economy.perfectBounceRunLimit));
        }
        set => maxBouncesOverride = Mathf.Max(0, value);
    }

    // Bounces of a run that don't use up the ones bought in the Shop
    private int FreeBounces
    {
        get
        {
            if (maxBouncesOverride.HasValue) return Mathf.Max(0, maxBouncesOverride.Value);
            EconomyConfig economy = Services.Config?.Economy;
            int free = Mathf.Max(0, economy != null ? economy.perfectBounceMaxCount : fallbackMaxBounces);
            return ScreenFlow.IsTutorialRun ? Mathf.Max(1, free) : free;     // the tutorial teaches the bounce before it can be bought
        }
    }

    public float AngleSpread
    {
        get
        {
            if (angleSpreadOverride.HasValue) return Mathf.Clamp(angleSpreadOverride.Value, 0f, 45f);
            EconomyConfig economy = Services.Config?.Economy;
            return Mathf.Clamp(economy != null ? economy.perfectBounceAngleSpread : fallbackAngleSpread, 0f, 45f);
        }
        set => angleSpreadOverride = Mathf.Clamp(value, 0f, 45f);
    }

    public float FlatPower
    {
        get
        {
            if (flatPowerOverride.HasValue) return Mathf.Max(0f, flatPowerOverride.Value);
            EconomyConfig economy = Services.Config?.Economy;
            return Mathf.Max(0f, economy != null ? economy.perfectBounceFlatPower : fallbackFlatPower);
        }
        set => flatPowerOverride = Mathf.Max(0f, value);
    }

    public float InitialPowerPercent
    {
        get
        {
            if (initialPowerPercentOverride.HasValue) return Mathf.Max(0f, initialPowerPercentOverride.Value);
            EconomyConfig economy = Services.Config?.Economy;
            return Mathf.Max(0f, economy != null ? economy.perfectBounceInitialPowerPercent : fallbackInitialPowerPercent);
        }
        set => initialPowerPercentOverride = Mathf.Max(0f, value);
    }

    public bool IncludeBatBonusInBounce
    {
        get => includeBatBonusInBounce;
        set => includeBatBonusInBounce = value;
    }

    public int AttemptsRemaining => attemptsRemaining;
    public int SuccessfulBounces { get; private set; }
    public int RunBounces { get; private set; }          // how many bounces this run started with

    void Awake()
    {
        launcher = GetComponent<Launcher>();
        rb = GetComponent<Rigidbody2D>();
        stickmanCollider = GetComponent<Collider2D>();
        SetupFlashVisual();
    }

    void OnDestroy()
    {
        if (glowSprite != null) Destroy(glowSprite);
        if (glowTexture != null) Destroy(glowTexture);
        if (glowMaterial != null) Destroy(glowMaterial);
    }

    void OnEnable()
    {
        if (launcher != null)
        {
            launcher.OnLaunched += HandleLaunched;
            launcher.OnLanded += HandleRunEnded;
        }
    }

    void OnDisable()
    {
        if (launcher != null)
        {
            launcher.OnLaunched -= HandleLaunched;
            launcher.OnLanded -= HandleRunEnded;
        }

        StopWindowHaptic();
        StopFlash();
    }

    void Update()
    {
        if (launcher == null || !launcher.IsFlying)
        {
            return;
        }

        if (TutorialFreezeMode)
        {
            UpdateFlashVisual();
            return;
        }

        if (Time.timeScale <= 0f || attemptsRemaining <= 0)
        {
            return;
        }

        UpdateWindowState();
        HandleTapInput();
        TryExecuteBufferedBounce();
        UpdateFlashVisual();
    }

    void OnCollisionEnter2D(Collision2D collision)
    {
        if (launcher == null || !launcher.IsFlying) return;
        if (groundCollider == null || collision.collider != groundCollider) return;
        if (Time.time - lastLaunchOrBounceTime < minAirTimeBeforeArming) return;
        if (attemptsRemaining <= 0) return;

        if (isBlockedBySpam)
        {
            FinishLandingWithoutBounce();
            return;
        }

        hasTouchedGround = true;

        if (bounceBuffered)
        {
            if (Time.time - lastBufferedTapTime >= spamConfirmDelay)
            {
                ExecutePerfectBounce();
            }
            else
            {
                isInPostLanding = true;
                isInGuardZone = true;
            }
            return;
        }

        // If the stickman hits the ground cleanly while falling, enter the post-landing grace window.
        if (!isInPostLanding)
        {
            bool fastEnoughImpact = collision.relativeVelocity.y >= minFallSpeed;
            if (isWindowOpen || fastEnoughImpact)
            {
                isInPostLanding = true;
                isInGuardZone = true;
                postLandingTimer = postLandingWindow;
                OpenTimingWindow();
            }
        }
    }

    private void HandleLaunched()
    {
        if (glowRenderer == null)
        {
            SetupFlashVisual();
        }

        RunBounces = MaxBounces;
        runFreeBounces = FreeBounces;
        attemptsRemaining = RunBounces;
        bounceAttemptCount = 0;
        SuccessfulBounces = 0;
        lastLaunchOrBounceTime = Time.time;
        launchFrame = Time.frameCount;
        ResetLandingState();
    }

    private void HandleRunEnded(int finalDistance)
    {
        ResetLandingState();
    }

    private void UpdateWindowState()
    {
        // Pause post-landing expiration while a valid tap is waiting out spamConfirmDelay.
        if (bounceBuffered && !isBlockedBySpam) return;

        if (isInPostLanding)
        {
            postLandingTimer -= Time.deltaTime;
            if (postLandingTimer <= 0f)
            {
                FinishLandingWithoutBounce();
            }
            return;
        }

        if (groundCollider == null) return;
        if (Time.time - lastLaunchOrBounceTime < minAirTimeBeforeArming) return;

        // Only evaluate pre-landing time-to-impact while falling fast enough.
        if (rb.linearVelocity.y >= -minFallSpeed) return;

        float timeToImpact = ComputeTimeToImpact();
        float guardThreshold = preLandingWindow + antiSpamLeadTime;

        if (timeToImpact <= guardThreshold)
        {
            isInGuardZone = true;
        }

        if (!isBlockedBySpam && timeToImpact <= preLandingWindow)
        {
            OpenTimingWindow();
        }
    }

    private void HandleTapInput()
    {
        if (Time.frameCount == launchFrame) return;
        if (!isInGuardZone && !isWindowOpen && !bounceBuffered) return;

        int tapCountThisFrame = CountNonUiTapsThisFrame();
        if (tapCountThisFrame <= 0) return;

        float now = Time.time;
        for (int i = 0; i < tapCountThisFrame; i++)
        {
            if (guardZoneTapCount > 0 && (now - lastGuardTapTime) <= spamTapInterval)
            {
                guardZoneTapCount++;
            }
            else
            {
                guardZoneTapCount = 1;
            }

            lastGuardTapTime = now;

            if (guardZoneTapCount >= spamTapThreshold)
            {
                BlockForSpam();
                return;
            }
        }

        if (isBlockedBySpam) return;

        if (bounceBuffered)
        {
            // A 2nd tap arrived while waiting: slide the confirmation delay so a 3rd spam tap is caught.
            lastBufferedTapTime = now;
            return;
        }

        if (!isWindowOpen) return;

        // First valid tap during the open window: stop the window hum immediately and start confirmation delay.
        StopWindowHaptic();
        bounceBuffered = true;
        lastBufferedTapTime = now;
    }

    private void TryExecuteBufferedBounce()
    {
        if (!bounceBuffered || isBlockedBySpam) return;
        if (!isInPostLanding && !hasTouchedGround) return;

        if ((Time.time - lastBufferedTapTime) >= spamConfirmDelay)
        {
            ExecutePerfectBounce();
        }
    }

    private void OpenTimingWindow()
    {
        if (isWindowOpen) return;

        isWindowOpen = true;
        isFlashing = true;

        if (glowRenderer != null)
        {
            glowRenderer.enabled = true;
        }

        if (!hapticTriggeredForLanding)
        {
            hapticTriggeredForLanding = true;
            TriggerHaptic();
        }

        OnTimingWindowOpened?.Invoke();
    }

    // Called by LevelTutorial when the player taps during the guided bounce freeze.
    public void ConfirmTutorialBounce()
    {
        TutorialFreezeMode = false;
        StopWindowHaptic();
        isBlockedBySpam = false;
        guardZoneTapCount = 0;

        if (isInPostLanding || hasTouchedGround)
        {
            ExecutePerfectBounce();
        }
        else
        {
            bounceBuffered = true;
            lastBufferedTapTime = Time.time - spamConfirmDelay;
        }
    }

    private void BlockForSpam()
    {
        if (isBlockedBySpam) return;

        isBlockedBySpam = true;
        bounceBuffered = false;
        isWindowOpen = false;
        StopWindowHaptic();
        StopFlash();
        Services.Haptics?.Play(Haptic.Error);

        GameLog.LogDev("[PerfectBounce] Blocked due to rapid tapping.");

        if (isInPostLanding || hasTouchedGround)
        {
            FinishLandingWithoutBounce();
        }
    }

    private void FinishLandingWithoutBounce()
    {
        bounceAttemptCount++;
        string outcome = isBlockedBySpam ? "spam_blocked" : "missed";
        int distance = launcher != null ? launcher.CurrentDistance : 0;
        if (!ScreenFlow.IsTutorialReplay)
        {
            Services.Analytics?.PerfectBounceResolved(ScreenFlow.CurrentLevelIndex, bounceAttemptCount, outcome, distance);
        }

        if (consumeAttemptOnMiss && attemptsRemaining > 0)
        {
            attemptsRemaining = 0;
        }

        ResetLandingState();
    }

    private void ExecutePerfectBounce()
    {
        attemptsRemaining = Mathf.Max(0, attemptsRemaining - 1);
        bounceAttemptCount++;
        SuccessfulBounces++;
        if (SuccessfulBounces > runFreeBounces) BounceCatalog.UseBounce();
        if (!ScreenFlow.IsTutorialReplay)
        {
            Services.Analytics?.PerfectBounceResolved(ScreenFlow.CurrentLevelIndex, bounceAttemptCount, "hit", launcher.CurrentDistance);
        }

        float spread = AngleSpread;
        float bounceAngle = UnityEngine.Random.Range(IdealBounceAngle - spread, IdealBounceAngle + spread);

        float bounceSpeed = ComputeBounceSpeed();

        lastLaunchOrBounceTime = Time.time;
        ResetLandingState();

        launcher.Bounce(bounceAngle, bounceSpeed);
        OnPerfectBounce?.Invoke(bounceAngle, bounceSpeed);

        GameLog.LogDev($"[PerfectBounce] Triggered! Angle={bounceAngle:F1}, Speed={bounceSpeed:F2}, Remaining={attemptsRemaining}");
    }

    // Launches an immediate perfect bounce after a rewarded-ad revive on Round Over.
    public void TriggerReviveBounce()
    {
        if (launcher == null) return;

        float spread = AngleSpread;
        float bounceAngle = UnityEngine.Random.Range(IdealBounceAngle - spread, IdealBounceAngle + spread);

        float bounceSpeed = ComputeBounceSpeed();

        // The ad pays for this bounce, so the ones left can be used after it
        attemptsRemaining = Mathf.Max(0, RunBounces - SuccessfulBounces);
        lastLaunchOrBounceTime = Time.time;
        ResetLandingState();

        launcher.ReviveBounce(bounceAngle, bounceSpeed);
        OnPerfectBounce?.Invoke(bounceAngle, bounceSpeed);

        GameLog.LogDev($"[PerfectBounce] Revive bounce! Angle={bounceAngle:F1}, Speed={bounceSpeed:F2}");
    }

    private float ComputeBounceSpeed()
    {
        float initialSpeed = includeBatBonusInBounce
            ? launcher.InitialLaunchSpeedWithBat
            : launcher.InitialLaunchSpeedRaw;
        float flatSpeed = FlatPower * launcher.PowerMultiplier;
        float speed = flatSpeed + (initialSpeed * (InitialPowerPercent / 100f));
        return speed * (1f + BounceCatalog.PowerBonusOwned / 100f);     // the best Power Bounce bought in the Shop
    }

    private void ResetLandingState()
    {
        isInGuardZone = false;
        isWindowOpen = false;
        isInPostLanding = false;
        postLandingTimer = 0f;
        bounceBuffered = false;
        lastBufferedTapTime = -10f;
        hasTouchedGround = false;
        isBlockedBySpam = false;
        guardZoneTapCount = 0;
        lastGuardTapTime = -10f;
        hapticTriggeredForLanding = false;
        StopWindowHaptic();
        StopFlash();
    }

    private float ComputeTimeToImpact()
    {
        float heightAboveGround = Mathf.Max(0f, stickmanCollider.bounds.min.y - groundCollider.bounds.max.y);
        if (heightAboveGround <= 0f) return 0f;

        float vDown = -rb.linearVelocity.y;
        float gravity = Mathf.Abs(Physics2D.gravity.y * rb.gravityScale);

        if (gravity > 0.0001f)
        {
            float discriminant = (vDown * vDown) + (2f * gravity * heightAboveGround);
            return (-vDown + Mathf.Sqrt(discriminant)) / gravity;
        }

        return vDown > 0.0001f ? heightAboveGround / vDown : float.MaxValue;
    }

    private int CountNonUiTapsThisFrame()
    {
        int taps = 0;

        Touchscreen touchscreen = Touchscreen.current;
        if (touchscreen != null)
        {
            var touches = touchscreen.touches;
            for (int i = 0; i < touches.Count; i++)
            {
                var touch = touches[i];
                if (touch.press.wasPressedThisFrame)
                {
                    int touchId = touch.touchId.ReadValue();
                    if (!IsPointerOverUi(touchId))
                    {
                        taps++;
                    }
                }
            }
        }

        if (taps == 0)
        {
            Mouse mouse = Mouse.current;
            if (mouse != null && mouse.leftButton.wasPressedThisFrame && !IsPointerOverUi(-1))
            {
                taps = 1;
            }
        }

        return taps;
    }

    private bool IsPointerOverUi(int pointerId)
    {
        EventSystem eventSystem = EventSystem.current;
        if (eventSystem == null) return false;

        return pointerId >= 0
            ? eventSystem.IsPointerOverGameObject(pointerId)
            : eventSystem.IsPointerOverGameObject();
    }

    private void SetupFlashVisual()
    {
        GameObject target = launcher != null && launcher.FlyingVisual != null
            ? launcher.FlyingVisual
            : gameObject;

        visualTransform = target.transform;
        originalVisualScale = visualTransform.localScale;

        SpriteRenderer referenceRenderer = target.GetComponentInChildren<SpriteRenderer>(true);

        GameObject glowObj = new GameObject("PerfectBounceGlow");
        glowObj.transform.SetParent(transform, false);
        glowObj.transform.localPosition = visualTransform != transform ? visualTransform.localPosition : Vector3.zero;
        glowObj.transform.localScale = Vector3.one * glowBaseScale;

        glowRenderer = glowObj.AddComponent<SpriteRenderer>();
        glowTexture = CreateGlowTexture(128);
        glowSprite = Sprite.Create(
            glowTexture,
            new Rect(0f, 0f, glowTexture.width, glowTexture.height),
            new Vector2(0.5f, 0.5f),
            32f
        );
        glowRenderer.sprite = glowSprite;

        Shader unlitShader = Shader.Find("Universal Render Pipeline/2D/Sprite-Unlit-Default");
        if (unlitShader == null)
        {
            unlitShader = Shader.Find("Sprites/Default");
        }
        if (unlitShader != null)
        {
            glowMaterial = new Material(unlitShader);
            glowRenderer.material = glowMaterial;
        }

        if (referenceRenderer != null)
        {
            glowRenderer.sortingLayerID = referenceRenderer.sortingLayerID;
            glowRenderer.sortingOrder = referenceRenderer.sortingOrder - 1;
        }

        glowRenderer.color = flashColor;
        glowRenderer.enabled = false;
    }

    private Texture2D CreateGlowTexture(int size)
    {
        Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
        tex.wrapMode = TextureWrapMode.Clamp;
        tex.filterMode = FilterMode.Bilinear;

        Color[] pixels = new Color[size * size];
        float half = (size - 1) * 0.5f;

        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                float dx = (x - half) / half;
                float dy = (y - half) / half;
                float r = Mathf.Sqrt(dx * dx + dy * dy);

                // Soft glowing backdrop + crisp bright outer ring for strong contrast behind black line art.
                float core = Mathf.Pow(Mathf.Clamp01(1f - (r / 0.85f)), 1.5f) * 0.78f;
                float ring = Mathf.Clamp01(1f - Mathf.Abs(r - 0.80f) / 0.14f);
                ring *= ring;

                float alpha = Mathf.Clamp01(Mathf.Max(core, ring));
                pixels[y * size + x] = new Color(1f, 1f, 1f, alpha);
            }
        }

        tex.SetPixels(pixels);
        tex.Apply(false, true);
        return tex;
    }

    private void UpdateFlashVisual()
    {
        if (!isFlashing) return;

        float t = Mathf.PingPong(Time.unscaledTime * flashSpeed, 1f);

        if (glowRenderer != null)
        {
            glowRenderer.enabled = true;
            glowRenderer.color = Color.Lerp(flashColor, flashPeakColor, t);
            float scale = Mathf.Lerp(glowBaseScale, glowPulseScale, t);
            glowRenderer.transform.localScale = Vector3.one * scale;
        }

        if (visualTransform != null && !Mathf.Approximately(flashScalePop, 1f))
        {
            float pop = Mathf.Lerp(1f, flashScalePop, t);
            visualTransform.localScale = originalVisualScale * pop;
        }
    }

    private void StopFlash()
    {
        if (!isFlashing) return;

        isFlashing = false;

        if (glowRenderer != null)
        {
            glowRenderer.enabled = false;
            glowRenderer.transform.localScale = Vector3.one * glowBaseScale;
        }

        if (visualTransform != null)
        {
            visualTransform.localScale = originalVisualScale;
        }
    }

    private void TriggerHaptic()
    {
        int windowDurationMs = Mathf.Max(1, Mathf.RoundToInt((preLandingWindow + postLandingWindow) * 1000f));
        hapticActiveForLanding = true;
        Services.Haptics?.PlayHold(windowDurationMs, hapticAmplitude);
    }

    private void StopWindowHaptic()
    {
        if (!hapticActiveForLanding) return;

        hapticActiveForLanding = false;
        Services.Haptics?.Stop();
    }
}
