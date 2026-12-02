# Render one exported clip on its own rig, front view: the clip FBX is imported beside the rig and
# its evaluated pose is copied bone by bone (Blender 4.4 slotted actions make re-binding fiddly).
#   Blender -b --factory-startup --python render_anim.py -- <rig.fbx> <clip.fbx> <out.png> [frame]
import bpy, sys
a = sys.argv[sys.argv.index("--")+1:]
rig_path, clip_path, out_png = a[0], a[1], a[2]
frame = int(a[3]) if len(a) > 3 else 0
bpy.ops.wm.read_factory_settings(use_empty=True)
bpy.ops.import_scene.fbx(filepath=rig_path)
arm = next(o for o in bpy.data.objects if o.type == "ARMATURE")
bpy.ops.import_scene.fbx(filepath=clip_path)
cl = [o for o in bpy.data.objects if o.type == "ARMATURE" and o != arm]
cl = cl[0] if cl else None
tot = 0
for ac in bpy.data.actions:
    for lay in getattr(ac, "layers", []):
        for st in lay.strips:
            for cb in getattr(st, "channelbags", []):
                tot += len(cb.fcurves)
    tot += len(getattr(ac, "fcurves", []))
print("CURVES", tot, "actions", [x.name for x in bpy.data.actions])
if cl is not None:
    for pb in cl.pose.bones:
        print("CLIPBONE", pb.name, tuple(round(v,3) for v in pb.matrix_basis.to_quaternion()))
sc = bpy.context.scene
for f in (frame, frame + 6, frame + 12):
    sc.frame_set(f)
    bpy.context.view_layer.update()
    if cl is not None:
        for pb in cl.pose.bones:
            tgt = arm.pose.bones.get(pb.name)
            if tgt is not None:
                tgt.matrix_basis = pb.matrix_basis.copy()
        bpy.context.view_layer.update()
    for bn in ("Hips", "LeftUpperArm", "LeftLowerArm", "LeftHand", "LeftFoot", "RightFoot"):
        pb = arm.pose.bones.get(bn)
        if pb: print("F%d %-14s head=(%.3f,%.3f,%.3f) tail=(%.3f,%.3f,%.3f)" % (f, bn, *pb.head, *pb.tail))
sc.frame_set(frame)
bpy.context.view_layer.update()
if cl is not None:
    for pb in cl.pose.bones:
        tgt = arm.pose.bones.get(pb.name)
        if tgt is not None:
            tgt.matrix_basis = pb.matrix_basis.copy()
sc.render.engine = "BLENDER_WORKBENCH"
sc.display.shading.light = "STUDIO"
sc.display.shading.color_type = "TEXTURE"
sc.render.resolution_x = 512; sc.render.resolution_y = 640
cam = bpy.data.objects.new("Cam", bpy.data.cameras.new("Cam"))
sc.collection.objects.link(cam); sc.camera = cam
cam.data.type = "ORTHO"; cam.data.ortho_scale = 2.2
cam.location = (0, -4.5, 0.9); cam.rotation_euler = (1.5708, 0, 0)
sc.render.filepath = out_png
bpy.ops.render.render(write_still=True)
print("WROTE", out_png)
