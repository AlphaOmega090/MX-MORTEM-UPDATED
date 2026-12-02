# SESSION K1b - clip sets built from EACH rig's own bone axes.
#
# SESSION J assumed one convention for all rigs: local X lowers an arm, Z swings it, -X steps a
# leg forward. That was true of two of the thirteen rigs; on the rest the same numbers drove the
# skin 18-30 m out of shape, so those clips were pulled and the rigs fell back to their own
# animation. Here every bone is probed first: it is turned 12 deg about each of its local X/Y/Z in
# turn, the movement of its tail is measured, and "lower the arm", "swing the leg forward", "fold
# the knee" are converted into the axis and sign that actually produce them ON THAT RIG.
#
# Clips are then keyed on the measured axes. Every sampled frame is checked against the skinned
# bounds: a clip that tears the skin out of a person-sized box is logged as a failure and NOT
# written, so a bad build can never replace a rig's working animation again.
#   Blender -b --factory-startup --python build_mxanim.py -- teacher,omega,...
import bpy, math, os, sys, json
from mathutils import Vector, Quaternion

BONES = ["Hips","Spine","Chest","Neck","Head",
         "LeftShoulder","LeftUpperArm","LeftLowerArm","LeftHand",
         "RightShoulder","RightUpperArm","RightLowerArm","RightHand",
         "LeftUpperLeg","LeftLowerLeg","LeftFoot","LeftToes",
         "RightUpperLeg","RightLowerLeg","RightFoot","RightToes"]

# who -> (amplitude, bounce, lean, sway, rate, squat, jitter)
PROF = {
 "pup":     (1.25, 1.70, 0.80, 1.20, 1.35, 0.75, 0.35),
 "omega":   (0.80, 0.45, 1.25, 0.75, 0.72, 1.00, 0.12),
 "teacher": (1.10, 0.55, 1.10, 0.90, 1.00, 1.00, 0.90),
 "vellum":  (1.05, 0.85, 0.85, 1.90, 0.95, 0.95, 0.20),
 "kabob":   (0.75, 0.40, 1.35, 0.70, 0.68, 1.05, 0.10),
 "tick":    (0.95, 0.55, 0.95, 0.60, 1.05, 1.00, 0.05),
 "snicker": (1.15, 1.05, 0.95, 1.10, 1.15, 0.90, 0.55),
 "x":       (1.05, 1.15, 0.95, 1.00, 1.10, 0.95, 1.10),
}
DEF = (1.00, 0.85, 1.00, 0.95, 1.00, 1.00, 0.25)

RIG = "/Users/adhiparamkusham/MX Mortem/Assets/MXMortem/Resources/Omega/FinalModels"
OUT = "/Users/adhiparamkusham/MX Mortem/Assets/MXMortem/Resources/Omega/Anims"
REPORT = "/Users/adhiparamkusham/MX Mortem/Omega3D/script_backup/mxanim_k1b.json"

UNIT = [Vector((1, 0, 0)), Vector((0, 1, 0)), Vector((0, 0, 1))]
UP = Vector((0, 0, 1))
PROBE_DEG = 30.0        # a bigger turn than 12 deg so a near-twist axis cannot win on noise
MAX_SPAN = 4.2          # a person-sized model: the skinned box may not exceed this (metres)
MIN_SPAN = 0.9


def armature_of():
    for o in bpy.data.objects:
        if o.type == "ARMATURE":
            return o
    return None


# ------------------------------------------------------------------ probing
def clear_pose(arm):
    for pb in arm.pose.bones:
        pb.rotation_mode = "QUATERNION"
        pb.rotation_quaternion = Quaternion()
        pb.location = (0, 0, 0)
        pb.scale = (1, 1, 1)
    bpy.context.view_layer.update()


def probe(arm, bn, target):
    """the local axis + sign whose 12 deg turn moves this bone's tail most toward target"""
    pb = arm.pose.bones.get(bn)
    if pb is None:
        return None
    clear_pose(arm)
    base = pb.tail.copy()
    best, score = None, 0.0
    for ai in range(3):
        for s in (1.0, -1.0):
            pb.rotation_quaternion = Quaternion(UNIT[ai], math.radians(PROBE_DEG) * s)
            bpy.context.view_layer.update()
            d = pb.tail - base
            pb.rotation_quaternion = Quaternion()
            bpy.context.view_layer.update()
            if d.length < 1e-6:
                continue
            c = d.normalized().dot(target)
            # only a rotation that carries the tail TOWARD the target counts, and among those the
            # strongest wins: taking the largest absolute dot instead picked the mirror axis, which
            # lowered an arm the wrong way and swung it backwards (that is what K1b shipped)
            if c > score:
                score, best = c, UNIT[ai] * s
    return best


def probe_twist(arm, bn):
    """the axis that turns the bone on its own length: it moves the tail the least"""
    pb = arm.pose.bones.get(bn)
    if pb is None:
        return None
    clear_pose(arm)
    base = pb.tail.copy()
    best, least = None, 1e9
    for ai in range(3):
        pb.rotation_quaternion = Quaternion(UNIT[ai], math.radians(PROBE_DEG))
        bpy.context.view_layer.update()
        d = (pb.tail - base).length
        pb.rotation_quaternion = Quaternion()
        bpy.context.view_layer.update()
        if d < least:
            least, best = d, UNIT[ai]
    return best


def probe_move(arm, bn, target):
    """the bone-local translation axis that carries the bone toward target (the hip bob)"""
    pb = arm.pose.bones.get(bn)
    if pb is None:
        return None
    clear_pose(arm)
    base = pb.head.copy()
    best, score = None, 0.0
    for ai in range(3):
        for s in (1.0, -1.0):
            pb.location = UNIT[ai] * 0.05 * s
            bpy.context.view_layer.update()
            d = pb.head - base
            pb.location = (0, 0, 0)
            bpy.context.view_layer.update()
            if d.length < 1e-6:
                continue
            c = d.normalized().dot(target)
            if c > score:
                score, best = c, UNIT[ai] * s
    return best


def facing_of(arm):
    """the way the character looks, from its toes: the one direction the rest pose always tells"""
    clear_pose(arm)
    dirs = []
    for f, t in (("LeftFoot", "LeftToes"), ("RightFoot", "RightToes")):
        pf, pt = arm.pose.bones.get(f), arm.pose.bones.get(t)
        if pf is not None and pt is not None:
            d = pt.head - pf.head
            d.z = 0
            if d.length > 1e-4:
                dirs.append(d.normalized())
    if not dirs:
        return Vector((0, -1, 0))
    v = Vector((0, 0, 0))
    for d in dirs:
        v += d
    return v.normalized() if v.length > 1e-5 else Vector((0, -1, 0))


def axes_for(arm):
    """every semantic direction this rig can express, converted to its own local axes"""
    facing = facing_of(arm)
    right = UP.cross(facing).normalized()
    ax = {}
    for b in ("LeftUpperArm", "RightUpperArm"):
        ax[b] = {"lower": probe(arm, b, -UP), "swing": probe(arm, b, facing),
                 "twist": probe_twist(arm, b)}
    for b in ("LeftLowerArm", "RightLowerArm"):
        ax[b] = {"flex": probe(arm, b, (facing + UP * 0.25).normalized()),
                 "twist": probe_twist(arm, b)}
    for b in ("LeftHand", "RightHand"):
        ax[b] = {"flex": probe(arm, b, facing)}
    for b in ("LeftShoulder", "RightShoulder"):
        ax[b] = {"lift": probe(arm, b, -UP), "twist": probe_twist(arm, b)}
    for b in ("LeftUpperLeg", "RightUpperLeg"):
        ax[b] = {"swing": probe(arm, b, facing), "side": probe(arm, b, right),
                 "twist": probe_twist(arm, b)}
    for b in ("LeftLowerLeg", "RightLowerLeg"):
        ax[b] = {"knee": probe(arm, b, -facing), "twist": probe_twist(arm, b)}
    for b in ("LeftFoot", "RightFoot"):
        ax[b] = {"pitch": probe(arm, b, UP), "twist": probe_twist(arm, b)}
    for b in ("Hips", "Spine", "Chest", "Neck", "Head"):
        ax[b] = {"pitch": probe(arm, b, facing), "side": probe(arm, b, right),
                 "twist": probe_twist(arm, b)}
    ax["_hips_up"] = probe_move(arm, "Hips", UP)
    return facing, right, ax


# ------------------------------------------------------------------ keying
def build_q(ax, bone, sem):
    q = Quaternion()
    axes = ax.get(bone, {})
    for k, deg in sem.items():
        a = axes.get(k)
        if a is None or abs(deg) < 1e-6:
            continue
        q = q @ Quaternion(a, math.radians(deg))
    return q


POSE_OK = {"moved": False, "d": 0.0}


def bind(arm, act):
    """Blender 4.4+ evaluates an action only through a bound slot; without one the action is
    stored but plays as the rest pose, and both the bounds guard below and the FBX bake then
    export a clip that does nothing."""
    arm.animation_data_create()
    ad = arm.animation_data
    ad.action = act
    try:
        if hasattr(act, "slots"):
            slot = act.slots[0] if len(act.slots) else act.slots.new(id_type='OBJECT', name=arm.name)
            ad.action_slot = slot
    except Exception as e:
        print("SLOTERR", e)


def clip(arm, ax, name, frames, fn, step=2):
    for a in list(bpy.data.actions):
        bpy.data.actions.remove(a)
    act = bpy.data.actions.new(name)
    bind(arm, act)
    for f in range(0, frames + 1, step):
        pose, hips_up = fn(f / float(frames))
        for bn in BONES:
            pb = arm.pose.bones.get(bn)
            if pb is None:
                continue
            pb.rotation_mode = "QUATERNION"
            pb.rotation_quaternion = build_q(ax, bn, pose.get(bn, {}))
            pb.keyframe_insert("rotation_quaternion", frame=f, group=bn)
        # no bone translation is written at all: a translation channel is the one thing that
        # survived Blender intact but came out of Unity's importer as metres of displacement
        hb = arm.pose.bones.get("Hips")
        if hb is not None:
            hb.location = (0, 0, 0)
    # prove the action is actually driving the rig: a hand that never moves means every curve is
    # identity and the clip would play as the rest pose in Unity (that is what went wrong in K1b)
    hand = arm.pose.bones.get("LeftHand")
    hs = []
    for fr in (0, max(1, frames // 4), max(1, frames // 2), max(1, 3 * frames // 4)):
        bpy.context.scene.frame_set(fr)
        bpy.context.view_layer.update()
        if hand is not None:
            hs.append(hand.tail.copy())
    POSE_OK["d"] = max((h - hs[0]).length for h in hs[1:]) if len(hs) > 1 else 0.0
    POSE_OK["moved"] = POSE_OK["d"] > 0.01
    print("MXPOSE %s moved=%s d=%.3f handZ=%.3f" %
          (name, POSE_OK["moved"], POSE_OK["d"], hs[0].z if hs else 0.0))
    bpy.context.scene.frame_set(0)
    return act


def walk_fn(amp, bounce, lean, sway, rate, squat, jit):
    def f(t):
        a = 2 * math.pi * t
        s, c = math.sin(a), math.cos(a)
        lower = 62 + 6 * amp
        swing = 26 * amp
        p = {}
        p["Hips"] = {"pitch": 2 * lean, "side": 4 * sway * s}
        p["Spine"] = {"pitch": 4 * lean, "side": -3 * sway * s}
        p["Chest"] = {"pitch": 2 * lean, "side": -2 * sway * s}
        p["Neck"] = {"pitch": -2 * lean, "twist": 5 * s}
        p["Head"] = {"pitch": -3 * lean, "twist": 6 * s}
        p["LeftShoulder"] = {"lift": 2}
        p["RightShoulder"] = {"lift": 2}
        p["LeftUpperArm"] = {"lower": lower, "swing": -swing * s}
        p["RightUpperArm"] = {"lower": lower, "swing": swing * s}
        p["LeftLowerArm"] = {"flex": 20 + 8 * amp + 10 * amp * max(0, -s)}
        p["RightLowerArm"] = {"flex": 20 + 8 * amp + 10 * amp * max(0, s)}
        p["LeftHand"] = {"flex": 5}
        p["RightHand"] = {"flex": 5}
        p["LeftUpperLeg"] = {"swing": 26 * amp * rate * s, "side": 2}
        p["RightUpperLeg"] = {"swing": -26 * amp * rate * s, "side": -2}
        p["LeftLowerLeg"] = {"knee": 8 + 40 * amp * rate * max(0, -s) + 4 * squat}
        p["RightLowerLeg"] = {"knee": 8 + 40 * amp * rate * max(0, s) + 4 * squat}
        p["LeftFoot"] = {"pitch": 12 * max(0, s)}
        p["RightFoot"] = {"pitch": 12 * max(0, -s)}
        return p, -bounce * 0.030 * abs(c) - 0.015 * squat
    return f


def jog_fn(amp, bounce, lean, sway, rate, squat, jit):
    base = walk_fn(amp * 1.1, bounce * 1.3, lean * 1.7, sway, rate * 1.15, squat, jit)

    def f(t):
        p, z = base(t)
        for b, sgn in (("Left", 1), ("Right", -1)):
            ua = p[b + "UpperArm"]
            ua["lower"] = 44 + 5 * amp
            ua["swing"] = ua.get("swing", 0) * 1.5 + sgn * 12 * amp
            p[b + "LowerArm"] = {"flex": 62 + 12 * amp}
        p["Spine"] = {"pitch": 14 * lean, "side": p["Spine"]["side"]}
        p["Chest"] = {"pitch": 8 * lean, "side": p["Chest"]["side"]}
        return p, z * 1.25
    return f


def idle_fn(amp, bounce, lean, sway, rate, squat, jit):
    def f(t):
        a = 2 * math.pi * t
        br = math.sin(a)
        turn = math.sin(a * 0.5 + 0.7) * 14
        p = {}
        p["Hips"] = {"side": 1.5 * sway * br}
        p["Spine"] = {"pitch": 2 * lean + 1.6 * br * amp, "side": 1.2 * sway * br}
        p["Chest"] = {"pitch": 1 * lean - 2.0 * br * amp, "side": 1.5 * sway * br}
        p["Neck"] = {"pitch": -1.5 * br * amp, "twist": turn * 0.3}
        p["Head"] = {"pitch": -2 * lean - 1.2 * br * amp + 2 * jit * math.sin(a * 7),
                     "twist": turn}
        p["LeftShoulder"] = {"lift": 2}
        p["RightShoulder"] = {"lift": 2}
        p["LeftUpperArm"] = {"lower": 66 + 2 * br, "swing": -4 * amp + 2 * br}
        p["RightUpperArm"] = {"lower": 66 + 2 * br, "swing": 4 * amp - 2 * br}
        p["LeftLowerArm"] = {"flex": 24 + 6 * amp + 3 * br}
        p["RightLowerArm"] = {"flex": 24 + 6 * amp + 3 * br}
        p["LeftUpperLeg"] = {"swing": 2}
        p["RightUpperLeg"] = {"swing": 2}
        p["LeftLowerLeg"] = {"knee": 8 + 6 * squat}
        p["RightLowerLeg"] = {"knee": 8 + 6 * squat}
        p["LeftFoot"] = {"pitch": 3}
        p["RightFoot"] = {"pitch": 3}
        return p, -0.012 * br * bounce
    return f


def look_fn(amp, bounce, lean, sway, rate, squat, jit):
    def f(t):
        a = 2 * math.pi * t
        bend = max(0.0, math.sin(a - 1.2)) ** 1.5
        sweep = math.sin(a * 0.9 + 0.3) * 40
        p = {}
        p["Hips"] = {"pitch": 5 * bend}
        p["Spine"] = {"pitch": (8 + 34 * bend) * lean}
        p["Chest"] = {"pitch": (5 + 18 * bend) * lean}
        p["Neck"] = {"pitch": -8 * bend, "twist": sweep * 0.35}
        p["Head"] = {"pitch": (4 - 30 * bend) * lean, "twist": sweep}
        p["LeftShoulder"] = {"lift": 2}
        p["RightShoulder"] = {"lift": 2}
        p["LeftUpperArm"] = {"lower": 64 - 20 * bend, "swing": -(10 + 18 * bend) * amp}
        p["RightUpperArm"] = {"lower": 64 - 20 * bend, "swing": (10 + 18 * bend) * amp}
        p["LeftLowerArm"] = {"flex": (24 + 26 * bend) * amp}
        p["RightLowerArm"] = {"flex": (24 + 26 * bend) * amp}
        p["LeftUpperLeg"] = {"swing": 3 + 12 * bend}
        p["RightUpperLeg"] = {"swing": 3 + 12 * bend}
        p["LeftLowerLeg"] = {"knee": 10 + 30 * bend}
        p["RightLowerLeg"] = {"knee": 10 + 30 * bend}
        p["LeftFoot"] = {"pitch": 5 + 8 * bend}
        p["RightFoot"] = {"pitch": 5 + 8 * bend}
        return p, -0.06 * bend - 0.01 * bounce
    return f


def attack_fn(amp, bounce, lean, sway, rate, squat, jit):
    def f(t):
        reach = 1.0 if 0.25 < t < 0.55 else (t / 0.25 if t <= 0.25 else max(0.0, 1 - (t - 0.55) / 0.35))
        reach = max(0.0, min(1.0, reach))
        wind = max(0.0, 1 - abs(t - 0.18) / 0.18)
        p = {}
        p["Hips"] = {"pitch": 7 * reach - 4 * wind}
        p["Spine"] = {"pitch": (16 * reach - 6 * wind) * lean}
        p["Chest"] = {"pitch": (10 * reach - 4 * wind) * lean}
        p["Neck"] = {"pitch": -6 * reach}
        p["Head"] = {"pitch": -10 * reach + 6 * wind, "twist": 8 * reach}
        p["LeftShoulder"] = {"lift": 4}
        p["RightShoulder"] = {"lift": 4}
        p["LeftUpperArm"] = {"lower": 58 - 34 * reach + 10 * wind,
                             "swing": -(20 + 45 * reach) * amp}
        p["RightUpperArm"] = {"lower": 58 - 34 * reach + 10 * wind,
                              "swing": (20 + 45 * reach) * amp}
        p["LeftLowerArm"] = {"flex": (40 + 30 * reach) * amp}
        p["RightLowerArm"] = {"flex": (40 + 30 * reach) * amp}
        p["LeftHand"] = {"flex": 10 * reach}
        p["RightHand"] = {"flex": 10 * reach}
        p["LeftUpperLeg"] = {"swing": 4 + 20 * reach}
        p["RightUpperLeg"] = {"swing": 4 + 20 * reach}
        p["LeftLowerLeg"] = {"knee": 10 + 34 * reach}
        p["RightLowerLeg"] = {"knee": 10 + 34 * reach}
        p["LeftFoot"] = {"pitch": 5 + 10 * reach}
        p["RightFoot"] = {"pitch": 5 + 10 * reach}
        return p, -0.06 * reach
    return f


CLIPS = [("MX_Idle", 96, idle_fn), ("MX_Walk", 36, walk_fn),
         ("MX_Jog", 24, jog_fn), ("MX_Look", 84, look_fn),
         ("MX_Attack", 48, attack_fn)]


# ------------------------------------------------------------------ bounds guard
def skinned_span():
    deps = bpy.context.evaluated_depsgraph_get()
    mn = Vector((1e9, 1e9, 1e9))
    mx = Vector((-1e9, -1e9, -1e9))
    for o in bpy.data.objects:
        if o.type != "MESH":
            continue
        oe = o.evaluated_get(deps)
        me = oe.to_mesh()
        mw = oe.matrix_world
        for v in me.vertices:
            p = mw @ v.co
            for i in range(3):
                if p[i] < mn[i]:
                    mn[i] = p[i]
                if p[i] > mx[i]:
                    mx[i] = p[i]
        oe.to_mesh_clear()
    if mn.x > mx.x:
        return None, None
    return mn, mx


def check_action(frames):
    bad = []
    for fr in range(0, frames + 1, max(1, frames // 6)):
        bpy.context.scene.frame_set(fr)
        bpy.context.view_layer.update()
        mn, mx = skinned_span()
        if mn is None:
            return ["no mesh"]
        size = mx - mn
        span = Vector((size.x, size.y, size.z)).length
        print("MXSPAN fr=%d span=%.2f c=(%.2f,%.2f,%.2f)" %
              (fr, span, (mn.x + mx.x) / 2, (mn.y + mx.y) / 2, (mn.z + mx.z) / 2))
        if span > MAX_SPAN or span < MIN_SPAN:
            bad.append("frame %d span %.2f m" % (fr, span))
    return bad


def export(arm, name, who):
    os.makedirs(OUT, exist_ok=True)
    bpy.ops.object.select_all(action="DESELECT")
    arm.select_set(True)
    bpy.context.view_layer.objects.active = arm
    bpy.ops.export_scene.fbx(filepath=os.path.join(OUT, name + "_" + who + ".fbx"),
                             use_selection=True, bake_anim=True, bake_anim_use_all_actions=True,
                             bake_anim_force_startend_keying=True, bake_anim_step=1,
                             add_leaf_bones=False, object_types={"ARMATURE"},
                             axis_forward="-Z", axis_up="Y", path_mode="STRIP")


args = sys.argv[sys.argv.index("--") + 1:] if "--" in sys.argv else []
todo = args[0].split(",") if args else ["teacher"]
files = {}
for f in os.listdir(RIG):
    if f.endswith("_Gameplay_Rigged.fbx"):
        files[f[:-20]] = f
NAME = {"omega": "Omega090", "teacher": "Omega030", "snicker": "Snickee"}
report = {}
if os.path.exists(REPORT):
    try:
        report = json.load(open(REPORT))
    except Exception:
        report = {}

for who in todo:
    stem = NAME.get(who, who.capitalize())
    fbx = files.get(stem) or files.get(who.capitalize())
    if not fbx:
        print("SKIP no rig for", who)
        continue
    bpy.ops.wm.read_factory_settings(use_empty=True)
    bpy.ops.import_scene.fbx(filepath=os.path.join(RIG, fbx))
    arm = armature_of()
    if arm is None:
        print("SKIP no armature", who)
        continue
    facing, right, ax = axes_for(arm)
    ent = {"rig": fbx, "facing": [round(v, 3) for v in facing], "clips": {}, "axes": {}}
    for b, sem in ax.items():
        if b.startswith("_"):
            continue
        ent["axes"][b] = {k: ([round(v, 2) for v in a] if a is not None else None)
                          for k, a in sem.items()}
    print("MXAXES", who, "facing", tuple(round(v, 2) for v in facing))
    prof = PROF.get(who, DEF)
    kept = 0
    for slot, frames, fn in CLIPS:
        clip(arm, ax, slot, frames, fn(*prof))
        if not POSE_OK["moved"]:
            print("MXFAIL", who, slot, "action evaluates to the rest pose")
            ent["clips"][slot] = "FAIL rest"
            continue
        bad = check_action(frames)
        if bad:
            print("MXFAIL", who, slot, "; ".join(bad[:3]))
            ent["clips"][slot] = "FAIL " + bad[0]
        else:
            export(arm, slot, who)
            ent["clips"][slot] = "ok"
            kept += 1
    report[who] = ent
    print("MXANIM", who, "clips ok", kept, "of", len(CLIPS))

with open(REPORT, "w") as fh:
    json.dump(report, fh, indent=1)
print("DONE")
