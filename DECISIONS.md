## 03-12-2026 - Frame rate
Options: Keep Unity's Android default of 30 FPS / always target 60 FPS / target 60 FPS with 30 FPS for phones that can't handle it
Chose: 60 FPS when possible, because it is smoother and a better experience for the player. To prevent constant jitter, phones that can't handle 60 FPS are set to 30 FPS.\
AI: Gemini, used as help for ideas and implementation\
Who: Amit

## 03-12-2026 - Android overrides after the texture cleanup
Options: Keep the earlier selection / reset the prior overrides and rank the remaining imported textures
Chose: Rank the 55 remaining textures by Unity Editor memory with Android selected. Override the Round Over banner at Max Size 1024 with ASTC 6x6, the Level start background at 2048 with ASTC 4x4 for its line art, and the Loading background at 2048 with ASTC 6x6. Disable mipmaps for all three.\
AI: Reset the prior overrides, rescanned the project, and verified the three replacement imports in Unity.\
Who: Valeri requested the rescan and Android settings. Codex applied them.

## 03-12-2026 - Remove four unreferenced images
Options: Keep the unused image files / remove them from the Unity project
Chose: Remove WhiteBackground.png, pause.png, Round Over Alpha.png, and Round Over no alpha.jpg with their metadata because no project assets reference them.\
AI: Checked Unity references, removed the four files, and verified the remaining scene assets.\
Who: Valeri requested the cleanup. Codex applied it.

## 03-12-2026 - Restore the Level start background
Options: Use the landscape layer by itself / recover the original Level start image
Chose: Restore HitYa_Level_1_start_background.jpg and its Unity metadata from Git so Level resolves its existing high-resolution background reference.\
AI: Restored the original files and verified the SpriteRenderer in Unity.\
Who: Valeri requested the restoration. Codex recovered the asset.

## 02-12-2026 - Adjust the Home logo and stickman layout
Options: Keep the existing layout / enlarge the logo, move the platform and stickman toward the Play button, and enlarge the stickman
Chose: Enlarge the HIT YA! logo by about 12% while keeping it centered and preserving its aspect ratio. Move the platform and stickman down by 14.2% of the viewport height and enlarge the stickman by about 15%, keeping his feet centered on the grass.\
AI: Wasn't used\
Who: Valeri handled all changes.

## 02-12-2026 - Ground under the Home stickman
Options: Leave the stickman above the background / place the supplied land image under the stickman
Chose: Center the grass surface of land.png at the stickman's feet and draw it behind the animation. Scale the platform with the viewport width and preserve its proportions.\
AI: Imported the complete image as one sprite, positioned it in Home, and checked the result in the portrait Game View.\
Who: Valeri supplied the image and requested the placement. Codex assembled the scene.

## 02-12-2026 - HitYa logo on Home
Options: Leave the area above the stickman open / place the supplied HitYa logo there
Chose: Center hityaText.png between the top bar and the stickman. Import the full graphic as one sprite and preserve its aspect ratio in the Home canvas.\
AI: Adjusted the sprite import and added the image to Home.\
Who: Valeri supplied the image and chose its position. Codex placed it.

## 02-12-2026 - Vibing stickman on Home
Options: Keep Home static / add the provided vibing loop at the Loading and Level position
Chose: Play the 16-frame vibing animation on Home at 12 frames per second. Match the Loading and Level framing so the stickman stays in the same place when the screen changes.\
AI: Placed the saved animation in the Home scene.\
Who: Valeri imported and sliced the sprite sheet and saved the animation.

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
