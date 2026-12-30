using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.Splines;
using UnityEngine.UI;

// Drives the guided first-time tutorial (and Settings tutorial replay) inside the Level scene.
// Self-disables on normal runs so regular gameplay has zero overhead.
public class LevelTutorial : MonoBehaviour
{
    private enum Step
    {
        Inactive,
        AimAngle,
        SetPower,
        WaitingForBounce,
        BounceSlowMo,
        BounceFrozen,
        PostBounceFlight,
        RoundOverShopGuide,
        ReplayComplete
    }

    [Header("Scene References")]
    [SerializeField] ButtonClickHandler buttonClickHandler;
    [SerializeField] Launcher stickmanLauncher;
    [SerializeField] PerfectBounce perfectBounce;
    [SerializeField] RoundOver roundOver;
    [SerializeField] GameObject pauseButton;
    [SerializeField] PauseMenu pauseMenu;               // the tutorial doesn't change the time speed while it's open
    [SerializeField] Transform roundOverShopButton;
    [SerializeField] RectTransform uiParent;            // SafeAreaFitter in Level Canvas
    [SerializeField] TMP_FontAsset fontAsset;           // LilitaOne SDF
    [SerializeField] Sprite buttonSprite;               // buttonOrange_0 for the Replay Complete button

    [Header("Slow-Mo Tuning")]
    [SerializeField] float gaugeSlowMoScale = 0.22f;
    [SerializeField] float bounceSlowMoDuration = 0.25f;
    [SerializeField] float bounceReadGuardSeconds = 0.25f;
    [SerializeField] float highlightPulseSpeed = 5f;
    [SerializeField] float highlightPulseScale = 1.09f;

    [Header("Tutorial Text")]
    [SerializeField] string anglePrompt = "Aim your angle!\nTap SET in the green middle for the best arc.";
    [SerializeField] string powerPrompt = "Now set your power!\nTap HIT in the green top for max strength.";
    [SerializeField] string bouncePrompt = "Tap anywhere while glowing for a PERFECT BOUNCE!\nDon't spam — rapid taps cancel it.";
    [SerializeField] string shopPrompt = "Keep playing to unlock more bats, skins, skills, and new maps!\nTap Shop to see what you can unlock.";
    [SerializeField] string replayDonePrompt = "Tutorial complete!\nReady to hit the stickman?";

    private Step step = Step.Inactive;
    private bool angleWentDown;
    private bool powerWentDown;
    private float slowMoTimer;
    private float freezeTimer;

    private GameObject bannerRoot;
    private RectTransform bannerRect;
    private TMP_Text bannerText;
    private GameObject replayDoneRoot;

    private Transform hitButtonTransform;
    private Vector3 hitButtonBaseScale = Vector3.one;
    private Vector3 shopButtonBaseScale = Vector3.one;

    void Start()
    {
        if (!ScreenFlow.IsTutorialRun)
        {
            enabled = false;
            return;
        }

        if (pauseMenu == null)
        {
            pauseMenu = FindAnyObjectByType<PauseMenu>();
        }

        if (buttonClickHandler != null && buttonClickHandler.HitButtonObject != null)
        {
            hitButtonTransform = buttonClickHandler.HitButtonObject.transform;
            hitButtonBaseScale = hitButtonTransform.localScale;
        }

        if (roundOverShopButton != null)
        {
            shopButtonBaseScale = roundOverShopButton.localScale;
        }

        BuildTutorialUi();

        if (buttonClickHandler != null)
        {
            buttonClickHandler.OnAngleSet += HandleAngleSet;
            buttonClickHandler.OnHitPressed += HandleHitPressed;
        }
        if (perfectBounce != null)
        {
            perfectBounce.OnTimingWindowOpened += HandleBounceWindowOpened;
        }
        if (stickmanLauncher != null)
        {
            stickmanLauncher.OnLanded += HandleStickmanLanded;
        }
        if (roundOver != null)
        {
            roundOver.OnRoundOverShown += HandleRoundOverShown;
        }

        if (pauseButton != null)
        {
            pauseButton.SetActive(false);
        }

        angleWentDown = false;
        step = Step.AimAngle;
        ShowBanner(anglePrompt, 420f);
    }

    void OnDisable()
    {
        if (buttonClickHandler != null)
        {
            buttonClickHandler.OnAngleSet -= HandleAngleSet;
            buttonClickHandler.OnHitPressed -= HandleHitPressed;
        }
        if (perfectBounce != null)
        {
            perfectBounce.OnTimingWindowOpened -= HandleBounceWindowOpened;
            perfectBounce.TutorialFreezeMode = false;
        }
        if (stickmanLauncher != null)
        {
            stickmanLauncher.OnLanded -= HandleStickmanLanded;
        }
        if (roundOver != null)
        {
            roundOver.OnRoundOverShown -= HandleRoundOverShown;
        }

        RestoreHighlightScales();

        if (step != Step.Inactive && step != Step.RoundOverShopGuide)
        {
            Time.timeScale = 1f;
        }
    }

    void Update()
    {
        // Leaving the app opens the pause menu: keep time stopped until the player taps Resume
        if (pauseMenu != null && pauseMenu.IsOpen) return;

        switch (step)
        {
            case Step.AimAngle:
                UpdateAngleStep();
                PulseTransform(hitButtonTransform, hitButtonBaseScale);
                break;

            case Step.SetPower:
                UpdatePowerStep();
                PulseTransform(hitButtonTransform, hitButtonBaseScale);
                break;

            case Step.BounceSlowMo:
                UpdateBounceSlowMo();
                break;

            case Step.BounceFrozen:
                UpdateBounceFrozen();
                break;

            case Step.RoundOverShopGuide:
                PulseTransform(roundOverShopButton, shopButtonBaseScale);
                break;
        }
    }

    private void UpdateAngleStep()
    {
        SplineAnimate arrow = buttonClickHandler != null ? buttonClickHandler.AngleArrow : null;
        if (arrow == null) return;

        float t = arrow.NormalizedTime;

        // AngleArrow starts at the top (0) and sweeps down (0 -> 1) first.
        // Let it go all the way down first, then slow-mo and pause in the green middle (0.5) on the way back up.
        if (!angleWentDown)
        {
            Time.timeScale = 1f;
            if (t >= 0.96f)
            {
                angleWentDown = true;
            }
            return;
        }

        if (t >= 0.47f && t <= 0.53f)
        {
            Time.timeScale = 0f;
        }
        else if (t >= 0.32f && t <= 0.68f)
        {
            Time.timeScale = gaugeSlowMoScale;
        }
        else
        {
            Time.timeScale = 1f;
        }
    }

    private void UpdatePowerStep()
    {
        SplineAnimate arrow = buttonClickHandler != null ? buttonClickHandler.PowerArrow : null;
        if (arrow == null) return;

        float t = arrow.NormalizedTime;

        // PowerArrow starts at the top (0) and sweeps down (0 -> 1) first.
        // Let it go down cleanly, then slow-mo and pause as it rises back into the top green zone.
        if (!powerWentDown)
        {
            Time.timeScale = 1f;
            if (t >= 0.72f)
            {
                powerWentDown = true;
            }
            return;
        }

        if (t <= 0.07f)
        {
            Time.timeScale = 0f;
        }
        else if (t <= 0.36f)
        {
            Time.timeScale = gaugeSlowMoScale;
        }
        else
        {
            Time.timeScale = 1f;
        }
    }

    private void UpdateBounceSlowMo()
    {
        slowMoTimer += Time.unscaledDeltaTime;
        float progress = bounceSlowMoDuration > 0f ? Mathf.Clamp01(slowMoTimer / bounceSlowMoDuration) : 1f;
        Time.timeScale = Mathf.Lerp(1f, 0f, progress);

        if (progress >= 1f)
        {
            Time.timeScale = 0f;
            freezeTimer = 0f;
            step = Step.BounceFrozen;
        }
    }

    private void UpdateBounceFrozen()
    {
        freezeTimer += Time.unscaledDeltaTime;
        if (freezeTimer < bounceReadGuardSeconds) return;

        if (WasNonUiScreenTapped())
        {
            HideBanner();
            Time.timeScale = 1f;
            step = Step.PostBounceFlight;

            if (perfectBounce != null)
            {
                perfectBounce.ConfirmTutorialBounce();
            }

            MarkFirstTutorialDone();
        }
    }

    private void HandleAngleSet()
    {
        if (step != Step.AimAngle) return;

        Time.timeScale = 1f;
        powerWentDown = false;
        step = Step.SetPower;
        ShowBanner(powerPrompt, 420f);
    }

    private void HandleHitPressed()
    {
        if (step != Step.SetPower && step != Step.AimAngle) return;

        Time.timeScale = 1f;
        RestoreHighlightScales();
        HideBanner();
        step = Step.WaitingForBounce;
    }

    private void HandleBounceWindowOpened()
    {
        if (step != Step.WaitingForBounce) return;

        if (perfectBounce != null)
        {
            perfectBounce.TutorialFreezeMode = true;
        }

        slowMoTimer = 0f;
        step = Step.BounceSlowMo;
        ShowBanner(bouncePrompt, 420f);
    }

    private void HandleStickmanLanded(int finalDistance)
    {
        if (step == Step.Inactive) return;

        // No Time.timeScale here: Round Over already stopped time, and the replay stops it below
        if (perfectBounce != null)
        {
            perfectBounce.TutorialFreezeMode = false;
        }

        if (ScreenFlow.IsTutorialReplay)
        {
            HideBanner();
            ScreenFlow.IsTutorialRun = false;
            ScreenFlow.IsTutorialReplay = false;
            Time.timeScale = 0f;
            step = Step.ReplayComplete;
            if (replayDoneRoot != null)
            {
                replayDoneRoot.SetActive(true);
            }
            return;
        }

        MarkFirstTutorialDone();
    }

    private void HandleRoundOverShown()
    {
        if (ScreenFlow.IsTutorialReplay || !ScreenFlow.IsTutorialRun) return;

        step = Step.RoundOverShopGuide;
        ShowBanner(shopPrompt, -640f);
    }

    private void MarkFirstTutorialDone()
    {
        if (ScreenFlow.IsTutorialReplay || Services.Settings == null) return;

        if (!Services.Settings.TutorialCompleted)
        {
            Services.Settings.TutorialCompleted = true;
            _ = Services.Save?.PushAsync();
        }
    }

    private void OnBackToHomeClicked()
    {
        Services.Haptics?.Play(Haptic.Tick);
        ScreenFlow.IsTutorialRun = false;
        ScreenFlow.IsTutorialReplay = false;
        Time.timeScale = 1f;
        SceneManager.LoadScene("Home");
    }

    private void ShowBanner(string message, float anchoredY)
    {
        if (bannerRoot == null || bannerText == null) return;

        bannerText.text = message;
        bannerRect.anchoredPosition = new Vector2(0f, anchoredY);
        bannerRoot.transform.SetAsLastSibling();
        bannerRoot.SetActive(true);
    }

    private void HideBanner()
    {
        if (bannerRoot != null)
        {
            bannerRoot.SetActive(false);
        }
    }

    private void PulseTransform(Transform target, Vector3 baseScale)
    {
        if (target == null || !target.gameObject.activeInHierarchy) return;

        float pulse = 1f + (highlightPulseScale - 1f) * (0.5f + 0.5f * Mathf.Sin(Time.unscaledTime * highlightPulseSpeed));
        target.localScale = baseScale * pulse;
    }

    private void RestoreHighlightScales()
    {
        if (hitButtonTransform != null) hitButtonTransform.localScale = hitButtonBaseScale;
        if (roundOverShopButton != null) roundOverShopButton.localScale = shopButtonBaseScale;
    }

    private bool WasNonUiScreenTapped()
    {
        Touchscreen touchscreen = Touchscreen.current;
        if (touchscreen != null)
        {
            var touches = touchscreen.touches;
            for (int i = 0; i < touches.Count; i++)
            {
                var touch = touches[i];
                if (touch.press.wasPressedThisFrame && !IsPointerOverUi(touch.touchId.ReadValue()))
                {
                    return true;
                }
            }
        }

        Mouse mouse = Mouse.current;
        return mouse != null && mouse.leftButton.wasPressedThisFrame && !IsPointerOverUi(-1);
    }

    private bool IsPointerOverUi(int pointerId)
    {
        EventSystem eventSystem = EventSystem.current;
        if (eventSystem == null) return false;

        return pointerId >= 0
            ? eventSystem.IsPointerOverGameObject(pointerId)
            : eventSystem.IsPointerOverGameObject();
    }

    private void BuildTutorialUi()
    {
        if (uiParent == null) return;

        // 1. Non-blocking floating tutorial prompt banner (sits above RoundOver & gameplay UI).
        bannerRoot = new GameObject("TutorialBanner", typeof(RectTransform), typeof(Canvas), typeof(Image));
        bannerRect = bannerRoot.GetComponent<RectTransform>();
        bannerRect.SetParent(uiParent, false);
        bannerRect.anchorMin = new Vector2(0.5f, 0.5f);
        bannerRect.anchorMax = new Vector2(0.5f, 0.5f);
        bannerRect.sizeDelta = new Vector2(900f, 220f);

        Canvas bannerCanvas = bannerRoot.GetComponent<Canvas>();
        bannerCanvas.overrideSorting = true;
        bannerCanvas.sortingOrder = 50;

        Image bannerBg = bannerRoot.GetComponent<Image>();
        bannerBg.color = new Color(0.08f, 0.12f, 0.2f, 0.9f);
        bannerBg.raycastTarget = false;

        GameObject textObj = new GameObject("PromptText", typeof(RectTransform), typeof(TextMeshProUGUI));
        RectTransform textRect = textObj.GetComponent<RectTransform>();
        textRect.SetParent(bannerRect, false);
        textRect.anchorMin = Vector2.zero;
        textRect.anchorMax = Vector2.one;
        textRect.offsetMin = new Vector2(36f, 20f);
        textRect.offsetMax = new Vector2(-36f, -20f);

        bannerText = textObj.GetComponent<TextMeshProUGUI>();
        if (fontAsset != null) bannerText.font = fontAsset;
        bannerText.fontSize = 40f;
        bannerText.alignment = TextAlignmentOptions.Center;
        bannerText.color = Color.white;
        bannerText.raycastTarget = false;
        bannerRoot.SetActive(false);

        // 2. Practice-complete overlay (shown only at the end of a Settings tutorial replay).
        // Parented to the root Canvas (outside SafeAreaFitter) so the dim background covers the full screen including notches.
        if (!ScreenFlow.IsTutorialReplay) return;

        Canvas rootCanvas = uiParent.GetComponentInParent<Canvas>();
        Transform overlayParent = rootCanvas != null ? rootCanvas.rootCanvas.transform : uiParent;

        replayDoneRoot = new GameObject("TutorialReplayComplete", typeof(RectTransform), typeof(Canvas), typeof(GraphicRaycaster), typeof(Image));
        RectTransform doneRect = replayDoneRoot.GetComponent<RectTransform>();
        doneRect.SetParent(overlayParent, false);
        doneRect.anchorMin = Vector2.zero;
        doneRect.anchorMax = Vector2.one;
        doneRect.offsetMin = Vector2.zero;
        doneRect.offsetMax = Vector2.zero;

        Canvas doneCanvas = replayDoneRoot.GetComponent<Canvas>();
        doneCanvas.overrideSorting = true;
        doneCanvas.sortingOrder = 60;

        Image dim = replayDoneRoot.GetComponent<Image>();
        dim.color = new Color(0f, 0f, 0f, 0.65f);

        GameObject cardObj = new GameObject("Card", typeof(RectTransform), typeof(Image));
        RectTransform cardRect = cardObj.GetComponent<RectTransform>();
        cardRect.SetParent(doneRect, false);
        cardRect.anchorMin = new Vector2(0.5f, 0.5f);
        cardRect.anchorMax = new Vector2(0.5f, 0.5f);
        cardRect.sizeDelta = new Vector2(820f, 440f);
        cardObj.GetComponent<Image>().color = new Color(0.1f, 0.14f, 0.24f, 0.96f);

        GameObject doneLabelObj = new GameObject("Label", typeof(RectTransform), typeof(TextMeshProUGUI));
        RectTransform doneLabelRect = doneLabelObj.GetComponent<RectTransform>();
        doneLabelRect.SetParent(cardRect, false);
        doneLabelRect.anchorMin = new Vector2(0.5f, 0.5f);
        doneLabelRect.anchorMax = new Vector2(0.5f, 0.5f);
        doneLabelRect.anchoredPosition = new Vector2(0f, 80f);
        doneLabelRect.sizeDelta = new Vector2(740f, 180f);

        TextMeshProUGUI doneLabel = doneLabelObj.GetComponent<TextMeshProUGUI>();
        if (fontAsset != null) doneLabel.font = fontAsset;
        doneLabel.text = replayDonePrompt;
        doneLabel.fontSize = 48f;
        doneLabel.alignment = TextAlignmentOptions.Center;
        doneLabel.color = Color.white;
        doneLabel.raycastTarget = false;

        GameObject homeBtnObj = new GameObject("BackToHomeButton", typeof(RectTransform), typeof(Image), typeof(Button));
        RectTransform homeBtnRect = homeBtnObj.GetComponent<RectTransform>();
        homeBtnRect.SetParent(cardRect, false);
        homeBtnRect.anchorMin = new Vector2(0.5f, 0.5f);
        homeBtnRect.anchorMax = new Vector2(0.5f, 0.5f);
        homeBtnRect.anchoredPosition = new Vector2(0f, -105f);
        homeBtnRect.sizeDelta = new Vector2(460f, 140f);

        Image btnImage = homeBtnObj.GetComponent<Image>();
        if (buttonSprite != null) btnImage.sprite = buttonSprite;
        else btnImage.color = new Color(0.95f, 0.55f, 0.12f, 1f);

        Button homeBtn = homeBtnObj.GetComponent<Button>();
        homeBtn.onClick.AddListener(OnBackToHomeClicked);

        GameObject btnLabelObj = new GameObject("Text", typeof(RectTransform), typeof(TextMeshProUGUI));
        RectTransform btnLabelRect = btnLabelObj.GetComponent<RectTransform>();
        btnLabelRect.SetParent(homeBtnRect, false);
        btnLabelRect.anchorMin = Vector2.zero;
        btnLabelRect.anchorMax = Vector2.one;
        btnLabelRect.offsetMin = Vector2.zero;
        btnLabelRect.offsetMax = Vector2.zero;

        TextMeshProUGUI btnLabel = btnLabelObj.GetComponent<TextMeshProUGUI>();
        if (fontAsset != null) btnLabel.font = fontAsset;
        btnLabel.text = "BACK TO HOME";
        btnLabel.fontSize = 44f;
        btnLabel.alignment = TextAlignmentOptions.Center;
        btnLabel.color = Color.white;
        btnLabel.raycastTarget = false;

        replayDoneRoot.SetActive(false);
    }
}
