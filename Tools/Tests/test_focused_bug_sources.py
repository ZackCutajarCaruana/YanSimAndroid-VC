"""Static source checks for the purple-student and Occult Knife investigations."""

from pathlib import Path
import re


ROOT = Path(__file__).resolve().parents[2]


def read(path):
    return (ROOT / path).read_text(encoding="utf-8")


def require(condition, description):
    if not condition:
        raise AssertionError(description)
    print(f"PASS: {description}")


chan = read("Assets/Prefab/StudentChan.prefab")
kun = read("Assets/Prefab/StudentKun.prefab")
chan_material = read("Assets/Resources/aoi_v0111/materials/f02_schoolwear_200_h.mat")
kun_material = read("Assets/Resources/taichi/materials/m01_schoolwear_000_h_c.mat")
chan_shader_meta = read("Assets/Shader/Toon_Lighted Outline Overlay Multiple Textures.shader.meta")
kun_shader_meta = read("Assets/Shader/Toon_Lighted Outline Overlay.shader.meta")
graphics = read("ProjectSettings/GraphicsSettings.asset")
attack = read("Assets/Scripts/Assembly-CSharp/AttackManagerScript.cs")
scene = read("Assets/Scenes/SchoolScene.unity")

require("guid: 6b923e378965db0449bd283658e4760c" in chan,
        "StudentChan assigns the traced schoolwear material")
require("guid: 4d0fcf0ce46a0984986bb26fc4e8d0e3" in chan_material
        and "guid: 4d0fcf0ce46a0984986bb26fc4e8d0e3" in chan_shader_meta,
        "StudentChan material shader GUID resolves to its shader asset")
require("guid: b555bdfc963d26c47b791bd469eb240c" in chan_material,
        "StudentChan material has its expected base texture reference")
require("guid: 690fda3271f388c4597ddecc2ba5401b" in kun,
        "StudentKun assigns the traced schoolwear material")
require("guid: d1603686050c990429f2a777c844c049" in kun_material
        and "guid: d1603686050c990429f2a777c844c049" in kun_shader_meta,
        "StudentKun material shader GUID resolves to its shader asset")
require("m_CustomRenderPipeline: {fileID: 0}" in graphics,
        "project graphics settings select the built-in render pipeline")

clip_paths = [
    "Assets/AnimationClip/f02_knifeLowSanityA_00.anim",
    "Assets/AnimationClip/f02_knifeLowSanityB_00.anim",
    "Assets/AnimationClip/f02_knifeMedSanityA_00.anim",
    "Assets/AnimationClip/f02_knifeMedSanityB_00.anim",
    "Assets/AnimationClip/f02_knifeHighSanityA_00.anim",
    "Assets/AnimationClip/f02_knifeHighSanityB_00.anim",
    "Assets/AnimationClip/f02_knifeStealthA_00.anim",
    "Assets/AnimationClip/f02_knifeStealthB_00.anim",
]
for path in clip_paths:
    clip = read(path)
    require("m_LoopTime: 0" in clip and "m_Events: []" in clip,
            f"{Path(path).name} has no loop flag or animation events")

require('Input.GetButtonDown("X")' in attack
        and "YandereAnim[AnimName].time > 3.5333333f" in attack
        and "YandereAnim[AnimName].time < 4.1666665f" in attack
        and "LoopStart = 106f;" in attack
        and "YandereAnim[AnimName].time = LoopStart / 30f;" in attack
        and "Loop = false" in attack,
        "AttackManager rewind requires the timed X-input path and clears its loop flag")
require("looping: 0" in scene and "playOnAwake: 0" in scene,
        "serialized scene includes a non-looping, non-auto-playing particle system")
require("m_CastShadows: 1" in scene,
        "serialized scene includes a particle renderer configured to cast shadows")
