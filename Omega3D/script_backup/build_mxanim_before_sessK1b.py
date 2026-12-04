# SESSION J - real clip sets for the rigged MXs. Works on copies: imports a rigged FBX, keys a
# procedural, joint-by-joint action and exports ONLY the armature animation to
# Resources/Omega/Anims/MX_<Slot>_<who>.fbx, the names OmegaRig already plays by state.
import bpy, math, os, sys
from mathutils import Euler

BONES = ["Hips","Spine","Chest","Neck","Head",
         "LeftShoulder","LeftUpperArm","LeftLowerArm","LeftHand",
         "RightShoulder","RightUpperArm","RightLowerArm","RightHand",
         "LeftUpperLeg","LeftLowerLeg","LeftFoot","LeftToes",
         "RightUpperLeg","RightLowerLeg","RightFoot","RightToes"]

# who -> (amplitude, bounce, lean, sway, rate, squat, jitter)
PROF = {
 "pup":     (1.25, 1.70, 0.80, 1.20, 1.35, 0.75, 0.35),   # bouncy, low to the ground
 "omega":   (0.80, 0.45, 1.25, 0.75, 0.72, 1.00, 0.12),   # 090: heavy and tall, slow
 "teacher": (1.10, 0.55, 1.10, 0.90, 1.00, 1.00, 0.90),   # 030: jittery
 "vellum":  (1.05, 0.85, 0.85, 1.90, 0.95, 0.95, 0.20),   # dancer: lateral sway
 "kabob":   (0.75, 0.40, 1.35, 0.70, 0.68, 1.05, 0.10),   # heavy
 "tick":    (0.95, 0.55, 0.95, 0.60, 1.05, 1.00, 0.05),   # clockwork: squared-off timing
 "snicker": (1.15, 1.05, 0.95, 1.10, 1.15, 0.90, 0.55),
 "x":       (1.05, 1.15, 0.95, 1.00, 1.10, 0.95, 1.10),   # twitchy
}
DEF = (1.00, 0.85, 1.00, 0.95, 1.00, 1.00, 0.25)

RIG = "/Users/adhiparamkusham/MX Mortem/Assets/MXMortem/Resources/Omega/FinalModels"
OUT = "/Users/adhiparamkusham/MX Mortem/Assets/MXMortem/Resources/Omega/Anims"

def q(a): return Euler((math.radians(a[0]), math.radians(a[1]), math.radians(a[2])), "XYZ").to_quaternion()

def rebuild():
    bpy.ops.wm.read_factory_settings(use_empty=True)

def armature_of():
    for o in bpy.data.objects:
        if o.type == "ARMATURE": return o
    return None

def clip(arm, name, frames, fn, stepped=False):
    for a in list(bpy.data.actions): bpy.data.actions.remove(a)
    act = bpy.data.actions.new(name)
    arm.animation_data_create(); arm.animation_data.action = act
    for f in range(0, frames + 1, 2 if not stepped else 6):
        pose, hips_loc = fn(f / float(frames))
        for bn in BONES:
            pb = arm.pose.bones.get(bn)
            if pb is None: continue
            pb.rotation_mode = "QUATERNION"
            pb.rotation_quaternion = q(pose.get(bn, (0, 0, 0)))
            pb.keyframe_insert("rotation_quaternion", frame=f, group=bn)
        hb = arm.pose.bones.get("Hips")
        if hb is not None and hips_loc:
            hb.location = (0.0, 0.0, hips_loc)
            hb.keyframe_insert("location", frame=f, group="Hips")
    return act

def walk_fn(amp, bounce, lean, sway, rate, squat, jit, speed=1.0):
    # arm bones: X lowers the arm from the T-pose, Z swings it forward/back; legs: -X is a forward step,
    # -X on the shin is knee flexion. Every clip starts from arms hanging at the sides, never the T.
    def f(t):
        a = 2 * math.pi * t
        s, c = math.sin(a), math.cos(a)
        down = 56 + 8 * amp
        swing = 28 * amp
        p = {}
        p["Hips"] = (2 * lean, 4 * sway * s, 0)
        p["Spine"] = (4 * lean, 0, -3 * sway * s)
        p["Chest"] = (2 * lean, 0, -2 * sway * s)
        p["Neck"] = (-2 * lean, 2 * s, 0)
        p["Head"] = (-3 * lean, 3 * s, 0)
        p["LeftShoulder"] = (0, 0, -4)
        p["RightShoulder"] = (0, 0, 4)
        p["LeftUpperArm"] = (-down, 0, -swing * s)
        p["RightUpperArm"] = (-down, 0, swing * s)
        p["LeftLowerArm"] = (0, 0, -(18 + 10 * amp + 10 * amp * max(0, s)))
        p["RightLowerArm"] = (0, 0, (18 + 10 * amp + 10 * amp * max(0, -s)))
        p["LeftHand"] = (0, 0, -6); p["RightHand"] = (0, 0, 6)
        p["LeftUpperLeg"] = (-(26 * amp * rate) * s, 0, -3)
        p["RightUpperLeg"] = ((26 * amp * rate) * s, 0, 3)
        p["LeftLowerLeg"] = (-(8 + 40 * amp * rate * max(0, -s)) - 4 * squat, 0, 0)
        p["RightLowerLeg"] = (-(8 + 40 * amp * rate * max(0, s)) - 4 * squat, 0, 0)
        p["LeftFoot"] = (12 * max(0, s), 0, 0)
        p["RightFoot"] = (12 * max(0, -s), 0, 0)
        return p, -bounce * 0.035 * abs(c) - 0.02 * squat
    return f

def jog_fn(amp, bounce, lean, sway, rate, squat, jit):
    base = walk_fn(amp * 1.1, bounce * 1.3, lean * 1.7, sway, rate * 1.15, squat, jit)
    def f(t):
        p, z = base(t)
        # a runner's arms: elbows tight, hands pumping, body driving forward
        p["LeftUpperArm"] = (-(46 + 6 * amp), 0, p["LeftUpperArm"][2] * 1.5 - 12 * amp)
        p["RightUpperArm"] = (-(46 + 6 * amp), 0, p["RightUpperArm"][2] * 1.5 + 12 * amp)
        p["LeftLowerArm"] = (0, 0, -(62 + 12 * amp))
        p["RightLowerArm"] = (0, 0, (62 + 12 * amp))
        p["Spine"] = (14 * lean, 0, p["Spine"][2])
        p["Chest"] = (8 * lean, 0, p["Chest"][2])
        return p, z * 1.25
    return f

def idle_fn(amp, bounce, lean, sway, rate, squat, jit):
    def f(t):
        a = 2 * math.pi * t
        br = math.sin(a)
        turn = math.sin(a * 0.5 + 0.7) * 14
        down = 60 + 2 * br
        p = {}
        p["Hips"] = (0, 1.5 * sway * br, 0)
        p["Spine"] = (2 * lean + 1.6 * br * amp, 0, 0)
        p["Chest"] = (1 * lean - 2.0 * br * amp, 0, 1.5 * sway * br)
        p["Neck"] = (-1.5 * br * amp, turn * 0.3, 0)
        p["Head"] = (-2 * lean - 1.2 * br * amp + 2 * jit * math.sin(a * 7), turn, 0)
        p["LeftShoulder"] = (0, 0, -4)
        p["RightShoulder"] = (0, 0, 4)
        p["LeftUpperArm"] = (-down, 0, -5 * amp + 2 * br)
        p["RightUpperArm"] = (-down, 0, 5 * amp - 2 * br)
        p["LeftLowerArm"] = (0, 0, -(22 + 6 * amp + 3 * br))
        p["RightLowerArm"] = (0, 0, (22 + 6 * amp + 3 * br))
        p["LeftUpperLeg"] = (-3, 0, -2); p["RightUpperLeg"] = (-3, 0, 2)
        p["LeftLowerLeg"] = (-(8 + 6 * squat), 0, 0); p["RightLowerLeg"] = (-(8 + 6 * squat), 0, 0)
        p["LeftFoot"] = (4, 0, 0); p["RightFoot"] = (4, 0, 0)
        return p, -0.012 * br * bounce
    return f

def look_fn(amp, bounce, lean, sway, rate, squat, jit):
    def f(t):
        # search: stand tall, sweep the head, then fold forward and peer under things
        a = 2 * math.pi * t
        bend = max(0.0, math.sin(a - 1.2)) ** 1.5
        sweep = math.sin(a * 0.9 + 0.3) * 40
        p = {}
        p["Hips"] = (5 * bend, 0, 0)
        p["Spine"] = ((8 + 34 * bend) * lean, 0, 0)
        p["Chest"] = ((5 + 18 * bend) * lean, 0, 0)
        p["Neck"] = (-8 * bend, sweep * 0.3, 0)
        p["Head"] = ((4 - 30 * bend) * lean, sweep, 0)
        p["LeftShoulder"] = (0, 0, -4)
        p["RightShoulder"] = (0, 0, 4)
        p["LeftUpperArm"] = (-(62 - 18 * bend), 0, -(10 + 18 * bend) * amp)
        p["RightUpperArm"] = (-(62 - 18 * bend), 0, (10 + 18 * bend) * amp)
        p["LeftLowerArm"] = (0, 0, -(24 + 26 * bend) * amp)
        p["RightLowerArm"] = (0, 0, (24 + 26 * bend) * amp)
        p["LeftUpperLeg"] = (-(5 + 18 * bend), 0, -3)
        p["RightUpperLeg"] = (-(5 + 18 * bend), 0, 3)
        p["LeftLowerLeg"] = (-(10 + 30 * bend), 0, 0)
        p["RightLowerLeg"] = (-(10 + 30 * bend), 0, 0)
        p["LeftFoot"] = (6 + 10 * bend, 0, 0); p["RightFoot"] = (6 + 10 * bend, 0, 0)
        return p, -0.06 * bend - 0.01 * bounce
    return f

def attack_fn(amp, bounce, lean, sway, rate, squat, jit):
    def f(t):
        # wind up, lunge with both arms and the chest, snap back
        reach = 1.0 if 0.25 < t < 0.55 else (t / 0.25 if t <= 0.25 else max(0.0, 1 - (t - 0.55) / 0.35))
        reach = max(0.0, min(1.0, reach))
        wind = max(0.0, 1 - abs(t - 0.18) / 0.18)
        p = {}
        p["Hips"] = (7 * reach - 4 * wind, 0, 0)
        p["Spine"] = ((16 * reach - 6 * wind) * lean, 0, 0)
        p["Chest"] = ((10 * reach - 4 * wind) * lean, 0, 0)
        p["Neck"] = (-6 * reach, 0, 0)
        p["Head"] = (-10 * reach + 6 * wind, 0, 0)
        p["LeftShoulder"] = (0, 0, -6)
        p["RightShoulder"] = (0, 0, 6)
        p["LeftUpperArm"] = (-(50 - 30 * reach + 14 * wind), 0, -(20 + 55 * reach) * amp)
        p["RightUpperArm"] = (-(50 - 30 * reach + 14 * wind), 0, (20 + 55 * reach) * amp)
        p["LeftLowerArm"] = (0, 0, -(34 + 30 * reach) * amp)
        p["RightLowerArm"] = (0, 0, (34 + 30 * reach) * amp)
        p["LeftHand"] = (0, 0, -10 * reach); p["RightHand"] = (0, 0, 10 * reach)
        p["LeftUpperLeg"] = (-(6 + 24 * reach), 0, -4)
        p["RightUpperLeg"] = (-(6 + 24 * reach), 0, 4)
        p["LeftLowerLeg"] = (-(10 + 34 * reach), 0, 0)
        p["RightLowerLeg"] = (-(10 + 34 * reach), 0, 0)
        p["LeftFoot"] = (6 + 12 * reach, 0, 0); p["RightFoot"] = (6 + 12 * reach, 0, 0)
        return p, -0.07 * reach
    return f

CLIPS = [("MX_Idle", 96, idle_fn, False), ("MX_Walk", 36, walk_fn, False),
         ("MX_Jog", 24, jog_fn, False), ("MX_Look", 84, look_fn, False),
         ("MX_Attack", 48, attack_fn, False)]

def export(arm, name, who):
    os.makedirs(OUT, exist_ok=True)
    bpy.ops.object.select_all(action="DESELECT")
    arm.select_set(True); bpy.context.view_layer.objects.active = arm
    bpy.ops.export_scene.fbx(filepath=os.path.join(OUT, name + "_" + who + ".fbx"),
        use_selection=True, bake_anim=True, bake_anim_use_all_actions=True,
        bake_anim_force_startend_keying=True, bake_anim_step=1, add_leaf_bones=False,
        object_types={"ARMATURE"}, axis_forward="-Z", axis_up="Y", path_mode="STRIP")

args = sys.argv[sys.argv.index("--") + 1:] if "--" in sys.argv else []
todo = args[0].split(",") if args else ["vellum", "kabob", "tick"]
files = {}
for f in os.listdir(RIG):
    if f.endswith("_Gameplay_Rigged.fbx"): files[f[:-20]] = f
NAME = {"omega": "Omega090", "teacher": "Omega030", "snicker": "Snickee"}
for who in todo:
    stem = NAME.get(who, who.capitalize() if who not in NAME else who)
    fbx = files.get(stem) or files.get(who.capitalize())
    if not fbx:
        print("SKIP no rig for", who); continue
    prof = PROF.get(who, DEF)
    rebuild()
    bpy.ops.import_scene.fbx(filepath=os.path.join(RIG, fbx))
    arm = armature_of()
    if arm is None:
        print("SKIP no armature", who); continue
    for slot, frames, fn, stepped in CLIPS:
        clip(arm, slot, frames, fn(*prof), stepped)
        export(arm, slot, who)
    print("MXANIM", who, "clips", len(CLIPS))
print("DONE")
