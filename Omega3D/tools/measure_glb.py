# Measure the technician's proportions (arm band, wrist, head) and split the utility rig into its 3 tools by X.
import bpy, sys, os, mathutils

def clear():
    bpy.ops.wm.read_factory_settings(use_empty=True)

def bounds(objs):
    pts = []
    for o in objs:
        pts += [o.matrix_world @ v.co for v in o.data.vertices]
    mn = mathutils.Vector((min(p[i] for p in pts) for i in range(3)))
    mx = mathutils.Vector((max(p[i] for p in pts) for i in range(3)))
    return mn, mx

def render(path, center, scale, loc, rot):
    bpy.ops.object.camera_add(location=loc, rotation=rot)
    cam = bpy.context.object
    bpy.context.scene.camera = cam
    cam.data.type = 'ORTHO'; cam.data.ortho_scale = scale
    sc = bpy.context.scene
    sc.render.engine = 'BLENDER_WORKBENCH'
    sc.render.resolution_x = 480; sc.render.resolution_y = 480
    sc.render.filepath = path
    bpy.ops.render.render(write_still=True)

out = sys.argv[sys.argv.index("--") + 1]
d = os.path.expanduser("~/Downloads/")

# ---- technician: z slices, x extent
clear(); bpy.ops.import_scene.gltf(filepath=d + "saldgs.glb")
mesh = [o for o in bpy.data.objects if o.type == 'MESH'][0]
vs = [mesh.matrix_world @ v.co for v in mesh.data.vertices]
print("PROFILE z, maxAbsX, count")
for i in range(0, 55):
    z0 = i * 0.02; z1 = z0 + 0.02
    sl = [v for v in vs if z0 <= v.z < z1]
    if sl:
        print("  z=%.2f maxAbsX=%.3f n=%d" % (z0, max(abs(v.x) for v in sl), len(sl)))
print("PROFILE arm z by x")
for i in range(0, 12):
    x0 = i * 0.05
    sl = [v for v in vs if x0 <= abs(v.x) < x0 + 0.05]
    if sl:
        print("  |x|=%.2f..%.2f z=%.3f..%.3f y=%.3f..%.3f n=%d" % (x0, x0 + 0.05, min(v.z for v in sl), max(v.z for v in sl), min(v.y for v in sl), max(v.y for v in sl), len(sl)))
# head/neck: narrow column near x=0
print("PROFILE center column")
for i in range(40, 55):
    z0 = i * 0.02; z1 = z0 + 0.02
    sl = [v for v in vs if z0 <= v.z < z1 and abs(v.x) < 0.09]
    if sl:
        print("  z=%.2f..%.2f maxAbsX=%.3f y=%.3f..%.3f" % (z0, z1, max(abs(v.x) for v in sl), min(v.y for v in sl), max(v.y for v in sl)))

# ---- utility rig: loose parts -> 3 groups by X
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
print("GROUPS magnet=%d grapple=%d laser=%d" % (len(groups['magnet']), len(groups['grapple']), len(groups['laser'])))
i = 0
for name, lst in groups.items():
    if not lst: continue
    bpy.ops.object.select_all(action='DESELECT')
    for o in lst: o.select_set(True)
    bpy.context.view_layer.objects.active = lst[0]
    bpy.ops.object.join()
    ob = bpy.context.object; ob.name = "G_" + name
    a, b = bounds([ob])
    print("GROUP %s verts=%d min=%s max=%s" % (name, len(ob.data.vertices), tuple(round(v, 3) for v in a), tuple(round(v, 3) for v in b)))
    ob.location = (-2.0 + i * 1.4, 0, 0)
    i += 1
render(out + "/util_groups.png", (0, 0, 0.3), 3.2, (0, -4, 0.9), (1.35, 0, 0))
print("DONE")
