# Measure saldgs.glb: object list, world transforms, bounds, vertex bands by height and leg split.
import bpy, sys, os
from mathutils import Vector

bpy.ops.wm.read_factory_settings(use_empty=True)
bpy.ops.import_scene.gltf(filepath=os.path.expanduser("~/Downloads/saldgs.glb"))

objs = list(bpy.data.objects)
print("OBJECTS", [(o.name, o.type, tuple(round(v, 3) for v in o.scale)) for o in objs])
ms = [o for o in objs if o.type == 'MESH']
print("NMESH", len(ms), [len(o.data.vertices) for o in ms])
for o in objs:
    if o.type == 'ARMATURE':
        print("ARMATURE", o.name, [b.name for b in o.data.bones][:30])
print("MATERIALS", [m.name for m in bpy.data.materials])
print("IMAGES", [(i.name, tuple(i.size)) for i in bpy.data.images])

for o in ms:
    m = o.matrix_world
    print("DET", o.name, round(m.determinant(), 6))
    co = [m @ v.co for v in o.data.vertices]
    mn = Vector((min(p.x for p in co), min(p.y for p in co), min(p.z for p in co)))
    mx = Vector((max(p.x for p in co), max(p.y for p in co), max(p.z for p in co)))
    print("BBOX", tuple(round(v, 4) for v in mn), tuple(round(v, 4) for v in mx))
    H = mx.z - mn.z
    N = 24
    for i in range(N):
        z0 = mn.z + H * i / N
        z1 = mn.z + H * (i + 1) / N
        sel = [p for p in co if z0 <= p.z < z1]
        if not sel:
            print("BAND", i, round(z0 / H, 3), "empty")
            continue
        xs = [p.x for p in sel]
        ys = [p.y for p in sel]
        print("BAND", i, round(z0 / H, 3), len(sel),
              "x", round(min(xs), 3), round(max(xs), 3),
              "y", round(min(ys), 3), round(max(ys), 3))
    low = [p for p in co if p.z < mn.z + H * 0.22]
    if low:
        lx = [p.x for p in low if p.x < 0]
        rx = [p.x for p in low if p.x >= 0]
        print("FEET left", len(lx), round(sum(lx) / max(1, len(lx)), 4),
              "right", len(rx), round(sum(rx) / max(1, len(rx)), 4),
              "zmin", round(min(p.z for p in low), 4))
    # narrowest horizontal slice in the upper body = the neck
    best = None
    for i in range(N):
        z0 = mn.z + H * 0.70 + (H * 0.25) * i / 16
        sel = [p for p in co if z0 <= p.z < z0 + H * 0.02]
        if len(sel) < 20:
            continue
        xs = [p.x for p in sel]
        w = max(xs) - min(xs)
        if best is None or w < best[1]:
            best = (z0, w)
    print("NECK", round(best[0] / H, 4) if best else None, round(best[1], 4) if best else None)
    print("VERTS", len(o.data.vertices), "POLYS", len(o.data.polygons))
