# Performance Report - HitYa

## Test setup

- **Phone:** Samsung Galaxy S24 FE (`SM-S721B`), Android 16 (API 36)
- **Build:** Unity 6.6 (`6000.6.7f1`), Android Development Build, IL2CPP
- **Tool:** Unity Profiler
- **Measured moment:** the first run after launching the game, when the stickman lands and the Round Over screen appears

## The problem (what the player sees)

When the first run ends, the game stutters just as the Round Over screen pops up. The landing frame took **19.67 ms** of CPU time, over the 16.67 ms budget for 60 FPS.

## The cause

All of this happened on the same frame (frame 827):

1. **Font characters were generated at runtime.** `LilitaOne SDF` used a Dynamic atlas, so Text Mesh Pro created the missing characters on the phone when the Round Over text first appeared. `PostLateUpdate.PlayerUpdateCanvases` took 12.13 ms and allocated 51.3 KB, most of it in `TMP.TryAddCharacter`.
2. **The Round Over screen was built at the end of the run.** `SetActive(true)` woke the panel and its texts on the landing frame. `Launcher.FixedUpdate` took 3.87 ms and allocated 20.0 KB.
3. **Debug logs ran on the phone.** `LogStringToConsole` took 1.70 ms and allocated 2.6 KB on that frame.

## The fix

1. **Static font atlas:** baked `LilitaOne SDF` into a 512x512 atlas and switched it to Static.
2. **Round Over prepared at scene load** (`RoundOver.cs`): the panel stays active, its texts are built in `Awake()` with `ForceMeshUpdate()`, and it is shown and hidden by enabling its own `Canvas` and `GraphicRaycaster`.
3. **Fewer string allocations:** the Round Over and distance texts use `SetText(...)`, and the distance text updates only when the value changes.
4. **Debug logging manager** (`GameLog.cs`): routine gameplay logs are compiled only in the Editor, and device diagnostics only run in the Editor and Development Builds.

## Before and after

| Metric (landing frame) | Before (frame 827) | After (frame 778) |
|---|---|---|
| CPU active time | 19.67 ms | 7.53 ms |
| `PlayerUpdateCanvases` | 12.13 ms, 51.3 KB | 1.64 ms, 20.4 KB |
| `FixedUpdate` scripts | 3.88 ms, 20.0 KB | 1.30 ms, 2.8 KB |
| GC Alloc | 71.4 KB | 23.2 KB |
| Texture memory | 108.7 MB | 91.1 MB (merged build, frame 912): 17.6 MB less, 16.2% |

The "after" timing and GC values are from frame 778, the landing frame after the code and font fix. CPU active time leaves out waiting: the Hierarchy view shows 18.19 ms for the whole frame 778, which includes waiting for VSync. Texture memory comes from a later capture of the merged build with the compressed textures (frame 912), where it stays at this level from the flight through the landing.

## Textures for Android

The three biggest textures, ranked by memory in the Unity Editor with Android selected. All three have an Android override and mipmaps off.

| Texture | Source size | Editor memory before | Max Size | Android format |
|---|---|---|---|---|
| `Round Over Banner Only.png` | 2752x1536 | 17.93 MiB | 1024 | ASTC 6x6 |
| `HitYa_Level_1_start_background.jpg` | 1536x2752 | 15.70 MiB | 2048 | ASTC 4x4 (keeps the thin line art sharp) |
| `LoadingBackground.png` | 1080x1920 | 8.99 MiB | 2048 | ASTC 6x6 |

## Frame rate

`Bootstrap.cs` sets `Application.targetFrameRate` to 60. Phones with 4 GB of RAM or less, or 4 cores or less, get 30. `AdaptiveFrameRate.cs` also drops to 30 if the game stays under 45 FPS for about 4 seconds.

## Screenshots

### Before

Landing frame 827, CPU 19.67 ms:

![Before: landing frame](docs/performance/before_first.png)

Font characters generated inside `PlayerUpdateCanvases`:

![Before: PlayerUpdateCanvases](docs/performance/before_playerUpdateCanvas_data.png)

Round Over activation and logging inside `FixedUpdate`:

![Before: FixedUpdate](docs/performance/before_fixedUpdate_data.png)

Memory:

![Before: memory](docs/performance/before_memory.png)

### After

Landing frame 778, CPU active time 7.53 ms. The Profiler does not capture a thumbnail on every frame, so this one shows frame 766, before the Round Over screen is visible:

![After: landing frame 778](docs/performance/after_landing_overview.png)

The same frame in the Hierarchy: `PlayerUpdateCanvases` 1.64 ms and 20.4 KB, GC Alloc 23.2 KB:

![After: CPU hierarchy on frame 778](docs/performance/after_landing_hierarchy.png)

`FixedUpdate` scripts on the same frame, 1.30 ms and 2.8 KB:

![After: FixedUpdate on frame 778](docs/performance/after_landing_fixedUpdate.png)

Memory in the merged build, frame 912, texture memory 91.1 MB:

![After: memory on frame 912](docs/performance/after_memory_frame912.png)
