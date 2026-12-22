# HitYa — Android Permissions

This document lists every `<uses-permission>` present in HitYa's final merged Android manifest (`Library/Bee/Android/Prj/IL2CPP/Gradle/launcher/build/intermediates/merged_manifests/.../AndroidManifest.xml`), who added it (verified via Gradle's `manifest-merger-*-report.txt`), and why it is present.

---

## Merged Manifest Permissions

| Permission | Kind | Added By | Why |
| :--- | :--- | :--- | :--- |
| `android.permission.VIBRATE` | Install-time | **Our game** (`HitYa/Assets/Plugins/Android/AndroidManifest.xml`, merged through `:unityLibrary`) | Required by `AndroidHaptics` (`IHapticService`) to play native `VibrationEffect` cues through Android's `Vibrator` via JNI. |
| `android.permission.INTERNET` | Install-time | **Unity** (`:unityLibrary`) | Required for Unity Gaming Services network requests (Authentication, Cloud Save, Remote Config, and Analytics). |
| `android.permission.ACCESS_NETWORK_STATE` | Install-time | **Unity** (`:unityLibrary`) | Used by Unity / UGS to check whether the device has an active network connection. |
| `com.ViRaXGames.HitYa.DYNAMIC_RECEIVER_NOT_EXPORTED_PERMISSION` | Signature (internal) | **AndroidX Core** (`androidx.core:core:1.9.0`, pulled in by Unity 6 GameActivity dependencies) | Internal signature-level permission used by AndroidX Core on Android 13+ when registering non-exported dynamic broadcast receivers. Not shown to users. |

---

> **Note for teammates (Mobile Notifications):** Once the Return Reminder feature (`com.unity.mobile.notifications`) is merged into `milestone-8`, run a fresh Android build, inspect `Library/Bee/Android/Prj/IL2CPP/Gradle/launcher/build/outputs/logs/manifest-merger-*-report.txt`, and append the new notification permissions (such as `android.permission.POST_NOTIFICATIONS` and any scheduling/receiver permissions added by the package) to the table above before final submission.
