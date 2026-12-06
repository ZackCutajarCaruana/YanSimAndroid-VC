"""Static checks for the repair changes; does not replace Unity import/build tests."""

from pathlib import Path
import re
import sys


ROOT = Path(__file__).resolve().parents[2]


def read(path):
    return (ROOT / path).read_text(encoding="utf-8")


def require(condition, description):
    if not condition:
        raise AssertionError(description)
    print(f"PASS: {description}")


scene = read("Assets/Scenes/SchoolScene.unity")
gate = read("Assets/Scripts/Assembly-CSharp/ReleaseDebugOverlayGate.cs")
notification = read("Assets/Prefab/Notification.prefab")
gui_atlas = read("Assets/Prefab/GUI.prefab")
ui_shader = read("Assets/Resources/shaders/Unlit_Transparent Colored.shader")
ui_shader_meta = read("Assets/Resources/shaders/Unlit_Transparent Colored.shader.meta")
gui_material = read("Assets/Material/GUI.mat")
student = read("Assets/Prefab/StudentChan.prefab")
uniform = read("Assets/Resources/aoi_v0111/materials/f02_schoolwear_200_h.mat")
uniform_shader = read("Assets/Shader/Toon_Lighted Outline Overlay Multiple Textures.shader")
uniform_shader_meta = read("Assets/Shader/Toon_Lighted Outline Overlay Multiple Textures.shader.meta")
mobile_input = read("Assets/Scripts/Assembly-CSharp/MobileInput.cs")
rpg_camera = read("Assets/Scripts/Assembly-CSharp/RPG_Camera.cs")
input_manager = read("ProjectSettings/InputManager.asset")

gate_component = re.search(
    r"--- !u!114 &245650892\nMonoBehaviour:\n(.*?)(?=\n--- !u!)", scene, re.S
)
require(gate_component is not None, "debug overlay gate component is serialized")
gate_block = gate_component.group(1)
require("guid: 19af4c9e6dbe4aeb9fc30d7fa87d3d50" in gate_block,
        "scene gate references the gate script GUID")
require("m_GameObject: {fileID: 245650887}" in gate_block,
        "gate is attached to the Screen Space Overlay Canvas")
require(all(f"- {{fileID: {go_id}}}" in gate_block for go_id in ("1444584229", "1161830767")),
        "gate targets only Panel and StudentDebugInfo")
require(all(re.search(rf"^--- !u!1 &{go_id}$", scene, re.M)
            for go_id in ("1444584229", "1161830767")),
        "both gated panel GameObjects exist in the scene")
require("Application.isEditor || (Debug.isDebugBuild && !Application.isMobilePlatform)" in gate,
        "diagnostics remain enabled in Editor and desktop development builds, and stay hidden on mobile")

require("guid: 053552059665eb24a9105beffe7be701" in notification
        and "mSpriteName: Square" in notification,
        "notification background uses the GUI atlas Square sprite")
require("- name: Square" in gui_atlas,
        "GUI atlas defines the Square sprite")

require("guid: 6c9933ab5096309439b81de95750ac5b" in ui_shader_meta
        and "guid: 6c9933ab5096309439b81de95750ac5b" in gui_material,
        "GUI material resolves to the edited UI shader")
require("fixed4 color : COLOR" in ui_shader
        and "o.color = v.color" in ui_shader
        and "tex2D(_MainTex, i.uv) * i.color" in ui_shader,
        "UI shader passes and applies mesh vertex tint")
require("ZWrite Off" in ui_shader and "Blend SrcAlpha OneMinusSrcAlpha" in ui_shader,
        "UI shader uses transparent compositing without depth writes")

require("guid: 6b923e378965db0449bd283658e4760c" in student,
        "StudentChan references the investigated schoolwear material")
require("guid: 4d0fcf0ce46a0984986bb26fc4e8d0e3" in uniform
        and "guid: 4d0fcf0ce46a0984986bb26fc4e8d0e3" in uniform_shader_meta,
        "schoolwear material resolves to the edited overlay shader")
require(all(token in uniform_shader for token in (
    "_OverlayTex", "_OverlayTex1", "_BlendAmount", "_BlendAmount1",
    "saturate(_BlendAmount)", "saturate(_BlendAmount1)")),
        "character shader samples both scripted overlay layers")

require('Input.GetAxis("Mouse X")' in rpg_camera
        and 'Input.GetAxis("Mouse Y")' in rpg_camera,
        "RPG camera reads the legacy mouse-look axes")
require('Application.isMobilePlatform && name == "Mouse X"' in mobile_input
        and 'UnityEngine.Input.GetAxis("GamepadLookX")' in mobile_input
        and 'UnityEngine.Input.GetAxisRaw("GamepadLookX")' in mobile_input,
        "mobile look input forwards the dedicated horizontal gamepad axis")
require('Application.isMobilePlatform && name == "Mouse Y"' in mobile_input
        and 'UnityEngine.Input.GetAxis("GamepadLookY")' in mobile_input
        and 'UnityEngine.Input.GetAxisRaw("GamepadLookY")' in mobile_input,
        "mobile look input forwards the dedicated vertical gamepad axis")

def input_axis(name):
    match = re.search(
        rf"- serializedVersion: 3\n    m_Name: {re.escape(name)}\n(.*?)(?=\n  - serializedVersion: 3|\Z)",
        input_manager,
        re.S,
    )
    return match.group(1) if match else None

look_x = input_axis("GamepadLookX")
look_y = input_axis("GamepadLookY")
require(look_x is not None and "type: 2" in look_x and "axis: 3" in look_x,
        "horizontal gamepad look is mapped to joystick axis 3")
require(look_y is not None and "type: 2" in look_y and "axis: 4" in look_y,
        "vertical gamepad look is mapped to joystick axis 4")

print("Static checks passed. C# compilation, Unity shader compilation and runtime behavior are not tested here.")
