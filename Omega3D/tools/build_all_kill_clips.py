import bpy
import math
import os
import sys
from mathutils import Euler

BONES = [
    "Hips", "Spine", "Chest", "Neck", "Head",
    "LeftShoulder", "LeftUpperArm", "LeftLowerArm", "LeftHand",
    "RightShoulder", "RightUpperArm", "RightLowerArm", "RightHand",
    "LeftUpperLeg", "LeftLowerLeg", "LeftFoot", "LeftToes",
    "RightUpperLeg", "RightLowerLeg", "RightFoot", "RightToes",
]

SPECS = {
    "MX_Kill_snicker_roar": [
        (1, {}), (10, {"Spine": (10, 0, 0), "Chest": (8, 0, 0), "Head": (-12, 0, 0)}),
        (20, {"Spine": (-16, 0, 0), "Chest": (-20, 0, 0), "Neck": (-14, 0, 0), "Head": (-34, 0, 0), "LeftUpperArm": (-120, 0, -36), "RightUpperArm": (-120, 0, 36), "LeftLowerArm": (-34, 0, 0), "RightLowerArm": (-34, 0, 0)}),
        (32, {"Spine": (-12, 0, 4), "Head": (-28, 0, 6), "LeftUpperArm": (-114, 0, -42), "RightUpperArm": (-126, 0, 30)}),
        (45, {"Spine": (-14, 0, -4), "Head": (-30, 0, -6), "LeftUpperArm": (-126, 0, 28), "RightUpperArm": (-112, 0, -42)}),
        (60, {"Spine": (-8, 0, 0), "Head": (-18, 0, 0), "LeftUpperArm": (-70, 0, -20), "RightUpperArm": (-70, 0, 20)}),
    ],
    "MX_Kill_snicker_punch": [
        (1, {}), (12, {"Hips": (0, -8, 0), "Spine": (10, -10, 0), "Chest": (14, -16, 0), "Head": (8, -12, 0), "RightUpperArm": (52, -18, -20), "RightLowerArm": (-92, 0, 0)}),
        (21, {"Hips": (0, 12, 0), "Spine": (-12, 16, 0), "Chest": (-20, 24, 0), "Neck": (-6, 8, 0), "Head": (-12, 14, 0), "RightUpperArm": (-104, 10, 14), "RightLowerArm": (-6, 0, 0)}),
        (29, {"Spine": (-8, 10, 0), "Chest": (-12, 16, 0), "Head": (-8, 10, 0), "RightUpperArm": (-88, 8, 10), "RightLowerArm": (-16, 0, 0)}), (45, {}),
    ],
    "MX_Kill_snicker_smash": [
        (1, {}), (12, {"Spine": (-10, 0, 0), "Chest": (-8, 0, 0), "LeftUpperArm": (-150, 0, -20), "RightUpperArm": (-150, 0, 20), "LeftLowerArm": (-18, 0, 0), "RightLowerArm": (-18, 0, 0)}),
        (22, {"Spine": (22, 0, 0), "Chest": (28, 0, 0), "Head": (20, 0, 0), "LeftUpperArm": (-60, 0, -30), "RightUpperArm": (-60, 0, 30), "LeftLowerArm": (-10, 0, 0), "RightLowerArm": (-10, 0, 0)}),
        (34, {"Spine": (26, 0, 0), "Chest": (32, 0, 0), "Head": (24, 0, 0), "LeftUpperArm": (-45, 0, -34), "RightUpperArm": (-45, 0, 34)}), (50, {"Spine": (18, 0, 0), "Chest": (22, 0, 0)}),
    ],
    "MX_Kill_kabob_grab": [
        (1, {}), (14, {"Spine": (12, 0, 0), "Chest": (10, 0, 0), "LeftUpperArm": (-70, 0, -30), "RightUpperArm": (-70, 0, 30), "LeftLowerArm": (-80, 0, 0), "RightLowerArm": (-80, 0, 0)}),
        (28, {"Spine": (-6, 0, 0), "Chest": (-8, 0, 0), "Head": (-10, 0, 0), "LeftUpperArm": (-110, 0, -18), "RightUpperArm": (-110, 0, 18), "LeftLowerArm": (-95, 0, 0), "RightLowerArm": (-95, 0, 0)}),
        (45, {"Spine": (-4, 0, 0), "LeftUpperArm": (-106, 0, -20), "RightUpperArm": (-106, 0, 20), "LeftLowerArm": (-100, 0, 0), "RightLowerArm": (-100, 0, 0)}),
    ],
    "MX_Kill_kabob_bite": [
        (1, {"LeftUpperArm": (-106, 0, -20), "RightUpperArm": (-106, 0, 20), "LeftLowerArm": (-95, 0, 0), "RightLowerArm": (-95, 0, 0)}),
        (16, {"Spine": (-16, 0, 0), "Chest": (-14, 0, 0), "Neck": (-20, 0, 0), "Head": (-38, 0, 0)}),
        (28, {"Spine": (10, 0, 0), "Chest": (14, 0, 0), "Neck": (24, 0, 0), "Head": (46, 0, 0)}), (42, {"Spine": (14, 0, 0), "Head": (52, 0, 0)}), (55, {"Spine": (10, 0, 0), "Head": (42, 0, 0)}),
    ],
    "MX_Kill_omega_neckgrab": [
        (1, {}), (14, {"Spine": (10, 0, 0), "Chest": (8, 0, 0), "RightUpperArm": (-80, 0, 20), "RightLowerArm": (-70, 0, 0)}),
        (28, {"Spine": (-8, 0, 0), "Chest": (-10, 0, 0), "Head": (-8, 0, 0), "RightUpperArm": (-120, 0, 12), "RightLowerArm": (-55, 0, 0), "RightHand": (-10, 0, 0)}), (50, {}),
    ],
    "MX_Kill_omega_laserface": [
        (1, {"RightUpperArm": (-120, 0, 12), "RightLowerArm": (-55, 0, 0)}), (12, {"Head": (-6, 0, 0), "Neck": (-4, 0, 0)}),
        (24, {"Head": (-10, 0, 0), "Spine": (-4, 0, 0)}), (40, {"Head": (-8, 0, 0)}),
    ],
    "MX_Kill_omega_stomp_leg": [
        (1, {}), (14, {"RightUpperLeg": (-78, 0, 0), "RightLowerLeg": (96, 0, 0), "Spine": (8, 0, 0), "LeftUpperArm": (-20, 0, -16), "RightUpperArm": (-20, 0, 16)}),
        (24, {"RightUpperLeg": (18, 0, 0), "RightLowerLeg": (-6, 0, 0), "RightFoot": (18, 0, 0), "Spine": (-18, 0, 0), "Head": (-16, 0, 0)}), (45, {"RightUpperLeg": (8, 0, 0), "Spine": (-8, 0, 0)}),
    ],
    "MX_Kill_omega_catch_punch": [
        (1, {}), (12, {"Spine": (-6, -8, 0), "Chest": (-4, -10, 0), "LeftUpperArm": (-60, -20, -20), "LeftLowerArm": (-40, 0, 0)}),
        (24, {"Spine": (-10, 8, 0), "Chest": (-8, 12, 0), "LeftUpperArm": (-90, 10, -10), "LeftLowerArm": (-70, 0, 0), "RightUpperArm": (-30, 0, 18)}), (45, {}),
    ],
    "MX_Kill_omega_twist_arm": [
        (1, {"LeftUpperArm": (-90, 10, -10), "LeftLowerArm": (-70, 0, 0)}), (14, {"Spine": (-8, 14, 0), "Chest": (-10, 20, 0), "LeftUpperArm": (-100, 30, -8), "LeftLowerArm": (-80, 0, 0), "LeftHand": (0, 40, 0)}),
        (30, {"Spine": (-12, 24, 0), "Chest": (-14, 30, 0), "LeftUpperArm": (-110, 45, -6), "LeftLowerArm": (-85, 0, 0), "LeftHand": (0, 60, 0)}), (50, {}),
    ],
    "MX_Kill_omega_neckbreak": [
        (1, {}), (14, {"Spine": (10, 0, 0), "Chest": (8, 0, 0), "LeftUpperArm": (-80, 0, -20), "RightUpperArm": (-80, 0, 20), "LeftLowerArm": (-60, 0, 0), "RightLowerArm": (-60, 0, 0)}),
        (28, {"Spine": (-12, 0, 0), "Chest": (-10, 0, 0), "Head": (-14, 0, 0), "LeftUpperArm": (-130, 0, -12), "RightUpperArm": (-130, 0, 12), "LeftLowerArm": (-35, 0, 0), "RightLowerArm": (-35, 0, 0)}),
        (40, {"Spine": (-16, 10, 0), "Chest": (-12, 18, 0), "Head": (-18, 28, 0), "Neck": (-8, 20, 0)}), (55, {"Spine": (-12, 0, 0), "Head": (-16, 0, 0)}),
    ],
    "MX_Kill_teacher_pushdown": [
        (1, {}), (12, {"Spine": (8, 0, 0), "Chest": (10, 0, 0), "LeftUpperArm": (-80, 0, -16), "RightUpperArm": (-80, 0, 16), "LeftLowerArm": (-18, 0, 0), "RightLowerArm": (-18, 0, 0)}),
        (24, {"Spine": (-18, 0, 0), "Chest": (-22, 0, 0), "Head": (-14, 0, 0), "LeftUpperArm": (-120, 0, -10), "RightUpperArm": (-120, 0, 10), "LeftLowerArm": (-8, 0, 0), "RightLowerArm": (-8, 0, 0)}), (45, {"Spine": (-10, 0, 0)}),
    ],
    "MX_Kill_teacher_stab_body": [
        (1, {}), (14, {"RightUpperArm": (-130, 0, 18), "RightLowerArm": (-12, 0, 0), "Spine": (-8, -6, 0)}),
        (26, {"RightUpperArm": (-80, 10, 24), "RightLowerArm": (-20, 0, 0), "Spine": (14, 10, 0), "Chest": (12, 12, 0), "Head": (8, 6, 0)}), (45, {"RightUpperArm": (-95, 6, 20)}),
    ],
    "MX_Kill_teacher_glare": [
        (1, {"RightUpperArm": (-95, 6, 20)}), (18, {"Head": (-10, 18, 0), "Neck": (-6, 12, 0), "Spine": (-6, 6, 0), "Chest": (-4, 8, 0)}),
        (35, {"Head": (-12, 22, -4), "Neck": (-8, 14, 0)}), (55, {"Head": (-10, 20, -2)}),
    ],
    "MX_Kill_teacher_stab_face": [
        (1, {"Head": (-10, 20, 0)}), (12, {"RightUpperArm": (-140, 0, 14), "RightLowerArm": (-8, 0, 0), "Spine": (-10, 0, 0)}),
        (24, {"RightUpperArm": (-85, 0, 22), "RightLowerArm": (-24, 0, 0), "Spine": (16, 0, 0), "Chest": (14, 0, 0), "Head": (10, 0, 0)}), (40, {"Spine": (10, 0, 0)}),
    ],
    "MX_Kill_x_charge": [
        (1, {}), (10, {"Spine": (20, 0, 0), "Chest": (16, 0, 0), "Head": (14, 0, 0), "LeftUpperLeg": (-45, 0, 0), "RightUpperLeg": (-30, 0, 0), "LeftLowerLeg": (70, 0, 0), "RightLowerLeg": (50, 0, 0), "LeftUpperArm": (-60, 0, -20), "RightUpperArm": (-60, 0, 20)}),
        (22, {"Spine": (24, 0, 0), "Chest": (20, 0, 0), "Head": (16, 0, 0), "LeftUpperArm": (-80, 0, -24), "RightUpperArm": (-80, 0, 24)}), (40, {}),
    ],
    "MX_Kill_x_grab_neck": [
        (1, {}), (14, {"Spine": (-10, 0, 0), "Chest": (-14, 0, 0), "Head": (-10, 0, 0), "LeftUpperArm": (-120, 0, -12), "RightUpperArm": (-120, 0, 12), "LeftLowerArm": (-50, 0, 0), "RightLowerArm": (-50, 0, 0)}),
        (28, {"LeftLowerArm": (-65, 0, 0), "RightLowerArm": (-65, 0, 0), "Chest": (-16, 0, 0)}), (45, {"LeftLowerArm": (-60, 0, 0), "RightLowerArm": (-60, 0, 0)}),
    ],
    "MX_Kill_x_glitch": [
        (1, {"LeftUpperArm": (-120, 0, -12), "RightUpperArm": (-120, 0, 12)}), (10, {"Head": (-14, 10, 0), "Chest": (-10, 8, 0)}),
        (20, {"Head": (-10, -12, 0), "Chest": (-12, -10, 0)}), (30, {"Head": (-16, 8, 0), "Spine": (-8, 6, 0)}), (45, {"Head": (-12, 0, 0)}),
    ],
    "MX_Kill_aagar_leap": [
        (1, {}), (10, {"Spine": (18, 0, 0), "Chest": (14, 0, 0), "LeftUpperLeg": (-60, 0, 0), "RightUpperLeg": (-60, 0, 0), "LeftLowerLeg": (90, 0, 0), "RightLowerLeg": (90, 0, 0), "LeftUpperArm": (-70, 0, -22), "RightUpperArm": (-70, 0, 22)}),
        (22, {"Spine": (-22, 0, 0), "Chest": (-26, 0, 0), "Head": (-20, 0, 0), "LeftUpperArm": (-135, 0, -16), "RightUpperArm": (-135, 0, 16), "LeftLowerArm": (-18, 0, 0), "RightLowerArm": (-18, 0, 0)}), (45, {}),
    ],
    "MX_Kill_aagar_pin": [
        (1, {"Spine": (-14, 0, 0), "LeftUpperArm": (-125, 0, -16), "RightUpperArm": (-125, 0, 16)}), (16, {"Spine": (-22, 0, 0), "Chest": (-20, 0, 0), "Head": (-24, 0, 0), "LeftUpperArm": (-140, 0, -12), "RightUpperArm": (-140, 0, 12)}),
        (30, {"Head": (-18, 0, 0)}), (45, {"Head": (-22, 0, 0)}),
    ],
    "MX_Kill_aagar_bite": [
        (1, {"Head": (-20, 0, 0), "Neck": (-12, 0, 0)}), (12, {"Head": (-36, 0, 0), "Neck": (-22, 0, 0), "Spine": (-16, 0, 0), "Chest": (-18, 0, 0)}),
        (22, {"Head": (-24, 0, 0), "Spine": (8, 0, 0), "Chest": (10, 0, 0)}), (36, {"Head": (-38, 0, 0), "Neck": (-24, 0, 0), "Spine": (-18, 0, 0)}), (50, {"Head": (-26, 0, 0)}),
    ],
    "MX_Kill_exceller_impale": [
        (1, {}), (12, {"RightUpperArm": (-110, 0, 16), "RightLowerArm": (-14, 0, 0), "Spine": (-8, -8, 0)}),
        (24, {"RightUpperArm": (-75, 8, 22), "RightLowerArm": (-8, 0, 0), "Spine": (14, 12, 0), "Chest": (12, 14, 0), "Head": (8, 8, 0)}), (45, {"Spine": (8, 6, 0), "RightUpperArm": (-85, 6, 20)}),
    ],
    "MX_Kill_exceller_bite": [
        (1, {"Spine": (6, 0, 0)}), (14, {"Spine": (-14, 0, 0), "Chest": (-16, 0, 0), "Neck": (-18, 0, 0), "Head": (-34, 0, 0)}),
        (28, {"Spine": (10, 0, 0), "Chest": (12, 0, 0), "Neck": (20, 0, 0), "Head": (44, 0, 0)}), (45, {"Head": (38, 0, 0)}),
    ],
    "MX_Kill_sudden_lift": [
        (1, {}), (14, {"Spine": (14, 0, 0), "LeftUpperArm": (-80, 0, -24), "RightUpperArm": (-80, 0, 24), "LeftLowerArm": (-60, 0, 0), "RightLowerArm": (-60, 0, 0)}),
        (28, {"Spine": (-10, 0, 0), "Chest": (-8, 0, 0), "LeftUpperArm": (-150, 0, -10), "RightUpperArm": (-150, 0, 10), "LeftLowerArm": (-18, 0, 0), "RightLowerArm": (-18, 0, 0)}), (50, {}),
    ],
    "MX_Kill_sudden_squeeze": [
        (1, {"LeftUpperArm": (-150, 0, -10), "RightUpperArm": (-150, 0, 10)}), (14, {"LeftUpperArm": (-145, 0, -22), "RightUpperArm": (-145, 0, 22), "LeftLowerArm": (-55, 0, 0), "RightLowerArm": (-55, 0, 0), "Chest": (-14, 0, 0)}),
        (28, {"LeftLowerArm": (-70, 0, 0), "RightLowerArm": (-70, 0, 0), "Chest": (-18, 0, 0), "Spine": (-8, 0, 0)}), (45, {"Chest": (-16, 0, 0)}),
    ],
    "MX_Kill_sudden_throw": [
        (1, {"LeftUpperArm": (-145, 0, -18), "RightUpperArm": (-145, 0, 18)}), (12, {"Spine": (-18, 0, 0), "Chest": (-14, 0, 0), "LeftUpperArm": (-160, 0, -10), "RightUpperArm": (-160, 0, 10)}),
        (22, {"Spine": (22, 0, 0), "Chest": (26, 0, 0), "Head": (16, 0, 0), "LeftUpperArm": (-40, 0, -30), "RightUpperArm": (-40, 0, 30), "LeftLowerArm": (-10, 0, 0), "RightLowerArm": (-10, 0, 0)}), (45, {}),
    ],
    "MX_Kill_sudden_stomp": [
        (1, {}), (14, {"RightUpperLeg": (-80, 0, 0), "RightLowerLeg": (100, 0, 0), "Spine": (8, 0, 0)}),
        (24, {"RightUpperLeg": (16, 0, 0), "RightLowerLeg": (-4, 0, 0), "RightFoot": (18, 0, 0), "Spine": (-20, 0, 0), "Head": (-16, 0, 0)}), (45, {"Spine": (-10, 0, 0)}),
    ],
    "MX_Kill_hush_grab": [
        (1, {}), (12, {"Spine": (16, 0, 0), "Chest": (12, 0, 0), "LeftUpperArm": (-70, 0, -20), "RightUpperArm": (-70, 0, 20), "LeftLowerArm": (-60, 0, 0), "RightLowerArm": (-60, 0, 0)}),
        (24, {"Spine": (-10, 0, 0), "Chest": (-8, 0, 0), "LeftUpperArm": (-110, 0, -14), "RightUpperArm": (-110, 0, 14), "LeftLowerArm": (-80, 0, 0), "RightLowerArm": (-80, 0, 0)}), (40, {}),
    ],
    "MX_Kill_hush_punt": [
        (1, {"LeftUpperArm": (-100, 0, -14), "RightUpperArm": (-100, 0, 14)}), (12, {"RightUpperLeg": (-90, 0, 0), "RightLowerLeg": (110, 0, 0), "Spine": (-10, 0, 0)}),
        (22, {"RightUpperLeg": (30, 0, 0), "RightLowerLeg": (-10, 0, 0), "RightFoot": (20, 0, 0), "Spine": (14, 0, 0), "Chest": (12, 0, 0)}), (40, {"Spine": (6, 0, 0)}),
    ],
    "MX_Kill_hush_watch": [
        (1, {}), (20, {"Spine": (-4, 0, 0), "Chest": (-2, 0, 0), "Head": (-8, 0, 0), "LeftUpperArm": (-18, 0, -10), "RightUpperArm": (-18, 0, 10)}),
        (45, {"Head": (-6, 4, 0)}), (70, {"Head": (-8, -2, 0)}),
    ],
    "MX_Kill_echo_grab": [
        (1, {}), (14, {"Spine": (12, 0, 0), "Chest": (10, 0, 0), "LeftUpperArm": (-70, 0, -30), "RightUpperArm": (-70, 0, 30), "LeftLowerArm": (-80, 0, 0), "RightLowerArm": (-80, 0, 0)}),
        (28, {"Spine": (-6, 0, 0), "Chest": (-8, 0, 0), "Head": (-10, 0, 0), "LeftUpperArm": (-110, 0, -18), "RightUpperArm": (-110, 0, 18), "LeftLowerArm": (-95, 0, 0), "RightLowerArm": (-95, 0, 0)}), (45, {}),
    ],
    "MX_Kill_echo_bite": [
        (1, {"LeftUpperArm": (-106, 0, -20), "RightUpperArm": (-106, 0, 20), "LeftLowerArm": (-95, 0, 0), "RightLowerArm": (-95, 0, 0)}),
        (16, {"Spine": (-16, 0, 0), "Chest": (-14, 0, 0), "Neck": (-20, 0, 0), "Head": (-38, 0, 0)}),
        (28, {"Spine": (10, 0, 0), "Chest": (14, 0, 0), "Neck": (24, 0, 0), "Head": (46, 0, 0)}), (42, {"Spine": (14, 0, 0), "Head": (52, 0, 0)}), (55, {"Head": (42, 0, 0)}),
    ],
    "MX_Kill_tick_grab": [
        (1, {}), (12, {"Spine": (16, 0, 0), "Chest": (12, 0, 0), "LeftUpperArm": (-90, 0, -22), "RightUpperArm": (-90, 0, 22), "LeftLowerArm": (-40, 0, 0), "RightLowerArm": (-40, 0, 0)}),
        (26, {"Spine": (-14, 0, 0), "Chest": (-12, 0, 0), "Head": (-16, 0, 0), "LeftUpperArm": (-140, 0, -12), "RightUpperArm": (-140, 0, 12)}), (45, {}),
    ],
    "MX_Kill_tick_bite": [
        (1, {"Head": (-14, 0, 0)}), (14, {"Head": (-36, 0, 0), "Neck": (-20, 0, 0), "Spine": (-16, 0, 0), "Chest": (-14, 0, 0)}),
        (26, {"Head": (-24, 0, 0), "Spine": (8, 0, 0), "Chest": (10, 0, 0)}), (40, {"Head": (-34, 0, 0), "Spine": (-12, 0, 0)}), (55, {"Head": (-20, 0, 0)}),
    ],
}


def quat(angles):
    r = math.radians
    return Euler((r(angles[0]), r(angles[1]), r(angles[2])), "XYZ").to_quaternion()


def build(name, frames, outdir):
    arm = None
    for o in bpy.data.objects:
        if o.type == "ARMATURE":
            arm = o
            break
    if arm is None:
        raise RuntimeError("no armature")
    for a in list(bpy.data.actions):
        bpy.data.actions.remove(a)
    act = bpy.data.actions.new(name)
    arm.animation_data_create()
    arm.animation_data.action = act
    for frame, pose in frames:
        for bn in BONES:
            pb = arm.pose.bones.get(bn)
            if pb is None:
                continue
            pb.rotation_mode = "QUATERNION"
            pb.rotation_quaternion = quat(pose[bn] if bn in pose else (0, 0, 0))
            pb.keyframe_insert(data_path="rotation_quaternion", frame=frame, group=bn)
    dest = outdir
    os.makedirs(dest, exist_ok=True)
    bpy.ops.object.select_all(action="DESELECT")
    arm.select_set(True)
    bpy.context.view_layer.objects.active = arm
    bpy.ops.export_scene.fbx(
        filepath=os.path.join(dest, name + ".fbx"),
        use_selection=True,
        bake_anim=True,
        bake_anim_use_all_actions=True,
        bake_anim_force_startend_keying=True,
        bake_anim_step=1,
        add_leaf_bones=False,
        object_types={"ARMATURE"},
        axis_forward="-Z",
        axis_up="Y",
        path_mode="STRIP",
    )
    print("EXPORTED", name)


args = sys.argv[sys.argv.index("--") + 1:] if "--" in sys.argv else []
outdir = args[0] if args else "/tmp/kill"
names = args[1:] if len(args) > 1 else list(SPECS.keys())
for name in names:
    if name in SPECS:
        build(name, SPECS[name], outdir)
print("DONE")
