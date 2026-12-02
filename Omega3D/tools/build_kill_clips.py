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
    "MX_Kill_snicker_scream": [
        (1, {}),
        (10, {"Spine": (12, 0, 0), "Chest": (8, 0, 0), "Head": (-15, 0, 0), "LeftUpperArm": (-24, 0, -12), "RightUpperArm": (-24, 0, 12)}),
        (18, {"Hips": (0, 0, 0), "Spine": (-15, 0, 0), "Chest": (-18, 0, 0), "Neck": (-12, 0, 0), "Head": (-32, 0, 0),
              "LeftUpperArm": (-118, 0, -34), "RightUpperArm": (-118, 0, 34), "LeftLowerArm": (-38, 0, 0), "RightLowerArm": (-38, 0, 0),
              "LeftUpperLeg": (8, 0, 0), "RightUpperLeg": (8, 0, 0)}),
        (24, {"Spine": (-11, 0, 3), "Chest": (-14, 0, -3), "Neck": (-8, 0, 0), "Head": (-26, 0, 6),
              "LeftUpperArm": (-112, 0, -40), "RightUpperArm": (-124, 0, 30), "LeftLowerArm": (-46, 0, 0), "RightLowerArm": (-30, 0, 0)}),
        (34, {"Spine": (-13, 0, -3), "Chest": (-16, 0, 3), "Neck": (-10, 0, 0), "Head": (-29, 0, -6),
              "LeftUpperArm": (-124, 0, 28), "RightUpperArm": (-110, 0, -40), "LeftLowerArm": (-30, 0, 0), "RightLowerArm": (-46, 0, 0)}),
        (48, {"Spine": (-6, 0, 0), "Chest": (-8, 0, 0), "Neck": (-5, 0, 0), "Head": (-14, 0, 0),
              "LeftUpperArm": (-70, 0, -18), "RightUpperArm": (-70, 0, 18), "LeftLowerArm": (-25, 0, 0), "RightLowerArm": (-25, 0, 0)}),
        (60, {}),
    ],
    "MX_Kill_snicker_punch": [
        (1, {}),
        (12, {"Hips": (0, -8, 0), "Spine": (10, -10, 0), "Chest": (14, -16, 0), "Head": (8, -12, 0),
              "RightUpperArm": (52, -18, -20), "RightLowerArm": (-92, 0, 0), "LeftUpperArm": (-18, 0, -14)}),
        (21, {"Hips": (0, 12, 0), "Spine": (-12, 16, 0), "Chest": (-20, 24, 0), "Neck": (-6, 8, 0), "Head": (-12, 14, 0),
              "RightUpperArm": (-104, 10, 14), "RightLowerArm": (-6, 0, 0), "RightHand": (-12, 0, 0), "LeftUpperArm": (-40, 0, -22)}),
        (29, {"Spine": (-8, 10, 0), "Chest": (-12, 16, 0), "Head": (-8, 10, 0), "RightUpperArm": (-88, 8, 10), "RightLowerArm": (-16, 0, 0)}),
        (45, {}),
    ],
    "MX_Kill_snicker_stomp": [
        (1, {}),
        (12, {"Hips": (0, 0, 0), "Spine": (8, 0, 0), "RightUpperLeg": (-76, 0, 0), "RightLowerLeg": (96, 0, 0), "RightFoot": (-22, 0, 0),
              "LeftUpperLeg": (-6, 0, 0), "LeftLowerLeg": (12, 0, 0), "LeftUpperArm": (-28, 0, -18), "RightUpperArm": (-28, 0, 18)}),
        (20, {"RightUpperLeg": (-88, 0, 0), "RightLowerLeg": (108, 0, 0), "Spine": (12, 0, 0), "Head": (14, 0, 0)}),
        (27, {"Hips": (0, 0, 0), "Spine": (-16, 0, 0), "Chest": (-12, 0, 0), "Head": (-18, 0, 0),
              "RightUpperLeg": (14, 0, 0), "RightLowerLeg": (-6, 0, 0), "RightFoot": (16, 0, 0), "LeftLowerLeg": (20, 0, 0)}),
        (40, {"Spine": (-6, 0, 0), "RightUpperLeg": (6, 0, 0), "RightLowerLeg": (8, 0, 0)}),
        (60, {}),
    ],
    "MX_Kill_kabob_lift": [
        (1, {}),
        (12, {"Hips": (0, 0, 0), "Spine": (16, 0, 0), "Chest": (10, 0, 0), "Head": (18, 0, 0),
              "LeftUpperLeg": (-46, 0, -6), "RightUpperLeg": (-46, 0, 6), "LeftLowerLeg": (72, 0, 0), "RightLowerLeg": (72, 0, 0),
              "LeftUpperArm": (-52, 0, -20), "RightUpperArm": (-52, 0, 20), "LeftLowerArm": (-62, 0, 0), "RightLowerArm": (-62, 0, 0)}),
        (24, {"Spine": (10, 0, 0), "Chest": (6, 0, 0), "Head": (22, 0, 0), "LeftUpperArm": (-84, 0, -14), "RightUpperArm": (-84, 0, 14),
              "LeftLowerArm": (-78, 0, 0), "RightLowerArm": (-78, 0, 0), "LeftUpperLeg": (-28, 0, 0), "RightUpperLeg": (-28, 0, 0)}),
        (42, {"Hips": (0, 0, 0), "Spine": (-10, 0, 0), "Chest": (-8, 0, 0), "Neck": (-8, 0, 0), "Head": (-16, 0, 0),
              "LeftUpperArm": (-158, 0, -10), "RightUpperArm": (-158, 0, 10), "LeftLowerArm": (-18, 0, 0), "RightLowerArm": (-18, 0, 0),
              "LeftUpperLeg": (-8, 0, 0), "RightUpperLeg": (-8, 0, 0)}),
        (60, {"Spine": (-8, 0, 0), "Head": (-12, 0, 0), "LeftUpperArm": (-152, 0, -10), "RightUpperArm": (-152, 0, 10)}),
    ],
    "MX_Kill_kabob_maw": [
        (1, {"Spine": (-8, 0, 0), "Head": (-12, 0, 0), "LeftUpperArm": (-152, 0, -10), "RightUpperArm": (-152, 0, 10)}),
        (18, {"Spine": (-16, 0, 0), "Chest": (-14, 0, 0), "Neck": (-22, 0, 0), "Head": (-38, 0, 0),
              "LeftUpperArm": (-142, 0, -18), "RightUpperArm": (-142, 0, 18), "LeftLowerArm": (-24, 0, 0), "RightLowerArm": (-24, 0, 0)}),
        (34, {"Spine": (-20, 0, 0), "Chest": (-16, 0, 0), "Neck": (-26, 0, 0), "Head": (-44, 0, 0),
              "LeftUpperArm": (-136, 0, -22), "RightUpperArm": (-136, 0, 22)}),
        (50, {"Spine": (-18, 0, 0), "Neck": (-24, 0, 0), "Head": (-42, 0, 0), "LeftUpperArm": (-138, 0, -20), "RightUpperArm": (-138, 0, 20)}),
    ],
    "MX_Kill_kabob_eat": [
        (1, {"Spine": (-18, 0, 0), "Neck": (-24, 0, 0), "Head": (-42, 0, 0), "LeftUpperArm": (-138, 0, -20), "RightUpperArm": (-138, 0, 20)}),
        (18, {"Spine": (10, 0, 0), "Chest": (14, 0, 0), "Neck": (26, 0, 0), "Head": (48, 0, 0),
              "LeftUpperArm": (-96, 0, -24), "RightUpperArm": (-96, 0, 24), "LeftLowerArm": (-56, 0, 0), "RightLowerArm": (-56, 0, 0)}),
        (26, {"Spine": (16, 0, 0), "Chest": (18, 0, 0), "Neck": (30, 0, 0), "Head": (56, 0, 0),
              "LeftUpperArm": (-88, 0, -26), "RightUpperArm": (-88, 0, 26)}),
        (36, {"Spine": (10, 0, 0), "Chest": (12, 0, 0), "Neck": (22, 0, 0), "Head": (42, 0, 0),
              "LeftLowerArm": (-66, 0, 0), "RightLowerArm": (-66, 0, 0)}),
        (46, {"Spine": (14, 0, 0), "Chest": (16, 0, 0), "Neck": (26, 0, 0), "Head": (50, 0, 0)}),
        (60, {"Spine": (10, 0, 0), "Chest": (12, 0, 0), "Neck": (20, 0, 0), "Head": (38, 0, 0)}),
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
    dest = os.path.join(outdir, name)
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
outdir = args[0] if args else "/Users/adhiparamkusham/MX Mortem/Assets/MXMortem/Resources/Omega/Anims/Kill"
for name, frames in SPECS.items():
    if len(args) > 1 and name not in args[1:]:
        continue
    build(name, frames, outdir)
print("DONE")
