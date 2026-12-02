# Quick look at the Session G source models: a front render of the technician and the loose parts of the utility rig.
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

def render(path, name, view='front'):
    bpy.ops.object.camera_add()
    cam = bpy.context.object
    bpy.context.scene.camera = cam
    cam.data.type = 'ORTHO'
    cam.data.ortho_scale = 1.4
    if view == 'front':
        cam.location = (0, -3, 0.55); cam.rotation_euler = (1.5708, 0, 0)
    elif view == 'side':
        cam.location = (3, 0, 0.55); cam.rotation_euler = (1.5708, 0, 1.5708)
    else:
        cam.location = (2.2, -2.2, 1.4); cam.rotation_euler = (1.2, 0, 0.785)
    sc = bpy.context.scene
    sc.render.engine = 'BLENDER_WORKBENCH'
    sc.render.resolution_x = 512; sc.render.resolution_y = 640
    sc.render.filepath = path
    bpy.ops.render.render(write_still=True)
    print("RENDER", path)

out = sys.argv[sys.argv.index("--") + 1]
d = os.path.expanduser("~/Downloads/")

clear(); bpy.ops.import_scene.gltf(filepath=d + "saldgs.glb")
mn, mx = bounds([o for o in bpy.data.objects if o.type == 'MESH'])
print("TECH bounds", tuple(round(v, 3) for v in mn), tuple(round(v, 3) for v in mx))
render(out + "/tech_front.png", "tech")

clear(); bpy.ops.import_scene.gltf(filepath=d + "utility_rig.glb")
objs = [o for o in bpy.data.objects if o.type == 'MESH']
bpy.context.view_layer.objects.active = objs[0]
for o in objs: o.select_set(True)
bpy.ops.mesh.separate(type='LOOSE')
parts = [o for o in bpy.data.objects if o.type == 'MESH']
print("PARTS", len(parts))
info = []
for o in parts:
    a, b = bounds([o])
    info.append((round((a.x + b.x) / 2, 3), o.name, tuple(round(v, 3) for v in a), tuple(round(v, 3) for v in b), len(o.data.vertices)))
for t in sorted(info):
    print("PART x=%.3f %-14s min=%s max=%s verts=%d" % (t[0], t[1], t[2], t[3], t[4]))
render(out + "/util_front.png", "util")
