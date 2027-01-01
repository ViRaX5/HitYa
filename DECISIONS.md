## 31-12-2026 - Perfect Bounce items in the Shop's BOUNCE tab

Options: One-run boosters / permanent upgrades. Item amounts that add up / the best item counts. Sell bounces and strength only / also a better angle and a longer timing window.\
Chose: **Bounces are used up:** each successful bounce takes one, and the ones left stay for the next run. The First Bounce is bought once, unlocks the Perfect Bounce and gives 1 bounce. Packs of 1, 2 and 5 can be bought again and again. A run uses at most 9 (`perfectBounceRunLimit`), so saved-up bounces can't make a run endless. **Bounce speed:** Power Bounce I, II, III (+5%, +10%, +20%) are bought once, in order, and kept. Only the best one counts. The First Bounce comes before everything.\
**Strength:** a full-power bounce flies about 51 m on average. Distance grows with the square of the speed, so +5% / +10% / +20% speed give about 56 / 62 / 73 m. Even with +20% a bounce stays slower than the hit itself.\
**Prices** (all in `EconomyConfig`): the First Bounce costs 30 coins instead of 60, because it is needed to bounce at all. The packs cost 40, 70 and 150, so a bounce gets cheaper in a bigger pack, and one rewarded ad (25 coins) pays for most of a bounce. Our first prices (150, 350, 900) were for permanent items. Power Bounce I-III cost 80, 200 and 450.\
**Still to balance:** a bounce costs 30-40 coins but earns only about 5-11, so bounces are for distance, not for profit.\
**Angle and timing** are left out for now. A perfect 45° angle adds only about 5% distance on average, too little to sell alone. A longer timing window (now 0.25 seconds) would help more.\
**In Level:** a missed bounce ends the run: the stickman slides to a stop and Round Over opens. The missed bounce isn't used up. The rewarded ad gives a free bounce, and the ones left can be used after it. The Ground collider in `Level` is now 2,000 m long instead of 1,000, because 9 bounces with the best bat reach about 1,100 m. The free bounce is gone (`perfectBounceMaxCount` is 0, set it to 1 to bring it back), so players need the First Bounce. The tutorial still has 1 free bounce, so new players learn it before they buy it.\
AI: Claude read the bounce formula, calculated the distances, suggested the strengths and prices\
Who: Valeri, group decision 

## 30-12-2026 - Where the rewarded ads sit: the Shop's COINS tab and a missed-bounce revive on Round Over

Options: A forced interstitial between runs / a rewarded ad at launch / "double the run's coins" on Round Over / an optional "Watch an ad" in the Shop's COINS tab / a revive of a missed Perfect Bounce on Round Over.\
Chose: Two rewarded ads, both optional. **Shop → COINS:** "Watch an ad" pays 25 coins up to 5 times per UTC day (`adReward` and `adDailyLimit` in `EconomyConfig`, also in Remote Config). Players open this tab when they want coins for a bat, so the offer helps instead of interrupting, and the daily limit stops ad farming. **Round Over revive:** when the player missed the Perfect Bounce and an ad is ready, an orange RETRY BOUNCE button appears on Round Over, with no extra popup. Watching the ad to the end bounces the stickman again from where it stopped, once per run. The first landing's coins are added right away and the revived flight adds only the extra, so nothing is paid twice. Both buttons stay off until an ad is ready and pay only in the ad's reward callback. We left out interstitials and an ad at launch because the player can't refuse them, and "double coins" would pay 7-8 coins, less than the Shop offer.\
AI: Antigravity helped Amit build both placements and the delayed end-of-run payout on Round Over. Amit chose where the ads go and tested them on Android. Claude Code helped Noam review the ads code, find and fix the revive's coin payout, and draft this entry.\
Who: Amit (both placements), Noam (the revive coin fix, this entry)

## 30-12-2026 - A guided tutorial on the first run

Options: No tutorial / a slideshow of instructions before the first run / a guided first run in Level that slows down and stops at each step.\
Chose: A guided first run. A new player goes from Bootstrap straight into Level. At each step (the angle with SET, the power with HIT, the Perfect Bounce tap) time slows down and stops at the right moment, a banner says what to tap, and the button pulses. Players learn by doing the real controls, and the Perfect Bounce is active from the first run. The run pays coins as usual, and Round Over points to the Shop. The music now starts at the end of Bootstrap so it plays during this first run. Settings → REPLAY TUTORIAL plays the same steps as a practice run: no coins, no Round Over and no gameplay analytics, only `tutorial_replayed`, so replays don't change the economy or the funnels. After logging out to a new guest, or signing in to an account that never finished it, Home asks whether to play the tutorial. SKIP marks it as done.\
AI: Antigravity helped Amit build the tutorial steps, the slow-motion timing and the new-account prompt. Amit designed the flow and tested it. Claude Code helped Noam restyle the Replay Tutorial button and draft this entry.\
Who: Amit (the tutorial), Noam (the Replay Tutorial button, this entry)

## 25-12-2026 - Save revision counter to prevent same-second Cloud Save loss

Options: Bump `savedAtUtc` by +1 second on rapid writes / compare the live save against an in-memory snapshot after upload / add a `revision` counter to `SaveData` and upload a frozen snapshot.\
Chose: Added a `long revision` counter to `SaveData` (incremented on every local write while keeping `savedAtUtc` as real UTC seconds) and uploaded a frozen snapshot in `PushAsync`. Bumping `savedAtUtc` could push timestamps into the future if a player spammed changes and break multi-device syncing, and comparing only an in-memory snapshot wouldn't help if the app was killed before a second upload finished. With `revision` stored inside the signed save, `PushAsync` detects mid-upload edits cleanly (and triggers a follow-up push), `LoadAsync` breaks same-second ties accurately, and existing saves stay backwards-compatible.\
AI: Antigravity helped analyze the same-second race condition, compare approaches, and implement the fix in `OurCloudSaveService.cs`. I reviewed the edge cases, noticed and noted problems in the initial implementation suggested by Antigravity so it would be addressed in the final implementation and approved the final design.\
Who: Amit

## 23-12-2026 - Return reminders: when we ask and when they fire

Options: Ask for the notification permission at launch / after the first run with our own question first. One reminder 24 hours after the player leaves / two, at 24 and 48 hours / a ladder on days 1, 3 and 7.\
Chose: The first time a run ends, Round Over asks our own "Want a reminder?", and Android's permission dialog opens only after YES, because Android shows that dialog at most twice. After NOT NOW, or a no to Android's dialog, we wait 3 days before asking again. A Reminders toggle in Settings turns it on or off, and after the player turns it off there we never ask again.\
**The rule:** one reminder 24 hours after the player leaves the game and one more on day 3 (72 hours), then we stop. A time between 22:00 and 09:00 waits until 09:00. Both are cancelled when the player comes back and scheduled again when they leave, so they never show during play, never pile up, and count from the end of the last session. We chose day 3 over 48 hours to leave a quiet day between them.\
**The text:** after 24 hours, "Your daily gift is ready" / "2 gems and 3 coins are waiting in the Shop" (the amounts come from `EconomyConfig`). The gift resets every UTC day, so after 24 hours it is always true. On day 3, "The stickman is getting too comfortable" / "Come hit him!", a joke in the game's style instead of "we miss you".\
AI: Claude compared the plan with the lecture, and built `INotificationService`, the popup, the Settings toggle and the icon.\
Who: Valeri

## 23-12-2026 - Native Android haptics service and feedback levels

Options: Keep inline vibration code in scripts / use Unity's `Handheld.Vibrate()` / route all haptics through `IHapticService` using Android's `VibrationEffect` using JNI.\
Chose: Added `IHapticService` (`AndroidHaptics` on Android with the `VIBRATE` manifest permission, `LogHaptics` in the Editor), gated by `Services.Settings.HapticsOn` so the Settings toggle controls every vibration in one place and cancels active haptics on pause or focus loss. Used tiered feedback so menu taps stay subtle while key moments stand out: light ticks on UI buttons, stronger clicks on angle lock and equipping, double-clicks on purchases and rewards, power-scaled vibrations on launch, and a soft window cue contrasted with a strong error buzz on Perfect Bounce spam.\
AI: Antigravity helped come up with ideas for when to use haptics and helped with the implementation. I defined the feel, tested on Android, and guided the adjustments.\
Who: Amit

## 17-12-2026 - Gems and the daily gift in the Shop's COINS tab

Options: Sell coins directly or sell gems that players can spend on coins and boosters. Show the daily gift in a Home popup or a banner at the top of the COINS tab.\
Chose: On 16-12-2026, we added gems as the premium currency and split the COINS tab into two sections. New players get 100 gems once so they can try a coin pack.\
**GEMS** shows 100 gems for $0.99, 550 for $4.99, 1200 for $9.99 and 2600 for $19.99. The purchase buttons stay disabled until we connect a store.\
**COINS** offers coin packs (gems → coins: 70 → 100, 200 → 320, 400 → 700, 900 → 1700). Players earn coins from runs. An optional ad will give 25 coins up to 5 times per UTC day. Its button shows the reward but stays disabled until we add an ads SDK (`adsConnected` is off in `CoinShopMenu`). One-run boosters will cost 30 gems (`boosterPrice`).\
**Daily gift** was added on 17-12-2026. We placed a banner at the top of COINS to keep the gift with the other offers. It matches the Daily Deal banner on BATS. Players can claim 2 gems (`dailyGiftGems`) and 3 coins (`dailyGift`, previously 24 and unused) once per UTC day. After a claim, the button changes from CLAIM to TOMORROW.\
All these values are in `EconomyConfig`. We haven't added them to Remote Config yet.\
AI: Claude proposed the economy based on runs earning 7–8 coins and built `GemService`, the config fields and the COINS tab with Valeri. Claude also added the claim logic to `GemService` and adapted the Daily Deal banner in `CoinShopMenu` and the Shop scene.\
Who: Valeri

## 16-12-2026 - Raise bat prices for a 7-8 coin run

Options: Keep 40 × 1.35 (bats cost 40-133, all five for 398 coins, about 50 runs) / raise the base only / raise the base and the growth.\
Chose: Base 100 and growth 1.6, so bats cost 100, 160, 256, 410 and 655 (1581 coins for all five). An average run gives 7-8 coins, so the first bat takes about 13 runs and the last one about 85, and better bats earn faster through their power bonus. Changed in the EconomyConfig asset and the script defaults, and published as the same two values in Remote Config (development), which overrides the asset. Production has no Remote Config keys, so it uses the asset.\
AI: Claude read the price code and the Remote Config cache, proposed the numbers, changed the asset and the script, and published the two keys in the UGS dashboard with Valeri's OK.\
Who: Valeri

## 16-12-2026 - Game Override: more coins per run (metersPerCoin)

Options: Keep metersPerCoin at 10 for everyone / lower it to 8 for everyone / Game Override "More coins per run" in development that sets metersPerCoin to 8 for 50% of players (All Players, rollout 50%) and keeps 10 for the rest.\
Chose: The Game Override. With 8, a 100 m run pays 12 coins instead of 10, so players in the override should reach their first bat purchase sooner. Running it on half the players lets us compare both groups before changing the default. Each player's assignmentId is sent in the config_assigned event (with meters_per_coin), so every event can be split by group. Number to watch: the share of players who complete the "Core Loop - First Bat Purchase" funnel (gameStarted → item_acquired). Guard number: runs per player (level_started per player) must not drop; if faster coins make players stop playing sooner, the override is not worth it.\
AI: Claude Code walked Noam through setting up the override in the dashboard and drafted this entry from the team's plan. Antigravity helped Amit with the code.\
Who: Amit (assignment tracking and the config_assigned event in code), Noam (the Game Override in the dashboard)

## 14-12-2026 - Perfect Bounce angle and strength formula

Options: Fixed bounce angle and strength hardcoded in code / random angle around 45° with flat + percentage-of-initial-power strength stored in EconomyConfig.\
Chose: Pick the bounce angle randomly within 45° ± 15° so future Shop upgrades can narrow the spread closer to the optimal 45°. Calculate bounce strength as a flat base value plus a percentage of the initial launch power, with a playtest toggle to include or exclude the equipped bat's bonus. Store all base numbers in EconomyConfig and expose public properties on PerfectBounce so Shop upgrades can plug in cleanly.\
AI: Antigravity helped structure the config and upgrade hooks, added the fields to EconomyConfig.cs, exposed raw vs bat-boosted initial speeds in Launcher.cs, and implemented the formula in PerfectBounce.cs. I defined the formula, reviewed the code, and tested it in Play Mode.\
Who: Amit

## 14-12-2026 - Perfect Bounce attempts per run

Options: Unlimited perfect bounces per run / carry unused attempts over to later natural bounces / 1 bounce per run on the first landing only (upgradeable later).\
Chose: Start with 1 bounce per run and consume the attempt on the first landing (even on a miss or spam block). Unlimited bounces with strength tied to initial power would allow infinite flight and coin farming, while keeping max bounces in EconomyConfig (and a serialized consumeAttemptOnMiss toggle) makes it easy to expand with upgrades or revisit later.\
AI: Antigravity implemented the attempt counter and EconomyConfig max-count hook in PerfectBounce.cs. I chose the 1-bounce first-landing rule and tested it in Play Mode.\
Who: Amit

## 14-12-2026 - Perfect Bounce rapid-tap anti-spam guard zone

Options: No anti-spam protection / lock out the bounce if the player taps anywhere early during flight / monitor only rapid tapping starting shortly before the timing window opens.\ 
Chose: Watch for rapid non-UI taps only in a guard zone starting 0.1s before the bounce window opens through the end of the window (blocking/cancelling the bounce if multiple rapid taps occur). Blocking any early mid-flight tap would clash with future mid-flight interactive objects, while ignoring UI clicks keeps the Pause button from accidentally triggering a spam lockout.\
AI: Antigravity helped refine the edge cases (cancelling a buffered mid-air bounce on mashing and ignoring UI/touch pointers via EventSystem) and implemented the check in PerfectBounce.cs. I defined the anti-spam timing behavior and tested it in Play Mode.\
Who: Amit

## 14-12-2026 - Perfect Bounce timing window calculation

Options: Trigger by fixed height above ground / trigger only before touching the ground / 250ms time-to-impact window spanning both pre-landing and post-landing.\ 
Chose: Calculate exact time-to-impact from collider height, downward velocity, and gravity so the player gets a consistent 250ms reaction window (150ms before touching the ground + 100ms post-landing grace) regardless of fall height or speed. A fixed-height trigger would shrink to only a few frames on fast high-altitude falls.\
AI: Antigravity implemented the pre- and post-landing window state machine in PerfectBounce.cs. I chose the 250ms combined window and tested the timing feel in Play Mode.\
Who: Amit

## 14-12-2026 - Perfect Bounce launch timing on tap

Options: Always bounce immediately mid-air on tap / buffer mid-air taps until ground contact and fire post-landing taps immediately.\ 
Chose: If the player taps cleanly while still in the air during the pre-landing window, buffer the bounce and launch the stickman the instant he touches Ground so it looks and feels like a real ground bounce. If the stickman has already touched the ground and the player taps during the post-landing grace window, launch immediately.
AI: Antigravity implemented the mid-air buffer, OnCollisionEnter2D ground-contact trigger, and immediate post-landing trigger in PerfectBounce.cs and wired the Ground reference in Level.unity. I chose the bounce timing behavior and tested both cases in Play Mode.\
Who: Amit

## 14-12-2026 - Perfect Bounce visual cue and Android haptics

Options: Simple sprite color tint + Unity's default Handheld.Vibrate / unlit glow ring behind the stickman + temporary scale pop + short Android VibrationEffect gated by a HapticsOn setting.\ 
Chose: Use a bright unlit glow ring behind the stickman plus a temporary scale pop (easily disabled by setting scale pop to 1) because the flying stickman sprite is pure black line art where normal color tinting was barely noticeable. Pair it with a crisp 25ms Android VibrationEffect.createOneShot haptic pulse instead of Handheld.Vibrate's long buzz, gated by a new HapticsOn flag in ISettingsService so a Settings toggle can be wired later.\
AI: Antigravity diagnosed why color tinting failed on black line art, implemented the procedural unlit glow ring, scale pop, Android haptic pulse, and HapticsOn setting in SettingsService/PerfectBounce. I tested the contrast in Play Mode and approved the visual direction.\
Who: Amit

## 10-12-2026 - Conflict rule: cloud save vs the save on the phone

Options: Cloud always wins / the phone always wins / the newer save wins / merge the two saves value by value.\
Chose: The newer save wins. Every save on the phone gets savedAtUtc (the phone's clock) when it changes. At start, OurCloudSaveService.LoadAsync compares it with the cloud save: if the cloud save is newer or the same age, it replaces the save on the phone; if the save on the phone is newer, it is kept, marked dirty and uploaded. The whole save is replaced, nothing is merged, so coins can't be counted twice. A save that belongs to another player is never compared: it is discarded once the cloud answers. After signing in to another account, the account's cloud save always replaces the save on the phone. The rule depends on the phone's clock, so a phone with a wrong clock can pick the wrong side. This replaces the 08-12 offline save entry.\
AI: Claude reviewed the code paths and recommended this entry from the code.\
Who: Amit

## 10-12-2026 - Fetch economy, Daily Deal, and bat availability from Remote Config

Options: Hardcode economy tuning and the Golden Slugger deal in code / mutate EconomyConfig.asset directly at runtime / clone EconomyConfig in memory and apply Unity Remote Config with a local cache
Chose: Add OurRemoteConfigService (implementing IConfigService) fetched in Bootstrap right after sign-in, targeting the development environment in debug builds and production in release builds. Clone EconomyConfig in memory with ScriptableObject.Instantiate so the base asset stays untouched as the factory default and never pollutes Git. Cache the last successful fetch per environment in Application.persistentDataPath so offline launches still use recent values while fresh offline installs fall back to the ScriptableObject. Control metersPerCoin, upgradeBaseCost, upgradeGrowth, batPowerBonusPercent, dailyDealBatId, dailyDealDiscountPercent, and an enabledBatIds allowlist from the Dashboard. Using an allowlist (instead of a blocklist) keeps WIP or event bats hidden by default until enabled, while still keeping bats visible and equippable for players who already own them.\
AI: I used Gemini to help design the Remote Config architecture, allowlist/deal logic, and ShopMenu RawImage/badge updates, Antigravity to apply the C# edits. I configured the Unity Dashboard keys, assembly references, and Shop.unity Inspector wiring, and verified online and offline flows in Play Mode.\
Who: Amit

## 10-12-2026 - Scrollable, responsive Shop bat grid

Options: Keep manual fixed-position bat cards (leaving empty gaps when bats are hidden and clipping on narrow screens) / wrap Bat Catalog in a Scroll Rect with a responsive Grid Layout Group
Chose: Wrap Bat Catalog inside a Bat Scroll View (Scroll Rect + Rect Mask 2D) with a Grid Layout Group, Content Size Fitter, and a ResponsiveGrid helper script. Inactive cards from Remote Config now reflow automatically with no empty gaps, extra bats scroll vertically when overflowing, and cell widths recalculate dynamically so all 3 columns fit on narrow phone aspect ratios without clipping.\
AI: Gemini help me design the Scroll Rect hierarchy setup and wrote ResponsiveGrid.cs accourding to my specifications. I wired the UI layout in Shop.unity and verified reflow, scrolling, and narrow-screen scaling in the Device Simulator.\
Who: Amit

## 09-12-2026 - Signed local JSON save with Unity Cloud Save and account-switch protection

Options: Keep PlayerPrefs with anonymous-only uploads / merge guest saves into signed-in accounts / use a signed local JSON file synced to Unity Cloud Save with per-player ownership checks
Chose: Replace PlayerPrefs with OurCloudSaveService, storing progress in a SHA-256 signed local JSON file (with a .bak backup) synced to Unity Cloud Save under the signed-in playerId. Follow the standard Upgrade-vs-Switch model (registering keeps guest progress, signing into an existing account replaces it instead of merging, avoiding currency-farming exploits). Local files are only deleted after the cloud responds, and failed loads lock saves as foreign so an offline restart can never overwrite a cloud account.\
AI: Gemini assisted with the refining the ideas into signed-file architecture, tamper/foreign-save locking, and delayed-delete fix.\
Who: Amit (with Noam review on account-switch edge cases)

## 08-12-2026 - Save progress offline and upload it on reconnect -- replaced by the one above

Options: Require a cloud connection at startup / save progress on-device and upload it in the background
Chose: Keep PlayerPrefs as the gameplay save and upload coins, owned bats, and the equipped bat to Unity Cloud Save under the installation's anonymous player account. Pending uploads survive restarts so players can keep earning and spending coins offline.\
AI: Implemented the pending flag, snapshot upload, and retry through the existing Bootstrap flow.\
Who: Valeri requested offline play and sync. Codex implemented it.

## 08-12-2026 - Enter Valley from the planet map

Options: Open gameplay from Home / select Valley on Map before loading gameplay
Chose: Open Map from Home and start Level through the existing animated Loading scene when Valley is selected. This makes the map the entry point for choosing a planet.\
AI: Wasn't used.\
Who: Valeri requested the flow. Codex implemented it.

## 04-12-2026 - Use a portrait Map with an upward route

Options: Show all planets together / use a scrollable portrait route
Chose: Use the shared UIRoot canvas and safe area. Open at Valley at the bottom, with Sport Park, Park, and Ice above it in order. Alternate the planets left and right, with each name centered below its planet in matching uppercase type. Use tighter spacing so roughly two planets fit on screen. Navigate by swiping and show the planet names and Start planet marker.\
AI: Set up the Unity scene, portrait orientation, labels, and swipe navigation. Checked both ends of the route in Play Mode.\
Who: Valeri

## 04-12-2026 - Scroll a black-ink Milky Way with the planets

Options: Use a fixed backdrop / scroll a vertical ink illustration with the route
Chose: Use MapBlackInkMilkyWay.png for the vertical black-ink Milky Way on white. Mirror the artwork to span the route and scroll it with the planets. Place a black circle at 50% opacity behind each planet and use 13 black dots with white borders between each pair.\
AI: Used built-in imagegen for the backdrop and assembled the art and route markers in Unity. Verified that the backdrop moves with the planets in Play Mode.\
Who: Valeri

## 03-12-2026 - Frame rate

Options: Keep Unity's Android default of 30 FPS / always target 60 FPS / target 60 FPS with 30 FPS for phones that can't handle it
Chose: 60 FPS when possible, because it is smoother and a better experience for the player. To prevent constant jitter, phones that can't handle 60 FPS are set to 30 FPS.\
AI: Gemini, used as help for ideas and implementation\
Who: Amit

## 03-12-2026 - Android overrides after the texture cleanup

Options: Keep the earlier selection / reset the prior overrides and rank the remaining imported textures
Chose: Rank the 55 remaining textures by Unity Editor memory with Android selected. Override the Round Over banner at Max Size 1024 with ASTC 6x6, the Level start background at 2048 with ASTC 4x4 for its line art, and the Loading background at 2048 with ASTC 6x6. Disable mipmaps for all three.\
AI: Reset the prior overrides, rescanned the project, and verified the three replacement imports in Unity.\
Who: Valeri

## 02-12-2026 - Home logo, platform, and vibing stickman

Options: Keep Home static / add the supplied logo, platform, and vibing loop
Chose: Center the HIT YA! logo between the top bar and the stickman, enlarge it by about 12%, and keep its aspect ratio. Play the 16-frame vibing loop at 12 frames per second, using the Loading and Level framing as the starting point. Place land.png behind the stickman, with his feet centered on the grass, and scale the platform proportionally with the viewport width. Move the platform and stickman 14.2% of the viewport height toward the Play button and enlarge the stickman by about 15%.\
AI: Adjusted the sprite imports for the logo and platform, placed the images and the saved animation in Home, and checked the platform placement in the portrait Game View.\
Who: Valeri supplied the art, imported and sliced the sprite sheet, saved the animation, and made the final size and position adjustments. Codex handled the initial scene placement.

## 26-11-2026 - Shop prices use the upgrade curve directly

Options: Keep paid bat prices between 50 and 500 coins / use each bat tier's full upgrade-curve price
Chose: Use EconomyConfig to calculate each bat's full price from its tier, without price limits. The curve prices Steel Bat at 40 coins and Flame Bat at 596 coins. Golden Slugger's deal price is half its 596-coin full price: 298 coins. This replaces the earlier 50-to-500-coin limit.\
AI: Assisted Valeri with the catalog and scene-preview updates, then verified the displayed prices and deductions in Unity Play Mode.\
Who: Valeri chose the direct upgrade curve and contributed to its implementation; Codex assisted with implementation.

## 26-11-2026 - Shop navigation and bat purchases

Options: Keep Shop as a standalone scene / open Shop from Home
Chose: Open Shop from Home. Enable coin-priced bat purchases and equipment. Keep Skins and Coins as display-only tabs while the bat catalog is tested.\
AI: Built the Unity layout from the mockup, generated bat thumbnails.\
Who: Valeri + codex.

## 25-11-2026 - Distance Rewards

Options: 10 coins per 10 meters / 1 coin per 10 meters / 10 coins per 100 meters.\
Chose: 1 coin per 10 meters. With the current run max distance (before perfect bounce) being around 100 meters, and first upgrade (for now) costing 50 gold, this will make almost every run rewarding and progress you towards end goal, doesn't make it over tuned, make sure that bad runs (under 10) are not rewarded at all. Makes first upgrade achieveable in first session (with each round being a few seconds-minute long).\
AI: Wasn't used.\
Who: Team decision, Noam implemented in code

## 24-11-2026 - Stickman Sprite Frame Sizes

Options: Keep the wider flying frames / crop the flying poses to 117 x 252 px / scale down the flying artwork.\
Chose: Use 117 x 252 px frames for afraid, waiting, and walking. Keep the 320 x 320 px flying frames so the poses and motion trails stay intact.\
AI: Measured the pose bounds, updated the upright sprite rectangles, and verified the saved frame sizes.\
Who: Valeri

## 23-11-2026 - Initial Game Loop Values

Option: Realistic values / Semi-Realistic values / Hyper values.\
Chose: Semi-Realistic, hyper will make it hard create a large enough map, and will make it harder to add the flying projectiles in the future. Realistic will make the distance values relatively low, making it less fun/punchy, therefor being less fun. Semi-Realistic is a good middle ground, giving it a good feel, without too low numbers.\
AI: Used to create the distance calculation formula and with the camera movement.\
Who: Amit

## 18-11-2026 - Settings (SoundOn) is Saved Through ISaveService

Options: The Settings service writes to PlayerPrefs by itself / The Sound toggle uses PlayerPrefs directly / The Settings service saves through ISaveService
Chose: Through ISaveService. Only PlayerPrefsSaveService knows we save to PlayerPrefs, so if we ever change how we save (a file, the cloud) we change one class and the Settings and Coins services stay the same. The Sound toggle only talks to Services.Settings and never to PlayerPrefs, like the rule in AGENTS.md. The downside is that ISaveService only saves ints, so SoundOn is saved as 1/0 and is on by default.\
AI: Claude wrote the SettingsService and SoundToggle code and the first draft of this entry. I decided the design, checked it, and tested that the toggle keeps its state.\
Who: Noam

## 18-11-2026 - Coin Service and Distance Rewards

Decision: Add a coin service as the second service. It calculates rewards for distance milestones and uses the save service to keep the coin balance between sessions.\
Rewards: 5 coins at 500 distance, 10 more at 1,000, and 20 more at 1,500; a run reaching 1,500 earns 35 coins in total.\
Why: Rewarding distance gives players an incentive to travel farther, while a separate service keeps coin calculations and storage separate from the game screens.\
AI: Assisted with implementing the service; the distance milestones and cumulative rewards were chosen by the user.\
Who: Valeri

## 12-11-2026 - API Version

Options: minimum version: version 29 / older than 29 / newer than 29
Chose: Version 29 as oldest. Got an old phone from Alex because have an Iphone so needed support of older andriod versions but still within the standard.\
AI: Wasn't used.\
Who: Noam

## 12-11-2026 - Package Name

Options: com.ViRaXGames.HitYa
Chose: Used my in-game name as a studio name because it is under my repo, game name is game name.\
AI: Wasn't used.\
Who: Amit

## 11-11-2026 - Puase overlay buttons

Options: Resume / Restart / Home
Chose: All buttons to give multiple options for the player.\
AI: Wasn't used.\
Who: Amit

## 31-10-2026 - Daily quests that grant rewards.\

Options: Permanent rewards / Limited time boosts.\
Chose: Limited Time Boosts, makes it fair for new players, they are not behind without a chance to catch up.\
AI: Wasn't used.\
Who: Noam for initial thought and the entire team for the refinement

## 31-10-2026 - Additional bounce after landing.\

Options: A bar appears with a quick real time evemt / Visual effects on the character during the perfect hit window / Haptics for the duration of the window.\
Chose: Visual effects and Haptics, don't overload with bars (that we have at the start), intuitive to understand, takes time to master. Mixing haptics with visual give additional stimuli to react to.\
AI: Wasn't used.\
Who: Noam and Valeri initial thought, Valeri and Amit refinement

## 31-10-2026 - Keep the loop from being stale.\

Options: Background changes / Music changes
Chose: Combination of both, using both makes it rewarding to travel further, the visual makes it prettier/makes it alive, music brings energy.\
AI: Wasn't used.\
Who: Valeri for background, Noam for Music

## 31-10-2026 - Include progression system for the core loop.\

Options: Prestige that reset and grants points to spend on a skill tree / Unlocking new levels.\
Chose: Unlocking new levels, keeps it simple and rewarding, progress isn't lost, easy to implement.\
AI: Wasn't used.\
Who: Valeri and Amit

## 31-10-2026 - Include a second chance feature.\

Options: Opt in to watch an ad to get the bobus / pay to get the bonus / no second chance.\
Choice: Opt in ad, still gives you the option to get the reward/extra bounce, but isn't abused with money, must spend time to get it.\
AI: Wasn't used.\
Who: Valeri and Amit

## 31-10-2026 - Mid flight engagement.\

Options: Taps to keep him flying / Objects flying towards him.\
Choice: Objects flying towards him, make the engagment an active part, that you need to pay attention to, not mindlessly tapping.\
AI: Wasn't used.\
Who: Amit

## 31-10-2026 - META progression.\

Options: Shop for upgrades to the bat and cosmetics / Buy upgrades for the core loop (like unlockable windtunnels/boosts).\
Choice: Shop for upgrades to the bat and cosmetics, easier to implement at the moment, something basic that will be expected to be in the game, keeps the core loop simple without adding to many mechanics.\
AI: Helped with refining the ideas.\
Who: Everyone

## 31-10-2026 - Free to play vs pay to win.\

Options: Keep certain upgrades behind a paywall / Only unlocks by playing / Buy using in-game currency that you can get by playing or buy/watch ads to speed things up.\
Choice: Buy using in-game currency, makes it fair for everyone, you don't have to pay/watch ads, but it may speed things up.\
AI: Wasn't used.\
Who: Valeri and Amit

## 31-10-2026 - Start of the round mechanic.\

Options: Bar for strength and bar for angle that you need to click at the right time / Eyeball the angle, tap fast in a short window of the for strength.\
Choice: Bar for strength and bar for angle, keeps it clear for the player what is the sweet spot to hit, relying on his timings ability, doesn't leave room for misinterpitation.\
AI: Wasn't used.\
Who: Everyone

## 31-10-2026 - Rewards system.\

Options: Rewards for daily login / Rewards for returning players who were away for a while.\
Choice: Both, make it enticing to play daily (the rewards worth more), but also help a returning playing get back into the action
AI: Wasn't used.\
Who: Everyone

## 31-10-2026 - Customization of the character.\

Options: Paid skins from the start / Unlockables as rewards.\
Choice: Unlockables as rewads, give the option to customize as a reward for reaching a certain level to give a reason to play more and gives us something to treat them with (new skins).
AI: Wasn't used.\
Who: Everyone

## 31-10-2026 - Game Looks.\

Options: 3d character and world / 2d highly articulated character and world / stickman world.\
Choice: stickman world, easier to create, easy to make a consistent theme, gives room for creativity in the basic world.\
AI: Wasn't used.\
Who: Everyone
