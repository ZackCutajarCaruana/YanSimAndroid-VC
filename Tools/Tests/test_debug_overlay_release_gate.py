#!/usr/bin/env python3
"""Static checks for release visibility of the SchoolScene diagnostics UI."""

from pathlib import Path
import re
import unittest


ROOT = Path(__file__).resolve().parents[2]
SCENE = ROOT / "Assets/Scenes/SchoolScene.unity"
GATE = ROOT / "Assets/Scripts/Assembly-CSharp/ReleaseDebugOverlayGate.cs"
MARKERS = (
    "StudentDebugInfo",
    "DEBUGFPS",
    "D_FPS:",
    "on this build the debug canvas will not go away",
    "JSON read sector",
    "tanos his build v0.3",
    "ys build 2019_05_02 android build",
)


def unity_blocks(path, wanted_ids):
    """Yield only selected Unity YAML object blocks, without loading a scene whole."""
    current = []
    capture = False
    current_id = None
    with path.open(encoding="utf-8", errors="replace") as stream:
        for line in stream:
            if line.startswith("--- !u!"):
                if capture:
                    yield current_id, "".join(current)
                match = re.search(r"&(-?\d+)", line)
                current_id = match.group(1) if match else None
                capture = current_id in wanted_ids
                current = [line] if capture else []
            elif capture:
                current.append(line)
        if capture:
            yield current_id, "".join(current)


def object_property(block, key):
    match = re.search(rf"^  {re.escape(key)}: (.+)$", block, re.MULTILINE)
    return match.group(1).strip() if match else None


class DebugOverlayReleaseGateTests(unittest.TestCase):
    def test_debug_visuals_are_only_authored_in_school_scene(self):
        hits = []
        for path in (ROOT / "Assets").rglob("*"):
            if path.suffix not in (".unity", ".prefab"):
                continue
            with path.open(encoding="utf-8", errors="replace") as stream:
                if any(any(marker in line for marker in MARKERS) for line in stream):
                    hits.append(path.relative_to(ROOT).as_posix())
        self.assertEqual(hits, ["Assets/Scenes/SchoolScene.unity"])

    def test_only_debug_roots_are_inactive_by_default_and_gated(self):
        ids = {"245650887", "245650888", "245650892", "1444584229", "1444584230", "1161830767", "1161830768"}
        blocks = dict(unity_blocks(SCENE, ids))
        self.assertEqual(object_property(blocks["1444584229"], "m_Name"), "Panel")
        self.assertEqual(object_property(blocks["1161830767"], "m_Name"), "StudentDebugInfo")
        self.assertEqual(object_property(blocks["245650887"], "m_Name"), "Canvas")
        self.assertEqual(object_property(blocks["1444584229"], "m_IsActive"), "0")
        self.assertEqual(object_property(blocks["1161830767"], "m_IsActive"), "0")
        self.assertEqual(object_property(blocks["245650887"], "m_IsActive"), "1")

        canvas_transform = blocks["245650888"]
        children = re.findall(r"- \{fileID: (\d+)\}", canvas_transform.split("m_Children:", 1)[1].split("m_Father:", 1)[0])
        self.assertEqual(children, ["1444584230", "1161830768"])
        self.assertIn("m_Script: {fileID: 11500000, guid: 19af4c9e6dbe4aeb9fc30d7fa87d3d50, type: 3}", blocks["245650892"])
        self.assertIn("debugPanels:\n  - {fileID: 1444584229}\n  - {fileID: 1161830767}", blocks["245650892"])

    def test_gate_hides_release_roots_after_other_normal_updates(self):
        source = GATE.read_text(encoding="utf-8")
        self.assertIn("[DefaultExecutionOrder(32000)]", source)
        self.assertIn("Application.isEditor || (Debug.isDebugBuild && !Application.isMobilePlatform)", source)
        self.assertIn("SetDebugPanelsActive(ShouldShowDebugPanels())", source)
        self.assertIn("private static bool ShouldShowDebugPanels()", source)
        self.assertIn("private void OnEnable()", source)
        self.assertIn("private void LateUpdate()", source)
        self.assertGreaterEqual(source.count("if (!ShouldShowDebugPanels())"), 2)
        self.assertIn("debugPanels[i].SetActive(active)", source)
        self.assertIn("debugPanels[i].activeSelf != active", source)

    def test_debug_text_writers_do_not_change_visibility(self):
        fps = (ROOT / "Assets/DEBUG_FPS.cs").read_text(encoding="utf-8")
        student_json = (ROOT / "Assets/Scripts/Assembly-CSharp/StudentJson.cs").read_text(encoding="utf-8")
        self.assertIn('fpsText.text = "D_FPS:', fps)
        self.assertNotIn("SetActive(", fps)
        # The current StreamingAssets JSON implementation no longer owns the
        # legacy scene debug label. It must not change scene visibility either.
        self.assertNotIn('GameObject.Find("loggerr")', student_json)
        self.assertNotIn("sector22Text.text =", student_json)
        self.assertNotIn("SetActive(", student_json)

    def test_no_other_gameplay_script_targets_debug_root_names(self):
        offenders = []
        source_root = ROOT / "Assets/Scripts"
        for path in source_root.rglob("*.cs"):
            if path == GATE:
                continue
            source = path.read_text(encoding="utf-8", errors="replace")
            if 'GameObject.Find("StudentDebugInfo")' in source or 'GameObject.Find("DEBUGFPS")' in source:
                offenders.append(path.relative_to(ROOT).as_posix())
        self.assertEqual(offenders, [])


if __name__ == "__main__":
    unittest.main(verbosity=2)
