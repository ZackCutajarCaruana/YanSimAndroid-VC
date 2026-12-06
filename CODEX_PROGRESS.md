# Codex Progress

## 2026-12-06 — Android HUD, controls, text, and sensitivity pass

### Completed

- Added a mobile FPS overlay with readable white text and a subtle shadow. Mobile builds now hide the old diagnostic canvas, including development builds.
- Updated touch controls with a sprint toggle, enabled-state highlight, menu/tutorial-specific controls, interruption cleanup, safe-area placement, and shorter mobile labels.
- Added a saved camera sensitivity setting from 1–100, defaulting to 50. Existing saved values are migrated, and touch camera input uses the setting. The existing phone settings screen displays a slider over its sensitivity row.
- Reduced the tutorial and clock labels’ heavy black outline effects while retaining their serialized white and pink vertex colors.
- Added static regression checks for the mobile controls, sensitivity behavior, text effects, and mobile debug-overlay gating.

### Files changed by the implementation commit

- `Assets/Scenes/SchoolScene.unity`
- `Assets/Scripts/Assembly-CSharp/MobileInput.cs`
- `Assets/Scripts/Assembly-CSharp/OptionGlobals.cs`
- `Assets/Scripts/Assembly-CSharp/QualityManagerScript.cs`
- `Assets/Scripts/Assembly-CSharp/RPG_Camera.cs`
- `Assets/Scripts/Assembly-CSharp/ReleaseDebugOverlayGate.cs`
- `Assets/Scripts/Assembly-CSharp/SettingsScript.cs`
- `Tools/Tests/test_debug_overlay_release_gate.py`
- `Tools/Tests/test_mobile_touch_routing_and_labels.py`
- `Tools/Tests/test_repair_assets.py`

### Verification

- Passed `git diff --check`.
- Passed `Tools/Tests/test_mobile_touch_routing_and_labels.py`.
- Passed `Tools/Tests/test_debug_overlay_release_gate.py` (5 checks).
- Passed `Tools/Tests/test_repair_assets.py`.
- Passed `Tools/Tests/test_focused_bug_sources.py`.
- Passed `Tools/Tests/test_occult_attack_lifecycle.py`.
- No Unity Editor or C# compiler is installed in this environment, so C# compilation, Unity import, and APK generation were not performed.

### Errors and blockers

- The checkout initially had only `main` and `perf/vision-distance-first` refs; the requested fix branch was not present locally or in cached remote refs. A local `fix/android-streamingassets-json` branch was created from `e18d3706`.
- Pushing failed because `github.com` could not be resolved. Dispatching `.github/workflows/build.yml` also failed because the GitHub API was unreachable. The changes remain local.
- The attached recording showed a floating Settings button and an extra top-left time readout, but neither could be mapped to a corresponding control in this checkout’s scene/scripts. They remain unresolved.

### Remaining work

- Restore access to the intended fix branch and remote, confirm its required base, then rebase/cherry-pick as appropriate and push this file with the implementation.
- Run the existing GitHub Actions Android APK workflow and inspect the resulting APK on device.
- Verify the duplicate time display, floating Settings control, screen borders/aspect behavior, settings-menu touch handling, and text rendering on the target device.
- Profile the all-students-loaded scene on device before making performance changes. Static source inspection alone did not establish a safe bottleneck to optimize.
- Confirm whether the intended mobile settings include additional resolution controls or graphics presets; none were found in the checked-out settings UI.

### Repository state at the time of this note

- Implementation commit: `c016338415b77117a7439e4851f5e6f6f76185d0` (`Polish mobile HUD controls and text`).
- The pre-existing worktree edit to `REPAIR_PROGRESS.md` was not part of that commit and was left untouched.
- Keep this file updated after each major task. Include it in any future commit/push for this work. Do not record authentication tokens, credentials, or other secrets here.
