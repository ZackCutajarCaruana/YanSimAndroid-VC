# Codex Progress

## 2026-12-07 — Overnight follow-up on `daad4fdd`

- The tape player sets `Time.timeScale` to `0.0001` without enabling the phone or marking the player as talking. The same pattern occurs in the note, locker and photo interfaces. The shared input layer now gives these paused school interfaces Select/Back, secondary actions and directional input, including held left/right for tape seek. The navigation reader samples each axis once and clears the opposite direction when a stick or D-pad changes direction. The RB touch button now reads Laugh in normal play and Photo when aiming.
- Audited source mappings for the school phone and its apps, tape player, map, dialogue, classroom, counsellor, clubs, tutorials, police/end-of-day, mission mode and low-reputation results. Confirm/cancel and the known secondary inputs route through the existing input wrapper. Touch paths and individual submenu transitions still need device tests. The supplied longer recording still contains the old Item label, so it cannot establish whether the previous phone, text or dismissal fixes have regressed at the current tip.
- The authored low-sanity behaviour contains both animated silhouettes and direct student material darkening plus a camera desaturation input. Student tint now multiplies original RGB by the authored brightness and restores the original material colours when sanity returns. It uses a reused material list and skips traversing the roster once there is nothing to restore. The earlier transparent silhouette fix remains in place. The selective grayscale shader is an exported placeholder, and the reported pink visuals still need verification on a device with shader support data.
- Removed calls that rebuilt and uploaded three colour-curve textures while the exported colour-correction component has no active render callback. Preserved its curves and the surrounding sanity, proximity and vision state. Reviewed AI path scheduling, physics movement, animation culling, LOD and post-processing. Path requests already have a cadence and in-flight guard, and the existing animation preset controls are retained. The source review did not justify reducing simulation frequency, detection accuracy, camera coverage or student count.
- Added opt-in rolling diagnostics for average FPS, average of the slowest 1% expressed as FPS, maximum frame time, CPU/GPU timings, draw calls, memory and Android thermal status on API 29+. The phone can copy the latest sample with graphics settings and a one-time scene count of enabled renderers and animations. Polling is bounded and counters are disposed when disabled. Added persistent joystick size and deadzone and a hold-to-sprint option. The default remains toggle.
- Android player settings currently select OpenGL ES 3 explicitly. Vulkan was not validated. Shader import remains blocked by the Unity licensing connection, and ADB found no attached device. The earlier NGUI shader and glyph fixes still require a test on the current build. There is no runtime FPS comparison or device profiler trace for the remaining lag.
- Compiled both the plugin and game C# assemblies with Unity 2023.1.20f1 Roslyn and Android references. Ran all six repository regression scripts including nine Android regression cases and checked `git diff --check`. The existing workflow remains manual.

## 2026-12-07 — Android touch, rendering, and quality follow-up

Started from the fetched fix branch at `c66a26dd` in the isolated checkout. The previous checkout and its edits remain available.

- The phone deliberately slows simulation to zero. Touch navigation now has its own gate and uses directional buttons, Select, Back and Close. Submenus retain their secondary inputs. Finger ownership clears across context changes and app interruptions. Gameplay also exposes map, homeroom guide, gear selection, and stow or drop through the original game actions.
- The counsellor footage includes the suspension path. That path keeps the original end-of-day outcome and now releases the police fade sprite as the end-of-day camera takes over. The ordinary dismissal explicitly restores camera, controller and movement state. Sequence controls supply confirmation and navigation during dialogue, tutorials, class, results and mission game-over. These paths were audited in source.
- The low-sanity silhouettes used an opaque export placeholder and material writes to temporary arrays. They now use one transparent material with correctly assigned slots. The silhouettes stop rendering and animating when the effect ends, sanity recovers, or the player aims.
- NGUI dynamic glyph UV corners now match the emitted mesh winding. The unclipped text shader uses font atlas alpha as coverage and vertex colour as tint, consistent with the clipped variants. The Android SciFi atlas uses uncompressed RGBA. Mission results use the existing Arial asset for their previously unassigned font.
- Android now uses fixed DPI scaling and a full world camera viewport. Touch controls and NGUI placement respect the safe area. The phone panel adds render distance, bloom, post-process antialiasing, FPS placement and size, touch size, opacity and vertical inset, plus reset. Optional diagnostics show frame timing where supported, Unity allocated memory and NGUI draw-call count.
- School startup previously reset the draw distance to 350 metres and toggled experimental effects independently of the saved bloom setting. Mobile now retains the chosen distance. Presets reuse existing rendering, particle and animation controls. Distant overlays avoid redundant prompt projection and LOD reads player distance directly. Student spawning, schedules, pathfinding and sight checks retain their original code.

### Validation and remaining work

- All six repository regression scripts passed, including six added checks. Unity 2023.1.20f1 Roslyn compiled the first-pass plugin and game C# assemblies with Android references. `git diff --check` passed.
- The Unity editor could not connect to its licensing client for shader import. ADB found no attached device. Shader output, every phone app, cutout layouts, counsellor and other transitions, texture/runtime settings, and actual FPS still need device validation.
- Device profiling is required to attribute the remaining corridor lag to CPU or GPU and measure gains. There were no runtime performance measurements in this pass.
- The Android APK workflow is manual. This pass did not dispatch, rerun or monitor it.

## 2026-12-06 — Transfer to verified Android fix branch and mobile UI pass

### Branch and preservation

- Verified `32a4866c37fefcc914552f3a259bc862ced258e0` is present and is an ancestor of `origin/fix/android-streamingassets-json`.
- Created an isolated worktree at `/tmp/YanSimAndroid-VC-correct-base` from that verified branch. The transfer branch is `fix/android-streamingassets-json-transfer`.
- Preserved the two prior local commits as commits `695dfdcf` (mobile HUD, controls, text and sensitivity) and `73aebd39` (this progress log). The original checkout and its uncommitted `REPAIR_PROGRESS.md` remain untouched; backups `backup/c0163384` and `backup/e1318110` still exist.
- A fresh `git fetch origin` succeeded. The fix branch remains at `32a4866`; the transfer branch is two commits ahead before the current follow-up commit.
- Student JSON/spawning work and packed NGUI glyph decoding from the verified branch remain in the transfer branch ancestry.

### Completed in this pass

- Removed the floating settings entry point and moved access to a `Mobile performance` panel shown only while Yandere-chan's existing phone Settings page is active.
- Kept preset, resolution, frame-rate, texture, anti-aliasing, shadow, shadow-distance, volume, FPS and memory controls available in the performance panel. Its button and panel reserve their touches from gameplay input. The obsolete duplicate-clock toggle was removed so the original time/day HUD stays visible.
- Removed the duplicate clock/memory/FPS top-left readout. The clock/day HUD remains in the scene in its original top-right position. The mobile FPS counter remains top-left, uses readable white text with a subtle shadow, and follows the saved FPS visibility option.
- Cleared sprint state when gameplay controls are unavailable. Sprint remains a Left Shift toggle with a visual enabled state during gameplay.
- Cleared the sprint toggle inside the common input release path, including when the performance panel opens or Android interrupts the app.
- Linked the Android shadow selector to the game's `OptionGlobals.DisableShadows` and directional-light update, so the existing mobile first-run optimization no longer silently overrides the panel's shadow choice.
- Applied safe-area-aware placement to the phone performance entry point and panel.
- Reinspected `MobilePerformance.cs` and `MobilePerformanceSettings.cs`: the legacy mobile initializer supplies its startup baseline and the phone panel reapplies saved user selections after scene startup. No students were removed or student-spawn logic changed.
- Reinspected the packed NGUI shader; the verified `32a4866` packed-channel decode and alpha blending remain intact. HUD/tutorial scene edits retain their original label vertex colours and reduce heavy shadow effects rather than recolouring all labels.
- Updated two carried-over static checks whose exact source expectations were obsolete on the newer branch: camera aim now includes its existing `AimToggle` path, and the StreamingAssets JSON implementation no longer owns legacy `loggerr` scene labels. Their intended camera-input and debug-visibility coverage is retained. Added checks for phone-page gating, touch ownership and non-duplicated clock output.

### Current files changed by this pass

- `Assets/Scripts/Assembly-CSharp/MobileInput.cs`
- `Assets/Scripts/Assembly-CSharp/MobilePerformanceSettings.cs`
- `Tools/Tests/test_debug_overlay_release_gate.py`
- `Tools/Tests/test_mobile_touch_routing_and_labels.py`
- `CODEX_PROGRESS.md`

The earlier transferred commit also modifies `Assets/Scenes/SchoolScene.unity`, `OptionGlobals.cs`, `QualityManagerScript.cs`, `RPG_Camera.cs`, `ReleaseDebugOverlayGate.cs`, `SettingsScript.cs`, and related static checks.

### Validation so far

- GitHub connectivity — verified with `git ls-remote`; `fix/android-streamingassets-json` now points to `baa56e43af6319f128b27833306b1e8eb35c5b2a`, a fast-forward from the required `32a4866` base.
- `git diff --check` — passed after the final input and shadow changes.
- `Tools/Tests/test_mobile_touch_routing_and_labels.py` — passed, including phone-page gating, sensitivity routing, shadow integration, and sprint cleanup.
- `Tools/Tests/test_debug_overlay_release_gate.py` — passed all five tests.
- `Tools/Tests/test_repair_assets.py`, `Tools/Tests/test_focused_bug_sources.py`, and `Tools/Tests/test_occult_attack_lifecycle.py` — passed.
- `pytest` is unavailable (`No module named pytest`); the repository checks are standalone Python scripts/unittest cases.
- No local Unity Editor or C# compiler is available (`unity` resolves to an unrelated versioned command-line utility). The GitHub Actions APK workflow was dispatched on `baa56e43`; it was still `in_progress` at the last status check. Per the user's latest instruction, it will not be monitored or rerun here.

### Notification setup outside the repository

- The ntfy topic file is available under `~/.codex`; a direct test notification to the configured topic previously returned HTTP 200.

### Remaining work and known limits

- The user will start APK builds manually. No further build dispatches or status monitoring are authorized in this task.
- Device validation is still required for phone-menu touch interactions, FPS and clock placement, NGUI appearance, aspect-ratio borders, button scaling, camera sensitivity and all-students-loaded performance. There is no Unity Profiler/device trace here, so no risky student AI or animation changes were made without a measured bottleneck.
- The existing native phone settings page retains its original graphics controls; the additional Android-specific performance panel is available from a button within that page. Confirm the final layout on device across supported aspect ratios.

Never record authentication tokens, credentials or other sensitive information here.
