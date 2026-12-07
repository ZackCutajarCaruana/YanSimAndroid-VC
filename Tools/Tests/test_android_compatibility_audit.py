"""Static checks for Android scene reachability and mobile support paths."""
from pathlib import Path
import re
import unittest

ROOT = Path(__file__).resolve().parents[2]
SCRIPTS = ROOT / "Assets/Scripts/Assembly-CSharp"


def source(name):
    return (SCRIPTS / f"{name}.cs").read_text()


class CompatibilityAudit(unittest.TestCase):
    def test_authored_scene_destinations_are_packaged(self):
        manifest = (ROOT / "ProjectSettings/EditorBuildSettings.asset").read_text()
        entries = re.findall(r"enabled: 1\n    path: (.*\.unity)\n    guid: (\w+)", manifest)
        self.assertTrue(entries)
        self.assertEqual(Path(entries[0][0]).stem, "LoadingScene")
        included = set()
        for path, guid in entries:
            asset = ROOT / path
            self.assertTrue(asset.exists(), path)
            self.assertIn(f"guid: {guid}", Path(str(asset) + ".meta").read_text())
            included.add(asset.stem)

        for name in ("EndOfDayScript", "HomeDarknessScript", "TitleMenuScript",
                     "PauseScreenScript", "MissionModeScript", "MissionModeMenuScript", "PracticeWindowScript",
                     "YanvaniaTitleScript", "MGPMManagerScript"):
            for target in re.findall(r'LoadScene\("([^"]+)"', source(name)):
                if f'CanStreamedLevelBeLoaded("{target}")' in source(name):
                    continue
                self.assertIn(target, included, f"{name} -> {target}")

    def test_android_save_payload_and_thumbnail_share_writable_slot(self):
        payload = source("SaveLoadScript")
        menu = source("SaveLoadMenuScript")
        self.assertIn("Application.isMobilePlatform ? Application.persistentDataPath", payload)
        self.assertIn("Directory.CreateDirectory(folder)", source("SaveSlotData"))
        self.assertIn("string folder = SlotDirectory(profile, slot)", payload)
        self.assertIn('SaveLoadScript.SlotDirectory(Profile, Selected)', menu)
        self.assertIn('SaveLoadScript.SlotDirectory(Profile, ID)', menu)
        self.assertIn('SaveLoadScript.RelativeSlotDirectory(Profile, Selected)', menu)
        self.assertNotIn('SaveProfile + "Slot_"', payload)
        self.assertIn("ClearThumbnail(ID)", menu)
        self.assertIn("Thumbnails[slot].mainTexture = null", menu)
        self.assertIn("Destroy(loadedThumbnails[slot])", menu)
        # X is the load page's Debug/quick-load action. It must not load a
        # different slot while the player is choosing where to save.
        self.assertIn('if (Loading && Input.GetButtonDown("X")', menu)
        self.assertNotIn("Application.streamingAssetsPath", menu)

    def test_room_and_minigames_have_playable_input_routes(self):
        controls = source("MobileInput")
        for scene in ("HomeScene", "LivingRoomScene", "YanvaniaScene",
                      "MiyukiGameplayScene", "RhythmMinigameScene"):
            self.assertIn(f'scene.name == "{scene}"', controls)
        self.assertIn('name == "VaniaJump"', controls)
        self.assertIn('name == "VaniaAttack"', controls)
        self.assertIn('if (mode == LoadSceneMode.Additive)', controls)
        self.assertIn("SceneManager.sceneUnloaded += OnSceneUnloaded", controls)
        self.assertIn('|| Input.GetButtonDown("Start")', source("MGPMManagerScript"))

    def test_layout_and_camera_settings_are_saved_and_used(self):
        options = source("MobilePerformanceSettings")
        for pref in ("LeftHanded", "ButtonInset", "HorizontalLook", "VerticalLook",
                     "LookSmoothing"):
            self.assertRegex(options, rf'PlayerPrefs.Get\w+\("Mobile\.{pref}"')
            self.assertRegex(options, rf'PlayerPrefs.Set\w+\("Mobile\.{pref}"')
        controls = source("MobileInput")
        self.assertIn("safeArea.xMin + safeArea.xMax - centers[i].x", controls)
        self.assertIn("lastLeftHanded ? localX", controls)
        self.assertIn("delta.x * MobilePerformanceSettings.HorizontalLook", controls)
        self.assertIn("delta.y * MobilePerformanceSettings.VerticalLook", controls)
        self.assertIn("LookSmoothing(mouseSmoothingFactor)", source("RPG_Camera"))
        self.assertIn("FrameRateSettings.SetMobile(cap, batterySaver)", options)
        self.assertIn("batterySaver = FrameRateSettings.BatterySaver", options)

    def test_both_load_routes_validate_before_state_changes(self):
        menu = source("SaveLoadMenuScript")
        for apply in ("SaveLoadScript.PendingLoad = data", "StudentManager.ApplySaveSlot(data)"):
            location = menu.index(apply)
            self.assertRegex(menu[:location], r"if \(!TryReadSlot\(out var data\)\) return;\s*$")
        adapter = source("SaveLoadScript")
        self.assertIn("ReadLegacy(folder, LegacyPrefix(profile, slot), doorCount)", adapter)
        self.assertIn('new GameObject("Save validation")', adapter)
        self.assertIn("JsonUtility.FromJsonOverwrite(pair.Value.State, student)", adapter)
        self.assertNotIn('PlayerPrefs.GetInt("LoadingSave")', source("ClockScript"))

    def test_phone_settings_use_shared_frame_rate_owner(self):
        self.assertIn("FrameRateSettings.Step(", source("SettingsScript"))
        self.assertIn("FrameRateSettings.MobileLabels[FrameRateSettings.MobileIndex]", source("SettingsScript"))
        self.assertIn("FrameRateSettings.Apply();", source("QualityManagerScript"))
        writers = {path.stem for path in SCRIPTS.glob("*.cs")
                   if re.search(r"Application\.targetFrameRate\s*=", path.read_text())}
        self.assertEqual(writers, {"FrameRateSettings"})

    def test_support_capture_is_bounded_and_benchmark_needs_gameplay(self):
        capture = source("MobileSupportCapture")
        self.assertIn("BenchmarkSeconds = 60f", capture)
        self.assertIn("if (!gameplay || seconds <= 0f)", capture)
        self.assertIn("if (errors.Count == 12) errors.Dequeue()", capture)
        self.assertIn("Application.logMessageReceived -= CollectError", capture)
        self.assertIn("MobileSupportCapture.BeginSchoolLoad()", source("SceneLoader"))
        self.assertIn("GUIUtility.systemCopyBuffer = MobileSupportCapture.CreateReport", source("MobilePerformanceSettings"))
        self.assertIn("!shader.isSupported", source("MobilePerformanceDiagnostics"))

    def test_failed_school_preload_can_return_to_title(self):
        loader = source("SceneLoader")
        failure = loader.split("if (!JsonDataLoader.CanLoadSchool)", 1)[1]
        self.assertIn('Input.GetButtonDown("B")', failure)
        self.assertIn('SceneManager.LoadScene("TitleScene")', failure)
        self.assertIn("loadingScene && JsonDataLoader.IsDone && !JsonDataLoader.CanLoadSchool", source("MobileInput"))

    def test_mirror_releases_global_render_state(self):
        mirror = source("MirrorReflection")
        restore = mirror.split("finally", 1)[1]
        self.assertIn("GL.invertCulling = invertCulling", restore)
        self.assertIn("s_InsideRendering = false", restore)
        self.assertIn("component.GetSharedMaterials(mirrorMaterials)", mirror)


if __name__ == "__main__":
    unittest.main()
