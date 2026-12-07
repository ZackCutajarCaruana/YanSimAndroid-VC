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

## Follow-up: distance-dependent student colours

The user reported that every distant student shows the coloured model issue. LowPolyStudentScript replaces the main renderer with MyMesh above LowDetailThreshold; teacher conversion assigns TeacherMesh, and the repository contains LowPolySchoolboy and LowPolySchoolgirl mesh assets. QualityManagerScript sets the threshold to LowDetailStudents * 10 metres. Prior Android first-run defaults and Potato/Low/Balanced presets enabled the proxy at 10 m.

- Android first-run defaults now select full models. A one-time per-profile migration switches existing Android profiles to full models, before updating the LOD threshold.
- Mobile presets no longer overwrite the original Low Detail Students option. The keyboard low-quality shortcut also keeps full models on Android; desktop behavior is preserved.
- The original Low Detail Students setting remains available for intentional manual opt-in. The support report identifies the actual active renderer, threshold and shader/tint/texture information.
- This is a safe workaround for the suspect exported proxy models, not a reconstruction of their original materials. Validate both male and female students, teachers, and other student variants at several distances. Benchmark with LOD off; full meshes may cost extra GPU/CPU time. Keep other distance and animation optimizations enabled. If colors persist with LOD off, inspect the reported active materials.
