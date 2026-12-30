# Google Mobile Ads integration

## Versions
- Google Mobile Ads for Unity (`com.google.ads.mobile`) **11.8.0**, from OpenUPM (`https://package.openupm.com`, scope `com.google`), pinned in `Packages/manifest.json` and `packages-lock.json`.
- External Dependency Manager (`com.unity.external-dependency-manager`) 2.1.1, installed with the plugin.
- Android libraries resolved by EDM4U: `play-services-ads` 25.6.0, `user-messaging-platform` 4.0.0.
- Unity 6000.6.7f1, minimum API 29, target API 36.

## Steps
1. Project Settings → Package Manager: added the OpenUPM scoped registry (scope `com.google`).
2. Package Manager → My Registries → OpenUPM: installed Google Mobile Ads for Unity 11.8.0 and enabled EDM4U auto-resolution, which wrote `mainTemplate.gradle`, `settingsTemplate.gradle` and `gradleTemplate.properties`.
3. Assets → Google Mobile Ads → Settings: Google's sample Android app ID `ca-app-pub-3940256099942544~3347511713` (`GoogleMobileAdsSettings.asset`).
4. Committed `manifest.json`, `packages-lock.json`, the settings asset and the Gradle templates. A teammate pulled on a second laptop and built to a phone.
5. Wrote `IAdsService`, `AdMobAdsService` (Google's test rewarded unit `ca-app-pub-3940256099942544/5224354917`, the only file with `using GoogleMobileAds`) and `DummyAdsService` for the Editor, created in `Bootstrap`.
6. Placed the ads: Shop → COINS (`CoinShopMenu`) and the missed-bounce revive (`RoundOver`).
7. Turned off "Prompt Before Automatic Resolution" in EDM4U, and ignored the generated `GoogleMobileAds/link.xml` and `StreamingAssets/GoogleMobileAds*` files in `.gitignore`.
8. Built to a phone and checked the merged manifest; the ad SDK's entries are in [PERMISSIONS.md](PERMISSIONS.md).

## What the AI got wrong
The AI's first `AdMobAdsService` logged a line inside the reward callback before passing the reward to the main thread. `GameLog.LogDev` reads `Debug.isDebugBuild`, which Unity allows only on the main thread. On the phone the callback threw `UnityException: get_isDebugBuild can only be called from the main thread`, so Google showed "Reward granted" but the game paid 0 coins.

The doc line that fixed it, from Google's Unity quick-start (developers.google.com/admob/unity/quick-start):
> "Google Mobile Ads Unity Plugin raises ad events on a background thread." ... "If ad callbacks interact with Unity objects, like `UnityEngine`, explicitly schedule that work on the Unity main thread by using the `MobileAdsEventExecutor.ExecuteInUpdate` method."

Every Google callback now only adds an action to a queue, and `Update()` runs it on the main thread, logging included.
