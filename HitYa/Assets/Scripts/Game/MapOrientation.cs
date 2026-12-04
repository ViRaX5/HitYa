using UnityEngine;

// Keep the world map in portrait while its canvas is active.
public class MapOrientation : MonoBehaviour
{
    ScreenOrientation previousOrientation;

    void OnEnable()
    {
        if (!Application.isMobilePlatform) return;

        previousOrientation = Screen.orientation;
        Screen.orientation = ScreenOrientation.Portrait;
    }

    void OnDisable()
    {
        if (!Application.isMobilePlatform) return;

        Screen.orientation = previousOrientation;
    }
}
