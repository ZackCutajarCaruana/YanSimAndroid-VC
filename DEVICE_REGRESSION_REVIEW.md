# Android device regression review

Base: f88af8e483cbcd9cfa00377754df510f1c66590d. This separate branch intentionally leaves the existing Codex branch untouched while another session is working on it.

## Fixed source defects

- NGUI dynamic glyphs: v0.y is maxY (top) and v1.y is minY (bottom). Print emits v0-left, v1-left, v1-right, v0-right. The previous regression test enforced the opposite vertical UV order. Correct the dynamic mapping and test geometry as well as UV order. Bitmap glyphs and text shaders are unchanged.
- Gear and Store/Drop: enlarge the visual radius from 0.42 to 0.52 layout units and place them in the top navigation row next to Map and Guide. Keep the existing D-pad navigation center independent of Gear. Preserve mirrored layout and safe-area clamping.
- Phone frame duplication: PauseScreenScript enables Blur. Its exported OnRenderImage implementation contained only comments, leaving destination unwritten. Forward the current camera frame instead of calling the unfinished FastBlur shader. This fixes a definite rendering defect, not proof that every reported animation issue has the same cause. Blur visuals remain disabled.
- Student discolouration: support report now includes sanity, time scale and the eight nearest active student body renderers' shader support, tint and main texture per material slot. Collection runs only when copying a report and reads shared materials without instantiating materials. Existing hallucination logic and sanity tint remain unchanged; student colour root cause is not confirmed.

## Validation

Eight targeted source checks against the pushed files passed: UV order, vertex geometry, top row, independent D-pad, nominal touch hit margins, destination forwarding, bounded report capture, and updated regression test presence. Added Python regression cases, but the complete Python suite, C# compilation, Unity shader import and Android runtime tests were not run in this environment.

## Manual verification

- Inspect dynamic text on loading, school HUD, phone, tutorials and game-over screens; verify bitmap text too.
- Open/close the phone repeatedly; verify no trails. Trigger apprehension and verify sequence timing and rendering separately.
- Test Gear and Store/Drop with left-handed controls, multiple control sizes and safe-area settings; confirm no overlaps and D-pad navigation works.
- Stand near a discoloured student and copy a Support report. Repeat at normal and low sanity. Compare shader support, RGB tint and texture names. Do not remove intentional transparent hallucinations.
- Preserve the verified textures, save validation and mobile performance improvements.

No APK build was dispatched or monitored, no existing branch was changed or merged. Integrate with the concurrent Codex work only after reviewing overlapping edits.
