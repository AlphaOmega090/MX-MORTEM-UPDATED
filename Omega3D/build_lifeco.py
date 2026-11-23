# MX Mortem - original Life Co. props (front faces Blender +Y = the game's -Z front). -> Resources/Props/<kind>.fbx
import bpy, bmesh, math, random
from mathutils import Vector, Matrix, Euler
OUT = "/Users/adhiparamkusham/MX Mortem/Assets/MXMortem/Resources/Props/"
PURPLE, LILAC, TEAL, GOLD, CREAM, STEEL, GUN, DARK, RED, YELLOW, WHITE, BLACK, GREEN, WOOD, LEATHER, RUST = range(16)
def uv_of(i): return ((i % 8) * 8 + 4) / 64.0, 1.0 - ((i // 8) * 8 + 4) / 64.0
class B:
    def __init__(s): s.bm = bmesh.new(); s.uv = s.bm.loops.layers.uv.new('UVMap')
    def add(s, kind, col, M, **kw):
        t = bmesh.new()
        if kind == 'cube': bmesh.ops.create_cube(t, size=1.0)
        elif kind == 'cyl': bmesh.ops.create_cone(t, cap_ends=True, segments=kw.get('seg', 20), radius1=kw.get('r1', 0.5), radius2=kw.get('r2', kw.get('r1', 0.5)), depth=kw.get('d', 1.0))
        elif kind == 'sph': bmesh.ops.create_uvsphere(t, u_segments=kw.get('seg', 16), v_segments=kw.get('ring', 10), radius=0.5)
        elif kind == 'torus':
            bm2 = t; R, r = kw.get('R', 0.5), kw.get('r', 0.05); n, m = 24, 8
            vs = [[bm2.verts.new(((R + r * math.cos(b)) * math.cos(a), (R + r * math.cos(b)) * math.sin(a), r * math.sin(b))) for b in [j / m * math.tau for j in range(m)]] for a in [i / n * math.tau for i in range(n)]]
            for i in range(n):
                for j in range(m): bm2.faces.new([vs[i][j], vs[(i + 1) % n][j], vs[(i + 1) % n][(j + 1) % m], vs[i][(j + 1) % m]])
        bmesh.ops.transform(t, matrix=M, verts=t.verts)
        t.normal_update()
        mp = {v: s.bm.verts.new(v.co) for v in t.verts}
        cu, cv = (col % 8) / 8.0, 1.0 - (col // 8 + 1) / 8.0       # this colour's 128 px cell in the detail atlas
        for f in t.faces:
            try: nf = s.bm.faces.new([mp[v] for v in f.verts])
            except ValueError: continue
            n = f.normal
            if abs(n.z) < 0.7:
                ua = Vector((0, 0, 1)).cross(n).normalized() if Vector((0, 0, 1)).cross(n).length > 1e-4 else Vector((1, 0, 0)); va = Vector((0, 0, 1))
            else: ua, va = Vector((1, 0, 0)), Vector((0, 1, 0))
            pu = [v.co.dot(ua) for v in f.verts]; pv = [v.co.dot(va) for v in f.verts]
            u0, u1, v0, v1 = min(pu), max(pu), min(pv), max(pv)
            m = 0.06
            for l, a_, b_ in zip(nf.loops, pu, pv):
                fu = (a_ - u0) / max(u1 - u0, 1e-5); fv = (b_ - v0) / max(v1 - v0, 1e-5)
                l[s.uv].uv = (cu + (m + fu * (1 - 2 * m)) / 8.0, cv + (m + fv * (1 - 2 * m)) / 8.0)
        t.free()
    def box(s, col, c, size, rot=(0, 0, 0)): s.add('cube', col, T(c, rot, size))
    def cyl(s, col, c, r, d, rot=(0, 0, 0), r2=None, seg=20): s.add('cyl', col, T(c, rot), r1=r, r2=r if r2 is None else r2, d=d, seg=seg)
    def done(s, name):
        me = bpy.data.meshes.new(name); s.bm.normal_update(); s.bm.to_mesh(me); s.bm.free()
        o = bpy.data.objects.new(name, me); bpy.data.scenes[0].collection.objects.link(o)
        for p in me.polygons: p.use_smooth = False
        return o
def T(loc=(0, 0, 0), rot=(0, 0, 0), scale=(1, 1, 1)):
    return Matrix.Translation(loc) @ Euler(rot).to_matrix().to_4x4() @ Matrix.Diagonal((*scale, 1))
def export(o, kind):
    w = bpy.context.window_manager.windows[0]
    area = [a for a in w.screen.areas if a.type == 'VIEW_3D'][0]; reg = [r for r in area.regions if r.type == 'WINDOW'][0]
    for x in bpy.data.objects: x.select_set(x == o)
    with bpy.context.temp_override(window=w, area=area, region=reg, active_object=o, object=o, selected_objects=[o]):
        bpy.ops.export_scene.fbx(filepath=OUT + kind + '.fbx', use_selection=True, object_types={'MESH'}, apply_scale_options='FBX_SCALE_ALL',
                                 axis_forward='-Z', axis_up='Y', mesh_smooth_type='FACE', path_mode='STRIP')
def logo(b, c, w, col=GOLD, bg=PURPLE, depth=0.01):
    # a small Life Co. badge: rounded plate with a heart-plus mark (front = +Y)
    x, y, z = c
    b.box(bg, (x, y, z), (w, depth, w * 0.42))
    b.box(col, (x - w * 0.27, y + depth * 0.6, z), (w * 0.2, depth, w * 0.2))
    b.cyl(col, (x - w * 0.31, y + depth * 0.6, z + w * 0.06), w * 0.06, depth, rot=(math.pi / 2, 0, 0))
    b.cyl(col, (x - w * 0.23, y + depth * 0.6, z + w * 0.06), w * 0.06, depth, rot=(math.pi / 2, 0, 0))
    for k in range(3): b.box(col, (x + w * (0.02 + k * 0.12), y + depth * 0.6, z), (w * 0.08, depth, w * 0.18))
R = random.Random(3)
for o in list(bpy.data.objects): bpy.data.objects.remove(o, do_unlink=True)
made = []

# ---------------- barrel: purple Life Co. chemical drum with gold bands and a hazard label
b = B()
b.cyl(PURPLE, (0, 0, 0.45), 0.29, 0.9, seg=28)
for z in (0.04, 0.3, 0.6, 0.87): b.add('torus', GOLD, T((0, 0, z)), R=0.29, r=0.018)
b.cyl(GUN, (0, 0, 0.905), 0.27, 0.015, seg=28)
b.cyl(STEEL, (0.13, 0.05, 0.915), 0.035, 0.02); b.cyl(STEEL, (-0.12, -0.08, 0.915), 0.05, 0.02)
b.box(YELLOW, (0, 0.288, 0.45), (0.22, 0.01, 0.2)); b.box(BLACK, (0, 0.294, 0.45), (0.06, 0.004, 0.12), rot=(0, math.radians(25), 0))
logo(b, (0, 0.29, 0.75), 0.24, GOLD, PURPLE, 0.006)
made.append(('barrel', b.done('barrel')))

# ---------------- cabinet: big steel filing cabinet, cream body, purple drawer fronts, gold pulls and label slots
b = B()
b.box(CREAM, (0, 0, 0.95), (0.9, 0.7, 1.9))
b.box(GUN, (0, 0, 0.03), (0.92, 0.72, 0.06))
for i in range(4):
    z = 0.28 + i * 0.44
    b.box(PURPLE, (0, 0.352, z), (0.8, 0.02, 0.4))
    b.box(GOLD, (0, 0.368, z + 0.05), (0.3, 0.02, 0.04))
    b.box(WHITE, (0, 0.364, z + 0.14), (0.18, 0.01, 0.07))
    b.box(GOLD, (0, 0.366, z + 0.14), (0.2, 0.006, 0.09))
b.box(PURPLE, (0, 0, 1.92), (0.92, 0.72, 0.04))
logo(b, (0, 0.36, 1.83), 0.22)
# a few files sticking out of one drawer and a box on top
b.box(WHITE, (0.1, 0.4, 0.72), (0.5, 0.05, 0.1)); b.box(CREAM, (0, 0.05, 2.06), (0.5, 0.4, 0.24)); b.box(WOOD, (0, 0.05, 2.06), (0.52, 0.42, 0.02))
made.append(('cabinet', b.done('cabinet')))

# ---------------- elecbox: wall electrical panel (back at y=0), hazard stripes, lightning badge, conduits, lights
b = B()
b.box(GUN, (0, 0.13, 0.55), (0.75, 0.26, 1.1))
b.box(STEEL, (0, 0.265, 0.55), (0.68, 0.02, 1.0))
for i in range(6): b.box(YELLOW if i % 2 == 0 else BLACK, (-0.29 + i * 0.116, 0.278, 0.1), (0.116, 0.01, 0.09), rot=(0, math.radians(20), 0))
b.add('cube', YELLOW, T((0, 0.28, 0.72), (0, math.radians(45), 0), (0.2, 0.01, 0.2)))
b.add('cube', BLACK, T((0.01, 0.285, 0.72), (0, math.radians(-20), 0), (0.03, 0.01, 0.14)))
for i, c in enumerate((GREEN, YELLOW, RED)): b.cyl(c, (-0.2 + i * 0.07, 0.29, 0.95), 0.022, 0.03, rot=(math.pi / 2, 0, 0))
b.box(DARK, (0.27, 0.285, 0.55), (0.04, 0.03, 0.18))
logo(b, (0.15, 0.28, 0.95), 0.2)
for x in (-0.22, 0.0, 0.22): b.cyl(STEEL, (x, 0.12, 1.65), 0.035, 1.1)
made.append(('elecbox', b.done('elecbox')))

# ---------------- lever: wall lever panel, big handle with a purple grip and gold knob, ON/OFF plates
b = B()
b.box(GUN, (0, 0.06, 0.55), (0.55, 0.12, 0.95))
b.box(STEEL, (0, 0.125, 0.55), (0.45, 0.01, 0.85))
b.box(DARK, (0, 0.14, 0.55), (0.08, 0.02, 0.62))
b.box(GREEN, (0.17, 0.135, 0.82), (0.12, 0.01, 0.07)); b.box(RED, (0.17, 0.135, 0.28), (0.12, 0.01, 0.07))
b.cyl(STEEL, (0, 0.17, 0.72), 0.05, 0.08, rot=(math.pi / 2, 0, 0))
b.cyl(STEEL, (0, 0.34, 0.86), 0.022, 0.38, rot=(math.radians(-50), 0, 0))
b.cyl(PURPLE, (0, 0.47, 0.98), 0.04, 0.16, rot=(math.radians(-50), 0, 0))
b.add('sph', GOLD, T((0, 0.53, 1.04), scale=(0.1, 0.1, 0.1)))
for i in range(5): b.box(YELLOW if i % 2 == 0 else BLACK, (-0.2 + i * 0.1, 0.13, 0.08), (0.1, 0.01, 0.06))
made.append(('lever', b.done('lever')))

# ---------------- gasrack: wall board with three gas masks on hooks (black rubber, round lenses, purple filters)
b = B()
b.box(WOOD, (0, 0.025, 0.4), (1.3, 0.05, 0.62))
b.box(GOLD, (0, 0.05, 0.72), (1.32, 0.03, 0.04))
logo(b, (0, 0.055, 0.64), 0.2)
for k, x in enumerate((-0.42, 0.0, 0.42)):
    b.cyl(STEEL, (x, 0.08, 0.52), 0.012, 0.08, rot=(math.pi / 2, 0, 0))
    b.add('sph', BLACK, T((x, 0.13, 0.36), scale=(0.3, 0.16, 0.34)))
    for sx in (-0.07, 0.07):
        b.cyl(STEEL, (x + sx, 0.2, 0.4), 0.05, 0.03, rot=(math.pi / 2, 0, 0))
        b.cyl(TEAL, (x + sx, 0.213, 0.4), 0.04, 0.012, rot=(math.pi / 2, 0, 0))
    b.cyl(DARK, (x, 0.22, 0.27), 0.04, 0.06, rot=(math.pi / 2, 0, 0))
    b.cyl(PURPLE, (x, 0.27, 0.25), 0.06, 0.09, rot=(math.radians(70), 0, 0))
    b.cyl(GOLD, (x, 0.31, 0.24), 0.061, 0.01, rot=(math.radians(70), 0, 0))
made.append(('gasrack', b.done('gasrack')))

# ---------------- tvcart: school AV cart with a purple CRT and a VCR; screen centre at (0, 0.27, 1.22), 0.46 x 0.36
b = B()
for z in (0.12, 0.55, 0.88): b.box(GUN, (0, 0, z), (0.8, 0.55, 0.03))
for x in (-0.38, 0.38):
    for y in (-0.25, 0.25):
        b.box(STEEL, (x, y, 0.5), (0.03, 0.03, 0.8)); b.cyl(BLACK, (x, y, 0.04), 0.04, 0.05, rot=(0, math.pi / 2, 0))
b.box(BLACK, (0, 0.03, 0.62), (0.56, 0.36, 0.1)); b.box(DARK, (0, 0.212, 0.62), (0.3, 0.01, 0.025)); b.box(GREEN, (0.2, 0.212, 0.63), (0.05, 0.008, 0.02))
b.box(PURPLE, (0, 0.0, 1.22), (0.66, 0.52, 0.62))
b.box(LILAC, (0, -0.32, 1.2), (0.5, 0.2, 0.46))
b.box(BLACK, (0, 0.262, 1.22), (0.52, 0.01, 0.42))
b.box(GOLD, (0, 0.265, 0.95), (0.3, 0.01, 0.04))
for i in range(3): b.cyl(STEEL, (0.24, 0.268, 1.1 + i * 0.05), 0.012, 0.015, rot=(math.pi / 2, 0, 0))
b.cyl(STEEL, (-0.15, 0.0, 1.62), 0.01, 0.3, rot=(0, math.radians(-30), 0)); b.cyl(STEEL, (0.15, 0.0, 1.62), 0.01, 0.3, rot=(0, math.radians(30), 0))
b.box(BLACK, (0.25, 0.1, 0.92), (0.2, 0.12, 0.05)); b.box(WHITE, (0.25, 0.1, 0.946), (0.12, 0.06, 0.004))   # a stack of tapes
made.append(('tvcart', b.done('tvcart')))

# ---------------- stretcher: hospital gurney, cream mattress, purple frame, a pillow and a thin blanket
b = B()
b.box(PURPLE, (0, 0, 0.6), (0.7, 1.9, 0.06))
b.box(CREAM, (0, 0, 0.68), (0.66, 1.84, 0.1))
b.box(WHITE, (0, 0.7, 0.77), (0.5, 0.3, 0.09))
b.box(TEAL, (0, -0.35, 0.745), (0.68, 1.0, 0.03))
for x in (-0.3, 0.3):
    for y in (-0.85, 0.85):
        b.cyl(STEEL, (x, y, 0.32), 0.02, 0.56); b.cyl(BLACK, (x, y, 0.05), 0.045, 0.04, rot=(0, math.pi / 2, 0))
    b.cyl(STEEL, (x, 0, 0.82), 0.015, 1.6, rot=(math.pi / 2, 0, 0))
made.append(('stretcher', b.done('stretcher')))

# ---------------- ivstand: drip stand with a bag of glowing teal fluid and a tube
b = B()
b.cyl(STEEL, (0, 0, 0.95), 0.015, 1.8)
for a in range(5): b.box(GUN, (math.cos(a * 1.257) * 0.17, math.sin(a * 1.257) * 0.17, 0.04), (0.34, 0.03, 0.03), rot=(0, 0, a * 1.257))
b.cyl(STEEL, (0, 0, 1.82), 0.01, 0.4, rot=(0, math.pi / 2, 0))
b.box(TEAL, (0.15, 0, 1.6), (0.14, 0.05, 0.24)); b.box(WHITE, (0.15, 0.027, 1.62), (0.09, 0.004, 0.08))
b.cyl(WHITE, (0.15, 0.0, 1.2), 0.006, 0.6)
made.append(('ivstand', b.done('ivstand')))

# ---------------- medcab: white first-aid cabinet with a teal plus (not a red cross), glass doors and bottles
b = B()
b.box(WHITE, (0, 0, 0.9), (0.85, 0.45, 1.8))
b.box(TEAL, (0, 0.23, 1.58), (0.24, 0.01, 0.07)); b.box(TEAL, (0, 0.23, 1.58), (0.07, 0.01, 0.24))
b.box(BLACK, (0, 0.226, 0.95), (0.72, 0.005, 0.7))
for i in range(2):
    for k in range(5):
        b.cyl([TEAL, PURPLE, GOLD, WHITE, GREEN][(i + k) % 5], (-0.28 + k * 0.14, 0.05, 0.7 + i * 0.36), 0.04, 0.18 + 0.04 * (k % 2))
b.box(STEEL, (0, 0.24, 0.95), (0.03, 0.02, 0.72))
b.box(PURPLE, (0, 0, 0.2), (0.85, 0.47, 0.4)); b.box(GOLD, (0, 0.24, 0.3), (0.2, 0.02, 0.03))
logo(b, (0.25, 0.235, 1.58), 0.18)
made.append(('medcab', b.done('medcab')))

# ---------------- fridge: retro Life Co. fridge, cream enamel, purple trim, chrome handles, kids' drawings and magnets
b = B()
b.box(CREAM, (0, 0, 1.0), (0.9, 0.72, 2.0))
b.box(PURPLE, (0, 0, 0.05), (0.92, 0.74, 0.1))
b.box(STEEL, (0, 0.362, 1.32), (0.86, 0.01, 0.02))
for z0, z1 in ((0.15, 1.3), (1.34, 1.95)):
    b.box(CREAM, (0, 0.365, (z0 + z1) / 2), (0.86, 0.02, z1 - z0))
b.box(STEEL, (0.36, 0.41, 1.0), (0.04, 0.06, 0.5)); b.box(STEEL, (0.36, 0.41, 1.6), (0.04, 0.06, 0.3))
b.box(GOLD, (0, 0.38, 1.9), (0.5, 0.01, 0.06))
for i, (x, z, c) in enumerate(((-0.2, 1.05, WHITE), (0.05, 0.8, WHITE), (-0.15, 0.55, WHITE))):
    b.box(c, (x, 0.378, z), (0.22, 0.004, 0.28), rot=(0, (i - 1) * 0.12, 0))
    b.cyl([RED, YELLOW, TEAL][i], (x, 0.383, z + 0.13), 0.025, 0.012, rot=(math.pi / 2, 0, 0))
logo(b, (-0.2, 0.38, 1.7), 0.22)
made.append(('fridge', b.done('fridge')))

# ---------------- counter: kitchen base cabinet, purple doors, steel worktop, plates and a cutting board
b = B()
b.box(DARK, (0, 0, 0.05), (1.9, 0.62, 0.1))
b.box(CREAM, (0, 0, 0.48), (1.9, 0.62, 0.76))
for x in (-0.71, -0.24, 0.24, 0.71):
    b.box(PURPLE, (x, 0.315, 0.46), (0.44, 0.02, 0.66))
    b.box(GOLD, (x + 0.15, 0.33, 0.68), (0.04, 0.02, 0.14))
b.box(STEEL, (0, 0, 0.9), (1.94, 0.66, 0.05))
b.box(WOOD, (-0.45, 0.02, 0.935), (0.45, 0.3, 0.025))
for i in range(4): b.cyl(WHITE, (0.35 + i * 0.012, 0.0, 0.94 + i * 0.012), 0.12, 0.012)
b.cyl(TEAL, (0.75, -0.05, 0.99), 0.06, 0.14)
made.append(('counter', b.done('counter')))

# ---------------- stove: steel range with four burners, knobs, an oven window and a pot
b = B()
b.box(GUN, (0, 0, 0.46), (0.9, 0.66, 0.92))
b.box(STEEL, (0, 0, 0.93), (0.92, 0.68, 0.03))
for x in (-0.22, 0.22):
    for y in (-0.15, 0.15):
        b.cyl(BLACK, (x, y, 0.955), 0.12, 0.02); b.cyl(STEEL, (x, y, 0.968), 0.08, 0.01)
b.box(STEEL, (0, 0.34, 0.62), (0.78, 0.02, 0.5)); b.box(BLACK, (0, 0.352, 0.6), (0.5, 0.01, 0.3))
b.box(STEEL, (0, 0.38, 0.85), (0.6, 0.04, 0.03))
for i in range(4): b.cyl(BLACK, (-0.3 + i * 0.2, 0.35, 0.89), 0.03, 0.03, rot=(math.pi / 2, 0, 0))
b.box(GUN, (0, -0.31, 1.15), (0.92, 0.04, 0.4)); b.box(PURPLE, (0, -0.285, 1.25), (0.92, 0.01, 0.06))
b.cyl(STEEL, (0.22, 0.15, 1.05), 0.14, 0.18); b.cyl(STEEL, (0.4, 0.15, 1.1), 0.015, 0.16, rot=(0, math.pi / 2, 0))
made.append(('stove', b.done('stove')))

for i, (k, o) in enumerate(made):
    export(o, k)
    o.location = ((i % 5) * 2.0, (i // 5) * 2.5, 0)
print('built', [(k, len(o.data.polygons)) for k, o in made])
