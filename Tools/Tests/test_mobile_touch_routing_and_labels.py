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

labels = re.search(r'Labels = new string\[Count\] \{([^}]+)\}', mobile)
require(labels is not None, "mobile controls define one display label per virtual button")
if labels is not None:
    actual_labels = [value.strip().strip('"') for value in labels.group(1).split(",")]
    require(actual_labels == ["E", "Q", "F", "R", "LCtrl", "LShift", "C", "Enter", "RMB"],
            "all nine virtual button labels match their configured keyboard or mouse bindings")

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
    '(Input.GetAxis("LT") > 0.5f || Input.GetMouseButton(1)))'
)
camera_end = yandere.index("\n\t\t\t\tif (!Aiming &&", camera_start)
camera_gate = yandere[camera_start:camera_end]
require("Input.GetMouseButton(1)" in camera_gate and "Aiming = true;" in camera_gate,
        "right mouse alone enters the in-game camera aim path; LB only changes phone options")

require("fingers[num3] = fingerId;" in mobile
        and "if (fingers[j] == fingerId)" in mobile
        and "lookFinger == fingerId" in mobile
        and "stickFinger == fingerId" in mobile,
        "virtual buttons, joystick, and camera-look ownership are released by matching finger ID")

print("Static mobile input checks passed. Touch behavior still requires Android device testing.")
