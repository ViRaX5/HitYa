# HitYa — Android Permissions

This document lists every `<uses-permission>` present in HitYa's final merged Android manifest (`Library/Bee/Android/Prj/IL2CPP/Gradle/launcher/build/intermediates/merged_manifests/.../AndroidManifest.xml`), who added it (verified via Gradle's `manifest-merger-*-report.txt`), and why it is present.

---

## Merged Manifest Permissions

| Permission | Kind | Added By | Why |
| :--- | :--- | :--- | :--- |
| `android.permission.VIBRATE` | Install-time | **Our game** (`HitYa/Assets/Plugins/Android/AndroidManifest.xml`, merged through `:unityLibrary`) | Required by `AndroidHaptics` (`IHapticService`) to play native `VibrationEffect` cues through Android's `Vibrator` via JNI. |
| `android.permission.INTERNET` | Install-time | **Unity** (`:unityLibrary`) | Required for Unity Gaming Services network requests (Authentication, Cloud Save, Remote Config, and Analytics). |
| `android.permission.ACCESS_NETWORK_STATE` | Install-time | **Unity** (`:unityLibrary`) | Used by Unity / UGS to check whether the device has an active network connection. |
| `android.permission.POST_NOTIFICATIONS` | Runtime (Android 13+) | **Mobile Notifications** (`com.unity.mobile.notifications` 2.5.0, merged through `:unityLibrary:mobilenotifications.androidlib`) | Required to show the return reminder on Android 13 and newer. The game asks for it only after the player taps YES on our own "Want a reminder?" question, and the player can refuse. |
| `com.ViRaXGames.HitYa.DYNAMIC_RECEIVER_NOT_EXPORTED_PERMISSION` | Signature (internal) | **AndroidX Core** (`androidx.core:core:1.9.0`, pulled in by Unity 6 GameActivity dependencies) | Internal signature-level permission used by AndroidX Core on Android 13+ when registering non-exported dynamic broadcast receivers. Not shown to users. |

---

> **Checked on 23-12-2026** in the merged manifest and the merger report of a Development Build. The return reminder uses inexact scheduling and is not restored after a phone restart, so the manifest has no `SCHEDULE_EXACT_ALARM`, `USE_EXACT_ALARM` or `RECEIVE_BOOT_COMPLETED`.
