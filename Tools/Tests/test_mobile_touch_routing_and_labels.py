"""Static checks for mobile touch mouse routing and on-screen key labels."""

from pathlib import Path
import re


ROOT = Path(__file__).resolve().parents[2]


def read(path):
    return (ROOT / path).read_text(encoding="utf-8")


def require(condition, description):
    if not condition:
        raise AssertionError(description)
    print(f"PASS: {description}")


mobile = read("Assets/Scripts/Assembly-CSharp/MobileInput.cs")
yandere = read("Assets/Scripts/Assembly-CSharp/YandereScript.cs")
input_manager = read("ProjectSettings/InputManager.asset")


def input_axis(name):
    match = re.search(
        rf"- serializedVersion: 3\n    m_Name: {re.escape(name)}\n(.*?)(?=\n  - serializedVersion: 3|\Z)",
        input_manager,
        re.S,
    )
    return match.group(1) if match else None


expected_keys = {
    "A": "e",
    "B": "q",
    "X": "f",
    "Y": "r",
    "RB": "left ctrl",
    "LB": "left shift",
    "RS": "c",
    "Start": "return",
}
for action, key in expected_keys.items():
    block = input_axis(action)
    require(block is not None and f"altPositiveButton: {key}" in block,
            f"{action} keyboard binding is {key}")

labels = mobile.split("private static string MobileLabel(int index)", 1)[1].split("private static void DrawFps", 1)[0]
for label in ('return "USE";', 'return "BACK";', 'return "HIT";', 'return "ACT";', 'return "RUN";', 'return "SNEAK";', 'return "MENU";', 'return "AIM";'):
    require(label in labels, f"mobile button uses a readable mobile label: {label}")

lt = input_axis("LT")
require(lt is not None and "axis: 8" in lt
        and re.search(r"altPositiveButton:\s*(?:\n|$)", lt) is not None,
        "LT has no keyboard binding in Input Manager and uses joystick trigger axis 8")
require('button == 1 && MobileControls.Held("LT")' in mobile
        and 'case "LT":\n\t\t\treturn held[LT] ? 1f : 0f;' in mobile,
        "the on-screen Aim control retains its explicit right-mouse and LT behavior")

touch_mouse_guard = mobile.split("private static bool IsTouchSimulatedMouseButton", 1)[1].split("\n\t}\n", 1)[0]
require("button > 0 && button < 3" in touch_mouse_guard
        and "MobileControls.MaskTouchMouse" in touch_mouse_guard
        and "UnityEngine.Input.simulateMouseWithTouches" in touch_mouse_guard
        and "UnityEngine.Input.touchCount > button" in touch_mouse_guard,
        "only mouse buttons Unity maps from concurrent gameplay touches are suppressed")
require("get { return active && inGame; }" in mobile.split("public static bool MaskTouchMouse", 1)[1].split("\n\t}", 1)[0],
        "touch-simulated secondary clicks stay masked throughout gameplay even at low time scale")
for method in ("GetMouseButton(int button)", "GetMouseButtonDown(int button)", "GetMouseButtonUp(int button)"):
    body = mobile.split(f"public static bool {method}", 1)[1].split("\n\t}\n", 1)[0]
    require("IsTouchSimulatedMouseButton(button)" in body,
            f"{method.split('(')[0]} filters simulated secondary touch clicks")

camera_start = yandere.index(
    'if (!Input.GetButton("A") && !Input.GetButton("B") && !Input.GetButton("X") && '
    '!Input.GetButton("Y") && !StudentManager.Clock.UpdateBloom && '
    '(AimToggle || Input.GetMouseButton(1) || Aiming))'
)
camera_end = yandere.index("\n\t\t\t\tif (!Aiming &&", camera_start)
camera_gate = yandere[camera_start:camera_end]
require("Input.GetMouseButton(1)" in camera_gate and "AimToggle" in camera_gate and "Aiming = true;" in camera_gate,
        "right mouse and the existing controller aim toggle enter the camera aim path")

require("fingers[num3] = fingerId;" in mobile
        and "if (fingers[j] == fingerId)" in mobile
        and "lookFinger == fingerId" in mobile
        and "stickFinger == fingerId" in mobile,
        "virtual buttons, joystick, and camera-look ownership are released by matching finger ID")

require("sprintEnabled = !sprintEnabled;" in mobile
        and 'num == 5 && sprintEnabled' in mobile
        and 'key == KeyCode.LeftShift && MobileControls.SprintEnabled' in mobile,
        "the touch Run button toggles the Left Shift sprint input")
release_all = mobile.index("private void ReleaseAll()")
require("sprintEnabled = false;" in mobile[release_all:mobile.index("private int HitButton", release_all)]
        and "if (MobilePerformanceSettings.IsOpen) { ReleaseAll(); return; }" in mobile,
        "sprint and held mobile inputs are cleared when the performance panel opens or input is interrupted")
require("MenuControlsVisible" in mobile and "TutorialOpen" in mobile
        and "safeArea.xMax" in mobile and "safeArea.yMin" in mobile,
        "phone and tutorial UI switch to restricted controls and the layout respects Android safe areas")

options = read("Assets/Scripts/Assembly-CSharp/OptionGlobals.cs")
settings = read("Assets/Scripts/Assembly-CSharp/SettingsScript.cs")
camera = read("Assets/Scripts/Assembly-CSharp/RPG_Camera.cs")
require('PlayerPrefs.GetInt(key, 50)' in options and 'Mathf.Clamp(value, 1, 100)' in options
        and 'previous == 0 ? 50' in options and 'previous * 50f / 3f' in options,
        "camera sensitivity defaults to 50, migrates previous values, and stays within 1–100")
require('GUI.HorizontalSlider' in settings and 'OptionGlobals.Sensitivity = roundedValue;' in settings,
        "the in-game mobile settings screen has a working camera sensitivity slider")
require(camera.count('(float)OptionGlobals.Sensitivity * 0.6f') == 7,
        "the sensitivity value affects horizontal and vertical camera input")

performance = read("Assets/Scripts/Assembly-CSharp/MobilePerformanceSettings.cs")
require("Resources.FindObjectsOfTypeAll<SettingsScript>()" in performance
        and "instance.settingsPage.gameObject.activeInHierarchy" in performance
        and 'GUI.Button(SettingsRect,open?"Close mobile settings":"Mobile performance")' in performance
        and 'if (!PhoneSettingsVisible) { GUI.matrix=previousMatrix; return; }' in performance,
        "performance settings are opened only from the active in-game phone Settings page")
require("OwnsTouch(Vector2 touch)" in performance and "return IsOpen || instance.SettingsRect.Contains(point);" in performance,
        "the phone performance entry point and settings panel reserve their touches from gameplay input")
require("FindPhoneSettingsPage();" in performance and performance.count("FindPhoneSettingsPage();") == 2,
        "phone page discovery is cached on startup and scene changes instead of searching every frame")
require("OptionGlobals.DisableShadows = shadows == 0;" in performance
        and "settingsPage.QualityManager.UpdateShadows();" in performance,
        "Android shadow selections stay aligned with the game's directional-light shadow gate")
require("public static bool ShowFps" in performance and "MobilePerformanceSettings.ShowFps" in mobile
        and "clock.TimeText" not in performance,
        "the top-left FPS counter follows its saved option without duplicating the game clock")

school_scene = read("Assets/Scenes/SchoolScene.unity")
def serialized_component(component_id):
    match = re.search(
        rf"^--- !u!114 &{component_id}\n(.*?)(?=^--- !u!|\Z)",
        school_scene,
        re.M | re.S,
    )
    return match.group(1) if match else ""

tutorial_text = serialized_component("143211")
tutorial_shadow = serialized_component("144798")
tutorial_title = serialized_component("142004")
clock_time = serialized_component("142856")
clock_period = serialized_component("143642")
clock_day = serialized_component("144740")
require("mColor: {r: 1, g: 1, b: 1, a: 1}" in tutorial_text
        and "mEffectStyle: 1" in tutorial_text
        and "mEffectStyle: 0" in tutorial_shadow
        and "mEffectStyle: 1" in tutorial_title
        and all("mEffectStyle: 1" in label for label in (clock_time, clock_period, clock_day))
        and all("mColor: {r: 0.88235295, g: 0.49019608, b: 0.8039216, a: 1}" in label
                for label in (clock_time, clock_period, clock_day)),
        "tutorial and HUD labels keep their designed colors with restrained shadows instead of stacked black outlines")

print("Static mobile input checks passed. Touch behavior still requires Android device testing.")
