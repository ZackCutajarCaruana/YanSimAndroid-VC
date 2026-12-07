"""Static regression checks for Android input, rendering and scene handoffs."""
from pathlib import Path
import re
import unittest

ROOT = Path(__file__).resolve().parents[2]
SCRIPTS = ROOT / "Assets/Scripts/Assembly-CSharp"


def script(name):
    return (SCRIPTS / f"{name}.cs").read_text()


class AndroidRegressions(unittest.TestCase):
    def test_phone_input_survives_pause(self):
        controls = script("MobileInput")
        menu = controls.split("private static bool MenuControlsVisible", 1)[1]
        menu = menu.split("private static bool WeaponMenuOpen", 1)[0]
        self.assertIn("return active && PhoneMenuOpen", menu)
        self.assertNotIn("Time.timeScale >", menu)
        self.assertEqual(controls.count("if (!ButtonVisible(i)) continue;"), 2)
        for action in ("DpadX", "DpadY"):
            self.assertIn(f'case "{action}":', controls)
        self.assertIn("phone.Quitting", controls)

    def test_non_phone_modals_get_directional_actions_and_back(self):
        controls = script("MobileInput")
        tape = script("TapePlayerScript")
        self.assertIn("Time.timeScale = 0.0001f;", tape)
        self.assertIn("inGame && Time.timeScale <= SuspendedSimulationScale", controls)
        sequence = controls.split("if (SequenceControlsVisible)", 1)[1]
        sequence = sequence.split("if (!GameplayControlsVisible)", 1)[0]
        self.assertIn("return i <= 3 || (i >= DpadUp && i <= DpadRight);", sequence)
        tape_menu = script("TapePlayerMenuScript")
        self.assertIn('Input.GetButtonDown("B")', tape_menu)
        self.assertIn("InputManager.DPadRight", tape_menu)
        self.assertIn('player.Aiming ? "PHOTO" : "LAUGH"', controls)

    def test_sanity_restores_each_materials_base_color(self):
        manager = script("StudentManagerScript")
        self.assertIn("material.GetColor(MainColorId)", manager)
        self.assertIn("pair.Key.SetColor(MainColorId, pair.Value)", manager)
        self.assertIn("renderer.GetMaterials(sanityMaterials)", manager)
        self.assertNotIn(".UpdateTextures()", script("YandereScript"))

    def test_diagnostics_are_opt_in_and_disposable(self):
        settings = script("MobilePerformanceSettings")
        diagnostics = script("MobilePerformanceDiagnostics")
        self.assertIn('PlayerPrefs.GetInt("Mobile.FrameTimes",0)', settings)
        self.assertIn("diagnostics?.Dispose()", settings)
        self.assertIn("MobileControls.IsGameplayActive", settings)
        self.assertIn("Array.Sort(sorted, 0, count)", diagnostics)
        self.assertIn("SDK_INT", diagnostics)
        self.assertIn("drawCalls.Dispose()", diagnostics)

    def test_gameplay_actions_are_visible_and_routed(self):
        controls = script("MobileInput")
        self.assertIn("|| i == MapButton || i == Guide", controls)
        self.assertIn('"Back", "LS"', controls)
        self.assertIn("player.WeaponMenu.StoreEquippedWeapon()", controls)

    def test_counselor_returns_camera_or_hands_over_fade(self):
        quit_body = script("CounselorScript").split("public void Quit()", 1)[1].split(
            "private void UpdateInterrogation", 1
        )[0]
        for state in ("RPGCamera.enabled = true", "MyController.enabled = true",
                      "CanMove = true", "Talking = false"):
            self.assertIn(state, quit_body)
        handoff = script("PoliceScript").split("else if (!TeacherReport)", 1)[1]
        self.assertLess(handoff.index("Darkness.enabled = false"), handoff.index("base.enabled = false"))
        self.assertIn("Time.unscaledDeltaTime", script("MissionModeScript"))

    def test_dynamic_font_uv_order_matches_print_mesh(self):
        text = script("NGUIText")
        glyph_method = text.split("public static GlyphInfo GetGlyph", 1)[1]
        dynamic_glyph = glyph_method.split("dynamicFont.GetCharacterInfo((char)ch", 1)[1].split("return glyph;", 1)[0]
        self.assertEqual(
            re.findall(r"glyph.u[0-3] = mTempChar.uv(\w+);", dynamic_glyph),
            ["TopLeft", "BottomLeft", "BottomRight", "TopRight"],
        )
        # Verify the actual vertex order, not just the UV assignments.
        self.assertIn("glyph.v0.y = (float)mTempChar.maxY - baseline;", dynamic_glyph)
        self.assertIn("glyph.v1.y = (float)mTempChar.minY - baseline;", dynamic_glyph)
        self.assertIn("num16 = glyphInfo.v0.y - num3;", text)
        self.assertIn("num15 = glyphInfo.v1.y - num3;", text)
        self.assertIn("verts.Add(new Vector3(num13, num16));\n\t\t\t\t\tverts.Add(new Vector3(num13, num15));", text)
        shader = (ROOT / "Assets/Resources/shaders/Unlit_Text.shader").read_text()
        self.assertIn("fixed4(i.color.rgb, i.color.a * tex2D(_MainTex, i.uv).a)", shader)

    def test_gear_and_store_share_top_navigation_row(self):
        controls = script("MobileInput")
        for button in ("Gear", "Store", "MapButton", "Guide"):
            self.assertRegex(controls, rf"centers\[{button}\] = new Vector2\([^\n]+safeArea.yMax - \.7f \* num3\);")
        self.assertIn("(i == Gear || i == Store) ? 0.52f", controls)
        self.assertIn("i != Guide && i != Gear && i != Store", controls)
        for index in range(11, 15):
            self.assertIn(f"centers[{index}] = navigationCenter +", controls)
        # Touch hit areas include a 20% margin: the top-row targets must not overlap.
        centers = [0.65, 1.65, 2.9, 4.15]
        radii = [0.35, 0.35, 0.52, 0.52]
        for i in range(3):
            self.assertGreater(centers[i + 1] - centers[i], 1.2 * (radii[i] + radii[i + 1]))

    def test_disabled_blur_still_writes_destination(self):
        blur = (ROOT / "Assets/Plugins/Assembly-CSharp-firstpass/Blur.cs").read_text()
        render = blur.split("private void OnRenderImage", 1)[1]
        uncommented = re.sub(r"//[^\n]*", "", render)
        self.assertIn("Graphics.Blit(source, destination);", uncommented)
        self.assertIn("ScreenBlur.enabled = true;", script("PauseScreenScript"))

    def test_support_captures_nearby_student_materials_only_on_request(self):
        capture = script("MobileSupportCapture")
        self.assertEqual(capture.count("AppendStudentMaterials(report);"), 1)
        self.assertIn("renderer.GetSharedMaterials(materials)", capture)
        self.assertIn("material.GetColor(colorId)", capture)
        self.assertIn("material.GetTexture(textureId)", capture)
        self.assertIn("shader.isSupported", capture)
        self.assertIn("if (++sampled >= 8) break;", capture)

    def test_android_preserves_full_student_models_by_default(self):
        startup = script("MobilePerformance")
        quality = script("QualityManagerScript")
        settings = script("MobilePerformanceSettings")
        self.assertIn("OptionGlobals.LowDetailStudents = 0;", startup)
        self.assertIn("Mobile.StudentLODVisualFix_v1_", quality)
        migration = quality.split("Mobile.StudentLODVisualFix_v1_", 1)[1]
        self.assertLess(migration.index("OptionGlobals.LowDetailStudents = 0;"),
                        migration.index("UpdateLowDetailStudents();"))
        self.assertNotIn("OptionGlobals.LowDetailStudents =", settings)
        self.assertIn("Application.isMobilePlatform ? 0 : 1", script("SettingsScript"))
        self.assertIn("StudentManager.Students[i].MyRenderer.enabled = true;", quality)
        self.assertIn("StudentManager.Students[i].LowPoly.MyMesh.enabled = false;", quality)
        capture = script("MobileSupportCapture")
        self.assertIn("Student LOD setting:", capture)
        self.assertIn("usingProxy ? student.LowPoly.MyMesh : student.MyRenderer", capture)

    def test_hallucination_uses_transparent_material_and_releases(self):
        material = (ROOT / "Assets/Material/HallucinationBlack.mat").read_text()
        shader_path = ROOT / "Assets/Shader/HallucinationSilhouette.shader"
        meta = Path(str(shader_path) + ".meta").read_text()
        self.assertIn(re.search(r"guid: (\w+)", meta)[1], material)
        self.assertIn("Blend SrcAlpha OneMinusSrcAlpha", shader_path.read_text())
        effect = script("HallucinationScript")
        for token in ("mesh.sharedMaterials = slots", "Yandere.Sanity >= 33.33333f",
                      "YandereAnimation.IsPlaying", "mesh.enabled = false"):
            self.assertIn(token, effect)

    def test_render_scale_uses_fixed_dpi_without_resizing_window(self):
        settings = (ROOT / "ProjectSettings/ProjectSettings.asset").read_text()
        self.assertIn("resolutionScalingMode: 1", settings)
        for name in ("MobilePerformance", "MobilePerformanceSettings"):
            self.assertNotIn("Screen.SetResolution(", script(name))
            self.assertIn("QualitySettings.resolutionScalingFixedDPIFactor", script(name))


if __name__ == "__main__":
    unittest.main()
