# MX Mortem - procedural greenhouse plants (real leaves, not spheres) -> Resources/Props/<kind>.fbx
import bpy, bmesh, math, random
from mathutils import Vector, Matrix, Euler
OUT = "/Users/adhiparamkusham/MX Mortem/Assets/MXMortem/Resources/Props/"
LEAF_D, LEAF, LEAF_L, BARK, SOIL, TERRA, WOOD, WOOD_D, PINK, YELLOW, PURPLE, WHITE, CENTRE, STEM, GREY = range(15)
def uv_of(i): return ((i % 8) * 8 + 4) / 64.0, 1.0 - ((i // 8) * 8 + 4) / 64.0

class Builder:
    def __init__(s): s.bm = bmesh.new(); s.uv = s.bm.loops.layers.uv.new('UVMap')
    def faces(s, verts, faces, col):
        vs = [s.bm.verts.new(v) for v in verts]
        u = uv_of(col)
        for f in faces:
            try: face = s.bm.faces.new([vs[i] for i in f])
            except ValueError: continue
            for l in face.loops: l[s.uv].uv = u
    def prim(s, kind, col, M, **kw):
        tmp = bmesh.new()
        if kind == 'cube': bmesh.ops.create_cube(tmp, size=1.0)
        elif kind == 'cyl': bmesh.ops.create_cone(tmp, cap_ends=True, segments=kw.get('seg', 16), radius1=kw.get('r1', 0.5), radius2=kw.get('r2', 0.5), depth=kw.get('d', 1.0))
        elif kind == 'sphere': bmesh.ops.create_uvsphere(tmp, u_segments=kw.get('seg', 12), v_segments=kw.get('ring', 8), radius=0.5)
        bmesh.ops.transform(tmp, matrix=M, verts=tmp.verts)
        verts = [v.co.copy() for v in tmp.verts]; idx = {v: i for i, v in enumerate(tmp.verts)}
        faces = [[idx[v] for v in f.verts] for f in tmp.faces]
        tmp.free(); s.faces(verts, faces, col)
    def leaf(s, base, direction, length, width, droop, col, roll=0.0, segs=7):
        # a curved leaf with a folded midrib, two-sided (top + slightly offset underside)
        d = Vector(direction).normalized()
        side = d.cross(Vector((0, 0, 1)))
        if side.length < 1e-3: side = Vector((1, 0, 0))
        side.normalize(); side = Matrix.Rotation(roll, 3, d) @ side
        up = side.cross(d).normalized()
        verts = []
        for i in range(segs + 1):
            t = i / segs
            w = math.sin(math.pi * min(1.0, t * 1.05)) ** 0.8 * width * (1 - 0.25 * t)
            c = Vector(base) + d * (length * t) - Vector((0, 0, droop * t * t))
            for k in (-1, 0, 1):
                fold = 0.0 if k == 0 else w * 0.18
                verts.append(c + side * (w * k) + up * fold)
        n = len(verts); faces = []
        for i in range(segs):
            a = i * 3
            faces += [[a, a + 1, a + 4, a + 3], [a + 1, a + 2, a + 5, a + 4]]
        back = [v - up * 0.004 for v in verts]
        faces += [[f[3] + n, f[2] + n, f[1] + n, f[0] + n] for f in faces]
        s.faces(verts + back, faces, col)
    def obj(s, name):
        me = bpy.data.meshes.new(name); s.bm.to_mesh(me); s.bm.free()
        o = bpy.data.objects.new(name, me); bpy.context.scene.collection.objects.link(o)
        for p in me.polygons: p.use_smooth = True
        return o
def T(loc=(0, 0, 0), rot=(0, 0, 0), scale=(1, 1, 1)):
    return Matrix.Translation(loc) @ Euler(rot).to_matrix().to_4x4() @ Matrix.Diagonal((*scale, 1))
def export(o, kind):
    bpy.ops.object.select_all(action='DESELECT'); o.select_set(True); bpy.context.view_layer.objects.active = o
    bpy.ops.export_scene.fbx(filepath=OUT + kind + '.fbx', use_selection=True, object_types={'MESH'}, apply_scale_options='FBX_SCALE_ALL',
                             axis_forward='-Z', axis_up='Y', mesh_smooth_type='FACE', path_mode='STRIP')
def pot(b, r, h, col=TERRA):
    b.prim('cyl', col, T((0, 0, h / 2)), r1=r * 0.78, r2=r, d=h, seg=20)
    b.prim('cyl', col, T((0, 0, h - 0.02)), r1=r * 1.08, r2=r * 1.08, d=0.08, seg=20)
    b.prim('cyl', SOIL, T((0, 0, h - 0.03)), r1=r * 0.97, r2=r * 0.97, d=0.04, seg=20)

for o in list(bpy.data.objects): bpy.data.objects.remove(o, do_unlink=True)
R = random.Random(7)

# ---- tree: a fiddle-leaf / ficus tree in a big pot, ~3 m
b = Builder(); pot(b, 0.42, 0.6)
trunk = [Vector((0, 0, 0.55))]
for i in range(1, 7): trunk.append(trunk[-1] + Vector((R.uniform(-0.05, 0.05), R.uniform(-0.05, 0.05), 0.32)))
for i in range(len(trunk) - 1):
    a, c = trunk[i], trunk[i + 1]; d = c - a
    b.prim('cyl', BARK, Matrix.Translation((a + c) / 2) @ d.to_track_quat('Z', 'Y').to_matrix().to_4x4(), r1=0.07 - i * 0.008, r2=0.062 - i * 0.008, d=d.length + 0.02, seg=10)
tips = []
for k in range(7):
    a = k / 7 * math.tau + R.uniform(-0.3, 0.3); start = trunk[R.randint(3, 5)]
    end = start + Vector((math.cos(a) * 0.55, math.sin(a) * 0.55, R.uniform(0.2, 0.55)))
    d = end - start
    b.prim('cyl', BARK, Matrix.Translation((start + end) / 2) @ d.to_track_quat('Z', 'Y').to_matrix().to_4x4(), r1=0.03, r2=0.018, d=d.length, seg=8)
    tips.append((start, end))
tips.append((trunk[-2], trunk[-1] + Vector((0, 0, 0.25))))
for (s0, e0) in tips:
    for j in range(12):
        t = R.uniform(0.35, 1.0); p = s0 + (e0 - s0) * t
        a = R.uniform(0, math.tau); dirn = Vector((math.cos(a), math.sin(a), R.uniform(-0.1, 0.7)))
        b.leaf(p, dirn, R.uniform(0.32, 0.46), R.uniform(0.13, 0.18), R.uniform(0.05, 0.14), R.choice([LEAF_D, LEAF, LEAF, LEAF_L]), roll=R.uniform(-0.4, 0.4))
tree = b.obj('tree'); export(tree, 'tree')

# ---- plant: a big potted monstera / fern
b = Builder(); pot(b, 0.3, 0.45)
for k in range(16):
    a = k / 16 * math.tau + R.uniform(-0.2, 0.2); up = R.uniform(0.6, 1.4)
    base = Vector((0, 0, 0.42)); stem_end = base + Vector((math.cos(a) * 0.25, math.sin(a) * 0.25, up * 0.55))
    d = stem_end - base
    b.prim('cyl', STEM, Matrix.Translation((base + stem_end) / 2) @ d.to_track_quat('Z', 'Y').to_matrix().to_4x4(), r1=0.012, r2=0.01, d=d.length, seg=6)
    b.leaf(stem_end, Vector((math.cos(a), math.sin(a), R.uniform(-0.2, 0.3))), R.uniform(0.38, 0.55), R.uniform(0.17, 0.24), R.uniform(0.1, 0.22), R.choice([LEAF_D, LEAF, LEAF_L]), roll=R.uniform(-0.3, 0.3))
plant = b.obj('plant'); export(plant, 'plant')

# ---- planter: raised wooden bed with soil and leafy vegetables, plus a few stakes with vines
b = Builder()
L, Wd, H = 1.8, 0.9, 0.55
b.prim('cube', WOOD_D, T((0, 0, 0.04), scale=(L, Wd, 0.08)))
for zz in (0.13, 0.27, 0.41):
    for sx in (-1, 1):
        b.prim('cube', WOOD, T((0, sx * (Wd / 2 - 0.03), zz), scale=(L, 0.06, 0.12)))
        b.prim('cube', WOOD, T((sx * (L / 2 - 0.03), 0, zz), scale=(0.06, Wd - 0.06, 0.12)))
for cx in (-L / 2 + 0.03, L / 2 - 0.03):
    for cy in (-Wd / 2 + 0.03, Wd / 2 - 0.03):
        b.prim('cube', WOOD_D, T((cx, cy, H / 2 + 0.03), scale=(0.08, 0.08, H + 0.06)))
b.prim('cube', SOIL, T((0, 0, H - 0.05), scale=(L - 0.1, Wd - 0.1, 0.06)))
for ix in range(4):
    for iy in range(2):
        c = Vector((-0.6 + ix * 0.4, -0.2 + iy * 0.4, H - 0.02))
        for k in range(9):
            a = k / 9 * math.tau + R.uniform(-0.3, 0.3)
            b.leaf(c, Vector((math.cos(a), math.sin(a), R.uniform(0.5, 1.4))), R.uniform(0.16, 0.26), R.uniform(0.06, 0.09), R.uniform(0.02, 0.07), R.choice([LEAF, LEAF_L, LEAF_L]), roll=R.uniform(-0.5, 0.5), segs=5)
for sx in (-0.75, 0.75):
    b.prim('cyl', WOOD_D, T((sx, 0, H + 0.45)), r1=0.015, r2=0.012, d=0.9, seg=6)
    for j in range(7):
        a = R.uniform(0, math.tau)
        b.leaf(Vector((sx, 0, H + 0.15 + j * 0.11)), Vector((math.cos(a), math.sin(a), 0.2)), 0.14, 0.07, 0.03, LEAF_D, segs=4)
    for j in range(3):
        b.prim('sphere', 8, T((sx + R.uniform(-0.08, 0.08), R.uniform(-0.08, 0.08), H + 0.3 + j * 0.2), scale=(0.07, 0.07, 0.07)))
planter = b.obj('planter'); export(planter, 'planter')

# ---- flowers: a low round bed of colourful flowers
b = Builder()
b.prim('cyl', GREY, T((0, 0, 0.12)), r1=0.62, r2=0.66, d=0.24, seg=24)
b.prim('cyl', SOIL, T((0, 0, 0.23)), r1=0.6, r2=0.6, d=0.04, seg=24)
for k in range(26):
    r = math.sqrt(R.random()) * 0.52; a = R.uniform(0, math.tau)
    base = Vector((math.cos(a) * r, math.sin(a) * r, 0.24)); h = R.uniform(0.25, 0.55)
    top = base + Vector((R.uniform(-0.05, 0.05), R.uniform(-0.05, 0.05), h))
    d = top - base
    b.prim('cyl', STEM, Matrix.Translation((base + top) / 2) @ d.to_track_quat('Z', 'Y').to_matrix().to_4x4(), r1=0.008, r2=0.006, d=d.length, seg=5)
    for j in range(2):
        aa = R.uniform(0, math.tau)
        b.leaf(base + d * R.uniform(0.2, 0.5), Vector((math.cos(aa), math.sin(aa), 0.4)), 0.11, 0.04, 0.02, LEAF, segs=4)
    col = R.choice([PINK, YELLOW, PURPLE, WHITE, PINK])
    for p in range(5):
        aa = p / 5 * math.tau
        b.leaf(top, Vector((math.cos(aa), math.sin(aa), 0.35)), 0.07, 0.045, 0.0, col, segs=3)
    b.prim('sphere', CENTRE, T(top + Vector((0, 0, 0.01)), scale=(0.035, 0.035, 0.025)), seg=8, ring=6)
flowers = b.obj('flowers'); export(flowers, 'flowers')
print('built', [ (o.name, len(o.data.polygons)) for o in bpy.data.objects])
