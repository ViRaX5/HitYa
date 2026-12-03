using System.Diagnostics;
using Debug = UnityEngine.Debug;

public static class GameLog
{
    // Routine gameplay logs: compiled out of Android builds completely.
    [Conditional("UNITY_EDITOR")]
    public static void Log(object message)
    {
        Debug.Log(message);
    }

    // One-time device diagnostics: runs in Editor and Android Development Builds only.
    public static void LogDev(object message)
    {
        if (Debug.isDebugBuild)
            Debug.Log(message);
    }

    public static void LogWarning(object message)
    {
        if (Debug.isDebugBuild)
            Debug.LogWarning(message);
    }

    public static void LogError(object message)
    {
        Debug.LogError(message);
    }
}