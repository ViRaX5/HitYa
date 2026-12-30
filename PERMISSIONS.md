# HitYa — Android Permissions

This document lists every `<uses-permission>` present in HitYa's final merged Android manifest (`Library/Bee/Android/Prj/IL2CPP/Gradle/launcher/build/intermediates/merged_manifests/.../AndroidManifest.xml`), who added it (verified via Gradle's `manifest-merger-*-report.txt`), and why it is present.

---

## Merged Manifest Permissions

| Permission | Kind | Added By | Why |
| :--- | :--- | :--- | :--- |
| `android.permission.VIBRATE` | Install-time | **Our game** (`HitYa/Assets/Plugins/Android/AndroidManifest.xml`, merged through `:unityLibrary`) | Required by `AndroidHaptics` (`IHapticService`) to play native `VibrationEffect` cues through Android's `Vibrator` via JNI. |
| `android.permission.INTERNET` | Install-time | **Unity** (`:unityLibrary`), also declared by the **Google Mobile Ads SDK** (`play-services-ads-api:25.6.0`) | Required for Unity Gaming Services network requests (Authentication, Cloud Save, Remote Config, and Analytics) and for downloading ads. |
| `android.permission.ACCESS_NETWORK_STATE` | Install-time | **Unity** (`:unityLibrary`), also declared by the **Google Mobile Ads SDK** (`play-services-ads-api:25.6.0`) | Used by Unity / UGS and the ad SDK to check whether the device has an active network connection. |
| `com.google.android.gms.permission.AD_ID` | Install-time | **Google Mobile Ads SDK** (`com.google.ads.mobile` 11.8.0 → `play-services-ads-api:25.6.0`) | Lets the ad SDK read the Google Advertising ID for ad serving, frequency capping and measurement. Has to be declared in Google Play's Data safety form. |
| `android.permission.ACCESS_ADSERVICES_AD_ID` | Install-time | **Google Mobile Ads SDK** (`play-services-ads-api:25.6.0`) | Access to the Advertising ID through Android's Privacy Sandbox AdServices API (Android 13+). |
| `android.permission.ACCESS_ADSERVICES_ATTRIBUTION` | Install-time | **Google Mobile Ads SDK** (`play-services-ads-api:25.6.0`) | Privacy Sandbox Attribution Reporting, to measure ad conversions. |
| `android.permission.ACCESS_ADSERVICES_TOPICS` | Install-time | **Google Mobile Ads SDK** (`play-services-ads-api:25.6.0`) | Privacy Sandbox Topics API, for interest-based ad selection. |
| `android.permission.WAKE_LOCK` | Install-time | **Google Mobile Ads SDK**, through its dependencies (`play-services-measurement-sdk-api:20.1.2`, `androidx.work:work-runtime:2.7.0`) | Keeps the CPU awake for a moment while background ad measurement and WorkManager tasks finish. |
| `android.permission.FOREGROUND_SERVICE` | Install-time | **Google Mobile Ads SDK**, through its dependency `androidx.work:work-runtime:2.7.0` | Used by AndroidX WorkManager for expedited background work. |
| `android.permission.POST_NOTIFICATIONS` | Runtime (Android 13+) | **Mobile Notifications** (`com.unity.mobile.notifications` 2.5.0, merged through `:unityLibrary:mobilenotifications.androidlib`) | Required to show the return reminder on Android 13 and newer. The game asks for it only after the player taps YES on our own "Want a reminder?" question, and the player can refuse. |
| `com.ViRaXGames.HitYa.DYNAMIC_RECEIVER_NOT_EXPORTED_PERMISSION` | Signature (internal) | **AndroidX Core** (`androidx.core:core:1.10.1`, pulled in by Unity 6 GameActivity and the ad SDK's dependencies) | Internal signature-level permission used by AndroidX Core on Android 13+ when registering non-exported dynamic broadcast receivers. Not shown to users. |

---

## Other entries the ad SDK adds

- `<meta-data>` `com.google.android.gms.ads.APPLICATION_ID`: Google's sample app ID from `GoogleMobileAdsSettings.asset`, added by `:unityLibrary:GoogleMobileAdsPlugin.androidlib`. Without it the app closes at launch.
- `com.google.android.gms.ads.AdActivity`: the full-screen activity that shows the rewarded ad over the game, plus the SDK's `MobileAdsInitProvider` provider and `AdService` service (`play-services-ads-api:25.6.0`).
- `<queries>` entries (`play-services-ads-api:25.6.0`) so the SDK can open web pages, Custom Tabs and the Play Store when the player taps an ad.

---

> **Checked on 23-12-2026** in the merged manifest and the merger report of a Development Build. The return reminder uses inexact scheduling and is not restored after a phone restart, so the manifest has no `SCHEDULE_EXACT_ALARM`, `USE_EXACT_ALARM` or `RECEIVE_BOOT_COMPLETED`.
>
> **Checked again on 30-12-2026** after adding Google Mobile Ads 11.8.0, in `manifest-merger-debug-report.txt` of a Development Build. WorkManager declares `RECEIVE_BOOT_COMPLETED`, but the ad SDK's own manifest removes it (`tools:node="remove"`), so it is still not in the final manifest.
