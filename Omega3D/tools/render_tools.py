# Render each of the three utility tools on its own, front / side / three-quarter, to find the working end.
import bpy, sys, os, mathutils

def clear(): bpy.ops.wm.read_factory_settings(use_empty=True)
def bounds(objs):
    pts = []
    for o in objs: pts += [o.matrix_world @ v.co for v in o.data.vertices]
    return (mathutils.Vector((min(p[i] for p in pts) for i in range(3))),
            mathutils.Vector((max(p[i] for p in pts) for i in range(3))))

out = sys.argv[sys.argv.index("--") + 1]
d = os.path.expanduser("~/Downloads/")
clear(); bpy.ops.import_scene.gltf(filepath=d + "utility_rig.glb")
objs = [o for o in bpy.data.objects if o.type == 'MESH']
bpy.context.view_layer.objects.active = objs[0]
for o in objs: o.select_set(True)
bpy.ops.mesh.separate(type='LOOSE')
parts = [o for o in bpy.data.objects if o.type == 'MESH']
groups = {'magnet': [], 'grapple': [], 'laser': []}
for o in parts:
    a, b = bounds([o]); cx = (a.x + b.x) / 2
    groups['magnet' if cx < -0.15 else ('laser' if cx > 0.25 else 'grapple')].append(o)
for name, lst in groups.items():
    bpy.ops.object.select_all(action='DESELECT')
    for o in lst: o.select_set(True)
    bpy.context.view_layer.objects.active = lst[0]
    bpy.ops.object.join()
    ob = bpy.context.object; ob.name = "G_" + name
    a, b = bounds([ob]); c = (a + b) / 2
    # move to origin so the camera framing is identical for all three
    ob.location = (-c.x, -c.y, -c.z)
    bpy.context.view_layer.update()
    print("TOOL %s size=(%.3f, %.3f, %.3f)" % (name, b.x - a.x, b.y - a.y, b.z - a.z))
    for view, loc, rot in [("front", (0, -3, 0), (1.5708, 0, 0)), ("side", (3, 0, 0), (1.5708, 0, 1.5708)), ("q", (2, -2, 1.4), (1.25, 0, 0.785))]:
        bpy.ops.object.camera_add(location=loc, rotation=rot)
        cam = bpy.context.object
        bpy.context.scene.camera = cam
        cam.data.type = 'ORTHO'; cam.data.ortho_scale = 0.78
        sc = bpy.context.scene
        sc.render.engine = 'BLENDER_WORKBENCH'
        sc.render.resolution_x = 420; sc.render.resolution_y = 520
        sc.render.filepath = "%s/tool_%s_%s.png" % (out, name, view)
        bpy.ops.render.render(write_still=True)
    # where the mass is along z: top vs bottom
    vs = [ob.matrix_world @ v.co for v in ob.data.vertices]
    for lo, hi in [(0.0, 0.2), (0.2, 0.4), (0.4, 0.6), (0.6, 0.7)]:
        sl = [v for v in vs if lo - 0.33 <= v.z < hi - 0.33]
        if sl: print("  z%.1f n=%d" % (lo, len(sl)))
    bpy.data.objects.remove(ob, do_unlink=True)
print("DONE")
