# Codex Progress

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

- `git fetch origin` — passed; current fix branch still points to `32a4866`.
- `git diff --check` — passed after the final input and shadow changes.
- `Tools/Tests/test_mobile_touch_routing_and_labels.py` — passed, including phone-page gating, sensitivity routing, shadow integration, and sprint cleanup.
- `Tools/Tests/test_debug_overlay_release_gate.py` — passed all five tests.
- `Tools/Tests/test_repair_assets.py`, `Tools/Tests/test_focused_bug_sources.py`, and `Tools/Tests/test_occult_attack_lifecycle.py` — passed.
- `pytest` is unavailable (`No module named pytest`); the repository checks are standalone Python scripts/unittest cases.
- No Unity Editor or C# compiler is available (`unity` resolves to an unrelated versioned command-line utility). No Unity compilation, Android device test, or APK build has run yet.

### Notification setup outside the repository

- The environment exposes `/home/zack/.codex` as read-only, so direct installation of global Codex hooks was rejected by the filesystem sandbox. No project files contain the topic or notification configuration.
- Prepared a private installer at `/home/zack/install_codex_ntfy.py` (mode 600). Running it writes the hook script, topic file, and hook configuration under `~/.codex` with private file permissions. Afterward restart Codex and review/trust the user hook with `/hooks`.
- A direct test notification to the requested ntfy topic returned HTTP 200.

### Remaining work and known limits

- Commit the reviewed follow-up changes and push normally to `fix/android-streamingassets-json`; never force-push or merge into `perf/vision-distance-first`.
- Start the existing GitHub Actions APK workflow after the push and report its result.
- Device validation is still required for phone-menu touch interactions, FPS and clock placement, NGUI appearance, aspect-ratio borders, button scaling, camera sensitivity and all-students-loaded performance. There is no Unity Profiler/device trace here, so no risky student AI or animation changes were made without a measured bottleneck.
- The existing native phone settings page retains its original graphics controls; the additional Android-specific performance panel is available from a button within that page. Confirm the final layout on device across supported aspect ratios.
- The private global notification installer must be run once outside the sandbox, then its hooks must be reviewed/trusted in Codex.

Never record authentication tokens, credentials or other sensitive information here.
