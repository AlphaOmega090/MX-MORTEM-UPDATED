import bpy, sys, math
from mathutils import Vector
args = sys.argv[sys.argv.index("--")+1:]
for path in args:
    bpy.ops.wm.read_factory_settings(use_empty=True)
    bpy.ops.import_scene.fbx(filepath=path)
    print("=====", path.split("/")[-1])
    print("  unit scale_length=%.4f" % bpy.context.scene.unit_settings.scale_length)
    arms=[o for o in bpy.data.objects if o.type=="ARMATURE"]
    for a in arms:
        print("  ARM %r scale=%s loc=%s matrix_scale=%s" % (a.name, tuple(round(v,4) for v in a.scale), tuple(round(v,3) for v in a.location), tuple(round(v,4) for v in a.matrix_world.to_scale())))
        bn=[b.name for b in a.data.bones]
        print("  bones=%d %s" % (len(bn), bn[:6]))
        # height of rig in world space
        mn=Vector((1e9,)*3); mx=Vector((-1e9,)*3)
        for b in a.data.bones:
            for p in (b.head_local, b.tail_local):
                w=a.matrix_world @ p
                for i in range(3):
                    mn[i]=min(mn[i],w[i]); mx[i]=max(mx[i],w[i])
        print("  rig bbox min=%s max=%s size=%s" % (tuple(round(v,3) for v in mn), tuple(round(v,3) for v in mx), tuple(round(v,3) for v in (mx-mn))))
    acts=[ac for ac in bpy.data.actions]
    for ac in acts[:2]:
        paths={}
        try:
            fcs=list(ac.fcurves)
        except Exception:
            fcs=[]
        for fc in fcs:
            key=fc.data_path.split('"')[1] if '"' in fc.data_path else fc.data_path
            paths.setdefault(key, set()).add(fc.data_path.rsplit(".",1)[-1])
        print("  ACTION %r fcurves=%d bones=%d sample=%s" % (ac.name, len(fcs), len(paths), list(paths.items())[:3]))
        # hips translation range
        for fc in fcs:
            if 'Hips' in fc.data_path and fc.data_path.endswith("location"):
                vals=[kp.co[1] for kp in fc.keyframe_points]
                print("     HIPS loc idx=%d range=%.4f..%.4f" % (fc.array_index, min(vals), max(vals)))
