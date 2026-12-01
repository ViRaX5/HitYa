using System.Collections;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

// Slides Loading out and Level in while the stickman walks in place.
[RequireComponent(typeof(Camera), typeof(AudioListener))]
public class LoadingTransition : MonoBehaviour
{
    [SerializeField] Canvas loadingCanvas;
    [SerializeField] RectTransform loadingBackground;
    [SerializeField] SpriteRenderer loadingBar;
    [SerializeField] SpriteRenderer stickman;
    [SerializeField] RuntimeAnimatorController walkingController;
    [SerializeField] float minimumLoadingTime = 0.65f;
    [SerializeField] float slideDuration = 0.8f;
    [SerializeField] float walkingSpeed = 0.85f;

    private Camera loadingCamera;
    private RectTransform loadingPanel;
    private RawImage levelView;
    private Image loadingBarImage;
    private Image stickmanImage;
    private Animator stickmanAnimator;

    private Scene level;
    private Camera levelCamera;
    private Canvas levelCanvas;
    private EventSystem levelInput;
    private AudioListener levelListener;
    private GameObject levelStickman;
    private RenderTexture levelTexture;

    void Awake()
    {
        loadingCamera = GetComponent<Camera>();
        loadingCamera.cullingMask = 0;
        loadingCamera.depth = 0;
        loadingCanvas.renderMode = RenderMode.ScreenSpaceOverlay;

        loadingPanel = CreatePanel("Loading Panel", loadingCanvas.transform);
        loadingBackground.SetParent(loadingPanel, false);
        loadingBarImage = CreateSpriteImage(loadingBar, loadingPanel);

        levelView = CreatePanel("Level View", loadingCanvas.transform).gameObject.AddComponent<RawImage>();
        levelView.raycastTarget = false;
        levelView.rectTransform.anchorMin = Vector2.right;
        levelView.rectTransform.anchorMax = Vector2.one + Vector2.right;
        levelView.rectTransform.offsetMin = Vector2.zero;
        levelView.rectTransform.offsetMax = Vector2.zero;
        levelView.enabled = false;

        stickmanImage = CreateSpriteImage(stickman, loadingCanvas.transform);
        stickmanAnimator = stickman.GetComponent<Animator>();
    }

    IEnumerator Start()
    {
        Animator barAnimator = loadingBar.GetComponent<Animator>();
        barAnimator.speed = 0f;

        // Let Loading draw a frame before starting the timer and loading Level.
        yield return null;
        float shownAt = Time.unscaledTime;
        SceneManager.sceneLoaded += PrepareLevel;
        AsyncOperation load = SceneManager.LoadSceneAsync("Level", LoadSceneMode.Additive);

        while (!load.isDone || Time.unscaledTime - shownAt < minimumLoadingTime)
        {
            float timeProgress = minimumLoadingTime > 0f
                ? Mathf.Clamp01((Time.unscaledTime - shownAt) / minimumLoadingTime)
                : 1f;
            // A state hash of zero seeks within the bar's current animation.
            barAnimator.Play(0, 0, Mathf.Min(load.progress, timeProgress));
            yield return null;
        }
        barAnimator.Play(0, 0, 1f);
        SceneManager.sceneLoaded -= PrepareLevel;

        // Render the world and HUD together so the entire Level view moves as one.
        float originalPlaneDistance = levelCanvas.planeDistance;
        levelTexture = RenderTexture.GetTemporary(Screen.width, Screen.height, 24);
        levelView.texture = levelTexture;
        levelCamera.targetTexture = levelTexture;
        levelCanvas.renderMode = RenderMode.ScreenSpaceCamera;
        levelCanvas.worldCamera = levelCamera;
        levelCanvas.planeDistance = 1f;
        levelCanvas.enabled = true;
        levelCamera.enabled = true;
        levelView.enabled = true;
        stickmanAnimator.runtimeAnimatorController = walkingController;
        stickmanAnimator.speed = walkingSpeed;

        float slideStartedAt = Time.unscaledTime;
        while (Time.unscaledTime - slideStartedAt < slideDuration)
        {
            float progress = (Time.unscaledTime - slideStartedAt) / slideDuration;
            Vector2 offset = Vector2.left * (Screen.width * Mathf.SmoothStep(0f, 1f, progress));
            loadingPanel.anchoredPosition = offset;
            levelView.rectTransform.anchoredPosition = offset;
            yield return null;
        }

        loadingCanvas.enabled = false;
        loadingCamera.enabled = false;
        GetComponent<AudioListener>().enabled = false;
        ReleaseLevelTexture();
        levelCanvas.renderMode = RenderMode.ScreenSpaceOverlay;
        levelCanvas.worldCamera = null;
        levelCanvas.planeDistance = originalPlaneDistance;
        levelStickman.SetActive(true);
        levelListener.enabled = true;
        levelInput.enabled = true;
        SceneManager.SetActiveScene(level);
        SceneManager.UnloadSceneAsync(gameObject.scene);
    }

    void LateUpdate()
    {
        CopySprite(loadingBar, loadingBarImage);
        CopySprite(stickman, stickmanImage);
    }

    void OnDestroy()
    {
        SceneManager.sceneLoaded -= PrepareLevel;
        ReleaseLevelTexture();
    }

    private void PrepareLevel(Scene scene, LoadSceneMode mode)
    {
        if (scene.name != "Level") return;
        level = scene;
        GameObject[] roots = scene.GetRootGameObjects();
        levelCamera = FindRootComponent<Camera>(roots);
        levelCanvas = FindRootComponent<Canvas>(roots);
        levelInput = FindRootComponent<EventSystem>(roots);
        levelListener = levelCamera.GetComponent<AudioListener>();
        levelStickman = FindRootComponent<Launcher>(roots).AfraidVisual;

        levelCamera.enabled = false;
        levelCanvas.enabled = false;
        levelInput.enabled = false;
        levelListener.enabled = false;
        levelStickman.SetActive(false);
    }

    private void ReleaseLevelTexture()
    {
        if (levelTexture == null) return;
        if (levelCamera != null) levelCamera.targetTexture = null;
        RenderTexture.ReleaseTemporary(levelTexture);
        levelTexture = null;
    }

    private T FindRootComponent<T>(GameObject[] roots) where T : Component
    {
        foreach (GameObject root in roots)
        {
            T component = root.GetComponent<T>();
            if (component != null) return component;
        }
        return null;
    }

    private RectTransform CreatePanel(string panelName, Transform parent)
    {
        RectTransform panel = new GameObject(panelName, typeof(RectTransform)).GetComponent<RectTransform>();
        panel.SetParent(parent, false);
        panel.anchorMin = Vector2.zero;
        panel.anchorMax = Vector2.one;
        panel.offsetMin = Vector2.zero;
        panel.offsetMax = Vector2.zero;
        return panel;
    }

    private Image CreateSpriteImage(SpriteRenderer source, Transform parent)
    {
        Image image = new GameObject(source.name + " Image", typeof(Image)).GetComponent<Image>();
        image.transform.SetParent(parent, false);
        image.rectTransform.anchorMin = Vector2.zero;
        image.rectTransform.anchorMax = Vector2.zero;
        image.raycastTarget = false;
        source.forceRenderingOff = true;
        source.GetComponent<Animator>().updateMode = AnimatorUpdateMode.UnscaledTime;
        return image;
    }

    private void CopySprite(SpriteRenderer source, Image image)
    {
        Sprite sprite = source.sprite;
        Vector2 size = sprite.rect.size;
        float scale = Screen.height / (2f * loadingCamera.orthographicSize * sprite.pixelsPerUnit);
        image.sprite = sprite;
        image.rectTransform.pivot = sprite.pivot / size;
        image.rectTransform.sizeDelta = Vector2.Scale(size * scale, source.transform.lossyScale);
        image.rectTransform.anchoredPosition = loadingCamera.WorldToScreenPoint(source.transform.position);
    }
}
