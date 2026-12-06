"""Static source checks for the Occult Knife attack lifecycle investigation."""

from pathlib import Path
import re


ROOT = Path(__file__).resolve().parents[2]


def read(path):
    return (ROOT / path).read_text(encoding="utf-8")


def require(condition, description):
    if not condition:
        raise AssertionError(description)
    print(f"PASS: {description}")


attack = read("Assets/Scripts/Assembly-CSharp/AttackManagerScript.cs")
weapon = read("Assets/Scripts/Assembly-CSharp/WeaponScript.cs")
student = read("Assets/Scripts/Assembly-CSharp/StudentScript.cs")
ragdoll = read("Assets/Scripts/Assembly-CSharp/RagdollScript.cs")
low_poly = read("Assets/Scripts/Assembly-CSharp/LowPolyStudentScript.cs")
quality = read("Assets/Scripts/Assembly-CSharp/QualityManagerScript.cs")
yandere = read("Assets/Scripts/Assembly-CSharp/YandereScript.cs")
scene = read("Assets/Scenes/SchoolScene.unity")
blood_effect = read("Assets/Prefab/BloodEffect.prefab")
chan_prefab = read("Assets/Prefab/StudentChan.prefab")
kun_prefab = read("Assets/Prefab/StudentKun.prefab")

attack_setup = attack.split("public void Attack(GameObject victim, WeaponScript weapon)", 1)[1].split(
    "private void Update()", 1
)[0]
require("YandereAnim[AnimName].time = 0f" in attack_setup
        and "YandereAnim.CrossFade(AnimName)" in attack_setup
        and "VictimAnim[VictimAnimName].time = 0f" in attack_setup
        and "VictimAnim.CrossFade(VictimAnimName)" in attack_setup,
        "manager starts both attack clips once from time zero")
require("if (!IsAttacking())" in attack and "VictimAnim.CrossFade(VictimAnimName);" in attack,
        "manager reapplies the victim crossfade while an attack is active")
completion = attack.split("if (AttackTimer > YandereAnim[AnimName].length)", 1)[1].split(
    "private void SpecialEffect", 1
)[0]
require(completion.index("TargetStudent.BecomeRagdoll()") < completion.index("Victim = null")
        and "AnimName = null" in completion and "VictimAnimName = null" in completion,
        "attack completion activates the ragdoll before clearing the active target and clip names")

loop = attack.split("private void LoopCheck(WeaponScript weapon)", 1)[1].split(
    "private void CheckForSpecialCase", 1
)[0]
require('Input.GetButtonDown("X")' in loop
        and "YandereAnim[AnimName].time > 3.5333333f" in loop
        and "YandereAnim[AnimName].time < 4.1666665f" in loop
        and "YandereAnim[AnimName].time = LoopStart / 30f;" in loop
        and "VictimAnim[VictimAnimName].time = LoopStart / 30f;" in loop,
        "knife loop rewinds both clips only after a timed X press")
require("Loop = false;" in loop,
        "knife loop flag clears in the rewind branch without another input")
require("Loop = false;" not in attack_setup and "Loop = false;" not in completion,
        "Attack setup and normal completion do not independently clear a stale loop flag")

require("if (Yandere.SanityBased)" in student
        and "Yandere.AttackManager.Attack(Character, Yandere.EquippedWeapon);" in student
        and "if (SanityBased)\n\t\t\t{\n\t\t\t\treturn;" in yandere,
        "manager and legacy direct-stab routes are gated by opposite SanityBased states")
require("if (StopAnimation && Student.CharacterAnimation.isPlaying)" in ragdoll
        and "Student.CharacterAnimation.Stop();" in ragdoll,
        "ragdoll update stops the victim character animation when StopAnimation is enabled")

require(re.search(r"Student\.MyRenderer\.enabled = false;\s+MyMesh\.enabled = true;", low_poly)
        and re.search(r"Student\.MyRenderer\.enabled = true;\s+MyMesh\.enabled = false;", low_poly),
        "low detail logic swaps the main and low-poly renderers exclusively")
require("LowPoly.transform.parent = Hips;" in student
        and "LowPoly.transform.localPosition = new Vector3(0f, -1f, 0f);" in student,
        "ragdoll setup reparents the existing low-poly mesh under the same hips")
require(re.search(r"StudentManager\.Students\[i\]\.LowPoly\.MyMesh\.enabled = false;\s+StudentManager\.Students\[i\]\.MyRenderer\.enabled = true;", quality),
        "turning low detail off restores the main renderer and disables the low-poly renderer")

require("else if (WeaponID == 8)" in weapon
        and "base.gameObject.GetComponent<ParticleSystem>().Play();" in weapon
        and "Object.Instantiate" not in weapon.split("else if (WeaponID == 8)", 1)[1].split("else if", 1)[0],
        "Occult Knife effect plays its attached particle system rather than instantiating a figure")
require("if (weapon.WeaponID == 8 && GameGlobals.Paranormal)" in attack
        and "Yandere.TargetStudent.Ragdoll.Sacrifice = true;" in attack,
        "manager's Occult Knife effect is limited to the Paranormal completion branch")
legacy_hit = yandere.split('if (AttackPhase == 1)', 1)[1].split('AttackTimer += Time.deltaTime;', 1)[0]
require("TargetStudent.BloodSpray.SetActive(true);" in legacy_hit
        and "if (EquippedWeapon.WeaponID == 8)" in legacy_hit
        and "EquippedWeapon.Effect();" in legacy_hit,
        "legacy direct-stab route activates the victim blood spray and its separate ID 8 effect")
require("guid: 1bace0333de2b3a4fa718fb8b26b993a" in scene,
        "manager scene reference resolves to the shared BloodEffect prefab")
require(len(re.findall(r"^ParticleSystem:$", blood_effect, re.M)) == 3
        and len(re.findall(r"^ParticleSystemRenderer:$", blood_effect, re.M)) == 3
        and blood_effect.count("m_CastShadows: 1") == 3,
        "shared BloodEffect has three particle renderers configured to cast shadows")
require(blood_effect.count("playOnAwake: 1") == 3
        and blood_effect.count("looping: 0") == 3,
        "shared BloodEffect particles auto-start on instantiation but do not loop")

ritual_particle = re.search(r"--- !u!198 &140615\nParticleSystem:\n(.*?)(?=\n--- !u!)", scene, re.S)
ritual_renderer = re.search(r"--- !u!199 &140930\nParticleSystemRenderer:\n(.*?)(?=\n--- !u!)", scene, re.S)
require(ritual_particle is not None and "looping: 0" in ritual_particle.group(1)
        and "playOnAwake: 0" in ritual_particle.group(1)
        and ritual_renderer is not None and "m_CastShadows: 1" in ritual_renderer.group(1),
        "RitualKnife has one attached non-looping, manual-play particle system with shadow casting")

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

for path, prefab in (("StudentChan", chan_prefab), ("StudentKun", kun_prefab)):
    docs = re.split(r"(?=^--- !u!)", prefab, flags=re.M)
    match = re.search(r"^  BloodSpray: \{fileID: (\d+)\}$", prefab, re.M)
    require(match is not None, f"{path} serializes its direct-hit BloodSpray object")
    goid = match.group(1)
    go = next(doc for doc in docs if re.match(rf"^--- !u!1 &{goid}$", doc, re.M))
    components = re.findall(r"^  - component: \{fileID: (\d+)\}$", go, re.M)
    ps = next(doc for doc in docs if any(re.match(rf"^--- !u!198 &{cid}$", doc, re.M) for cid in components))
    ps_renderer = next(doc for doc in docs if any(re.match(rf"^--- !u!199 &{cid}$", doc, re.M) for cid in components))
    require("playOnAwake: 1" in ps and "looping: 0" in ps
            and "m_CastShadows: 1" in ps_renderer,
            f"{path} direct-hit BloodSpray auto-starts once and its renderer casts shadows")
