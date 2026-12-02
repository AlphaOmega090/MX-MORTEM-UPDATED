# SESSION G2: build the full technician body with legs, weight it properly, and cut it to
# what a first-person camera may see. Also re-exports the FP arms and the three tools at
# their true metre size, so ViewModel no longer has to rescale anything at runtime.
#   Blender -b --factory-startup --python build_body.py -- <outdir>
import bpy, bmesh, sys, os, math
from mathutils import Vector, Matrix

OUT = sys.argv[sys.argv.index("--") + 1]
DL = os.path.expanduser("~/Downloads/")
os.makedirs(os.path.join(OUT, "tex"), exist_ok=True)

TARGET_H = 1.75          # the player capsule is 1.75 m: the body is built at that height
NECK = 1.445             # head and helmet are cut here (just under the jaw)
ARM_CUT = 0.335          # arms are cut at mid-upper-arm, where the FP arms take over
TOOL_MAG = 0.487         # a handheld module at the body's own scale: it rides the body's hand


def only(objs):
    bpy.ops.object.select_all(action='DESELECT')
    for o in objs:
        o.select_set(True)
    bpy.context.view_layer.objects.active = objs[0]


def load_tech():
    bpy.ops.wm.read_factory_settings(use_empty=True)
    bpy.ops.import_scene.gltf(filepath=DL + "saldgs.glb")
    mesh = [o for o in bpy.data.objects if o.type == 'MESH'][0]
    only([mesh])
    bpy.ops.object.transform_apply(location=True, rotation=True, scale=True)
    co = [v.co for v in mesh.data.vertices]
    z0 = min(p.z for p in co)
    z1 = max(p.z for p in co)
    s = TARGET_H / (z1 - z0)
    mesh.data.transform(Matrix.Scale(s, 4))
    mesh.data.transform(Matrix.Translation((0, 0, -z0 * s)))
    mesh.name = "Technician"
    bpy.context.view_layer.update()
    co = [v.co for v in mesh.data.vertices]
    print("BODY scale %.4f height %.3f verts %d" % (s, max(p.z for p in co), len(mesh.data.vertices)))
    return mesh, s


def save_textures(prefix):
    for img in list(bpy.data.images):
        if img.size[0] == 0:
            continue
        low = img.name.lower()
        if "normal" in low:
            name, fmt, ext = prefix + "_normal", 'PNG', "png"
        elif "metallic" in low or "roughness" in low:
            name, fmt, ext = prefix + "_orm", 'JPEG', "jpg"
        else:
            name, fmt, ext = prefix + "_base", 'JPEG', "jpg"
        path = os.path.join(OUT, "tex", name + "." + ext)
        img.scale(1024, 1024)
        img.file_format = fmt
        img.filepath_raw = path
        try:
            img.save(filepath=path)
            print("TEX", name, os.path.getsize(path) // 1024, "KB")
        except Exception as e:
            print("TEXFAIL", name, e)


# ------------------------------------------------------------------ skeleton
def bones_def():
    hipx, kneex, ankx = 0.155, 0.170, 0.185
    return [
        # name, head, tail, parent
        ("Hips",       (0, 0, 0.86), (0, 0, 0.95), None),
        ("Spine",      (0, 0, 0.95), (0, 0, 1.10), "Hips"),
        ("Chest",      (0, 0, 1.10), (0, 0, 1.30), "Spine"),
        ("Neck",       (0, 0, 1.30), (0, 0, 1.44), "Chest"),
        ("Head",       (0, 0, 1.44), (0, 0, 1.70), "Neck"),
        ("Shoulder_R", (0.05, 0, 1.315), (0.19, 0, 1.325), "Chest"),
        ("UpperArm_R", (0.19, 0, 1.325), (0.49, 0, 1.335), "Shoulder_R"),
        ("Forearm_R",  (0.49, 0, 1.335), (0.70, 0, 1.330), "UpperArm_R"),
        ("Hand_R",     (0.70, 0, 1.330), (0.86, 0, 1.325), "Forearm_R"),
        ("Shoulder_L", (-0.05, 0, 1.315), (-0.19, 0, 1.325), "Chest"),
        ("UpperArm_L", (-0.19, 0, 1.325), (-0.49, 0, 1.335), "Shoulder_L"),
        ("Forearm_L",  (-0.49, 0, 1.335), (-0.70, 0, 1.330), "UpperArm_L"),
        ("Hand_L",     (-0.70, 0, 1.330), (-0.86, 0, 1.325), "Forearm_L"),
        ("Thigh_R",    (hipx, 0, 0.845), (kneex, 0, 0.44), "Hips"),
        ("Shin_R",     (kneex, 0, 0.44), (ankx, 0.01, 0.115), "Thigh_R"),
        ("Foot_R",     (ankx, 0.01, 0.115), (ankx, -0.115, 0.035), "Shin_R"),
        ("Toe_R",      (ankx, -0.115, 0.035), (ankx, -0.205, 0.02), "Foot_R"),
        ("Thigh_L",    (-hipx, 0, 0.845), (-kneex, 0, 0.44), "Hips"),
        ("Shin_L",     (-kneex, 0, 0.44), (-ankx, 0.01, 0.115), "Thigh_L"),
        ("Foot_L",     (-ankx, 0.01, 0.115), (-ankx, -0.115, 0.035), "Shin_L"),
        ("Toe_L",      (-ankx, -0.115, 0.035), (-ankx, -0.205, 0.02), "Foot_L"),
    ]


def build_rig():
    data = bpy.data.armatures.new("TechRig")
    arm = bpy.data.objects.new("TechRig", data)
    bpy.context.collection.objects.link(arm)
    bpy.context.view_layer.objects.active = arm
    bpy.ops.object.mode_set(mode='EDIT')
    made = {}
    for name, h, t, parent in bones_def():
        b = data.edit_bones.new(name)
        b.head = Vector(h)
        b.tail = Vector(t)
        b.use_connect = False
        b.envelope_distance = 0.09
        b.head_radius = 0.07
        b.tail_radius = 0.05
        if parent:
            b.parent = made[parent]
        made[name] = b
    bpy.ops.object.mode_set(mode='OBJECT')
    data.display_type = 'OCTAHEDRAL'
    arm.show_in_front = True
    return arm


# ------------------------------------------------------------------ weights
def link_copy(mesh, name):
    c = mesh.copy()
    c.data = mesh.data.copy()
    c.name = name
    bpy.context.collection.objects.link(c)
    return c


def heat(parent_obj, arm):
    # parent_set parents the SELECTED objects to the ACTIVE one: the armature must be active
    bpy.ops.object.select_all(action='DESELECT')
    parent_obj.select_set(True)
    arm.select_set(True)
    bpy.context.view_layer.objects.active = arm
    try:
        bpy.ops.object.parent_set(type='ARMATURE_AUTO')
        have = [g.name for g in parent_obj.vertex_groups if any(v.groups for v in parent_obj.data.vertices)]
        return len(have)
    except Exception as e:
        print("HEATFAIL", e)
        return 0


def make_proxy(mesh, target):
    p = link_copy(mesh, "Proxy")
    p.data = mesh.data.copy()
    bpy.context.view_layer.objects.active = p
    ratio = float(target) / max(1, len(p.data.vertices))
    if ratio < 0.95:
        only([p])
        m = p.modifiers.new("Dec", 'DECIMATE')
        m.ratio = ratio
        bpy.ops.object.modifier_apply(modifier=m.name)
    print("PROXY decimated verts", len(p.data.vertices))
    return p


def weight_body(mesh, arm):
    """heat weights on a decimated, watertight proxy, then transfer them onto the real mesh"""
    proxy = make_proxy(mesh, 12000)
    n = heat(proxy, arm)
    if n < 4:
        print("PROXY heat failed, voxel remesh retry")
        bpy.ops.object.select_all(action='DESELECT')
        only([proxy])
        proxy.data.remesh_voxel_size = 0.018
        try:
            bpy.ops.object.voxel_remesh()
        except Exception as e:
            print("REMESHFAIL", e)
        print("PROXY remeshed verts", len(proxy.data.vertices))
        for g in list(proxy.vertex_groups):
            proxy.vertex_groups.remove(g)
        n = heat(proxy, arm)
    if n < 4:
        print("PROXY envelope fallback")
        for g in list(proxy.vertex_groups):
            proxy.vertex_groups.remove(g)
        bpy.ops.object.select_all(action='DESELECT')
        proxy.select_set(True)
        arm.select_set(True)
        bpy.context.view_layer.objects.active = arm
        bpy.ops.object.parent_set(type='ARMATURE_ENVELOPE')
        n = len([g for g in proxy.vertex_groups if any(v.groups for v in proxy.data.vertices)])
    print("PROXY weight groups", n)
    if n < 4:
        return False

    # transfer onto the real, dense mesh: nearest face, interpolated, all groups by name
    for g in list(mesh.vertex_groups):
        mesh.vertex_groups.remove(g)
    only([mesh, proxy])
    bpy.context.view_layer.objects.active = proxy
    mesh.select_set(True)
    bpy.ops.object.data_transfer(use_reverse_transfer=False,
                                 data_type='VGROUP_WEIGHTS', use_create=True,
                                 vert_mapping='POLYINTERP_NEAREST',
                                 layers_select_src='ALL', layers_select_dst='NAME',
                                 mix_mode='REPLACE')
    print("TRANSFER groups", len(mesh.vertex_groups))
    bpy.data.objects.remove(proxy, do_unlink=True)

    if not any(m.type == 'ARMATURE' for m in mesh.modifiers):
        md = mesh.modifiers.new("Armature", 'ARMATURE')
        md.object = arm
    if mesh.parent != arm:
        mesh.parent = arm

    # every vertex must move with something: repair the few the interpolation missed
    names = [b.name for b in arm.data.bones]
    segs = [(n, Vector(h), Vector(t)) for n, h, t, _p in bones_def()]
    values = {}
    orphans = 0
    for v in mesh.data.vertices:
        tot = sum(g.weight for g in v.groups)
        if tot < 1e-4:
            orphans += 1
            p = mesh.matrix_world @ v.co
            best = min((( (p - (a + (b - a) * max(0.0, min(1.0, (p - a).dot(b - a) / max(1e-9, (b - a).dot(b - a))))) ).length, n)
                        for n, a, b in segs))
            mesh.vertex_groups[best[1]].add([v.index], 1.0, 'REPLACE')
    print("ORPHANS repaired", orphans)
    return True


# ------------------------------------------------------------------ geometry surgery
def cut(mesh, keep, caps=()):
    """delete every vertex the keep() test rejects, then close only the openings we made.
    The suit is a kit of open shell panels, so a global hole fill would invent faces all over
    it: each cut gets its own small cap, made from the panel's own boundary and UVs."""
    bm = bmesh.new()
    bm.from_mesh(mesh.data)
    kill = [v for v in bm.verts if not keep(v.co)]
    bmesh.ops.delete(bm, geom=kill, context='VERTS')
    bm.edges.ensure_lookup_table()
    for (cx, cy, cz, r) in caps:
        edges = [e for e in bm.edges if len(e.link_faces) == 1 and
                 all((v.co - Vector((cx, cy, cz))).length < r for v in e.verts)]
        if edges:
            bmesh.ops.holes_fill(bm, edges=edges, sides=0)
            print("CAP", (cx, cy, cz), len(edges), "edges")
    bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
    bm.to_mesh(mesh.data)
    bm.free()
    only([mesh])
    bpy.ops.object.mode_set(mode='EDIT')
    bpy.ops.mesh.select_all(action='SELECT')
    bpy.ops.mesh.normals_make_consistent(inside=False)
    bpy.ops.object.mode_set(mode='OBJECT')
    print("CUT verts", len(mesh.data.vertices), "polys", len(mesh.data.polygons))


def export(objs, path, bake=True):
    only(objs)
    # SESSION K1b: bake_space_transform writes the axis conversion INTO the object, and Unity's
    # importer reads that back as a negative X scale - the suit then renders inside-out through
    # back-face culling. The body is exported without it so the importer does the conversion as a
    # plain rotation and the geometry arrives with an outward normal and a scale of +1.
    bpy.ops.export_scene.fbx(filepath=path, use_selection=True,
                             object_types={'ARMATURE', 'MESH'},
                             add_leaf_bones=False, bake_anim=False,
                             mesh_smooth_type='FACE',
                             axis_forward='-Z', axis_up='Y',
                             global_scale=1.0,
                             apply_scale_options='FBX_SCALE_ALL',
                             use_space_transform=bake, bake_space_transform=bake,
                             path_mode='AUTO')
    print("FBX", os.path.basename(path), os.path.getsize(path) // 1024, "KB")


def set_bone(pb, head, tail):
    d = (Vector(tail) - Vector(head)).normalized()
    q = d.to_track_quat('Y', 'Z')
    pb.matrix = Matrix.Translation(Vector(head)) @ q.to_matrix().to_4x4()
    bpy.context.view_layer.update()


# ------------------------------------------------------------------ main
mesh, S = load_tech()
save_textures("tech")
arm = build_rig()
ok = weight_body(mesh, arm)
print("WEIGHTS ok" if ok else "WEIGHTS FAILED")
only([arm, mesh])
bpy.ops.wm.save_as_mainfile(filepath="/tmp/mx_rig.blend")
export([arm, mesh], os.path.join(OUT, "Technician_Rigged.fbx"))

# body: no head, no arms below mid-upper-arm
body = link_copy(mesh, "Technician_Body")
body.data = mesh.data.copy()
# the whole technician: torso, both full arms joined at the shoulders, legs and boots.
# only the head and helmet come off, and that opening gets a cap.
cut(body, lambda c: c.z < NECK, caps=((0.0, 0.0, 1.44, 0.17),))
body.parent = arm
only([arm, body])
export([arm, body], os.path.join(OUT, "Technician_Body.fbx"), bake=False)

# FP arms: cut to the arms, posed at the eye, origin at the eye
fp = link_copy(mesh, "Technician_FPArms")
fp.data = mesh.data.copy()
cut(fp, lambda c: abs(c.x) > 0.215 * S and 0.66 * S < c.z < 1.56)
bpy.context.view_layer.objects.active = arm
bpy.ops.object.mode_set(mode='POSE')
for side, sx in (("_R", 1.0), ("_L", -1.0)):
    S0 = Vector((0.187 * sx, -0.03, 1.332))
    E = Vector((0.317 * sx, -0.333, 1.211))
    W = Vector((0.284 * sx, -0.569, 1.190))
    T = W + Vector((-0.020 * sx, -0.154, -0.007))
    set_bone(arm.pose.bones["UpperArm" + side], S0, E)
    set_bone(arm.pose.bones["Forearm" + side], E, W)
    set_bone(arm.pose.bones["Hand" + side], W, T)
bpy.ops.object.mode_set(mode='OBJECT')
only([fp])
for m in list(fp.modifiers):
    if m.type == 'ARMATURE':
        bpy.ops.object.modifier_apply(modifier=m.name)
if not any(m.type == 'ARMATURE' for m in fp.modifiers):
    md = fp.modifiers.new("Armature", 'ARMATURE'); md.object = arm
bpy.context.view_layer.objects.active = arm
bpy.ops.object.mode_set(mode='POSE')
bpy.ops.pose.select_all(action='SELECT')
bpy.ops.pose.armature_apply(selected=False)
bpy.ops.object.mode_set(mode='OBJECT')
EYE = Vector((0.0, -0.06, 0.99)) * S
fp.data.transform(Matrix.Translation(-EYE))
arm.data.transform(Matrix.Translation(-EYE))
# view-model size: the first-person arms are deliberately smaller than life size, and that
# scale is baked into the mesh here instead of being applied at runtime
bb = [v.co for v in fp.data.vertices]
sz = (Vector((max(p[i] for p in bb) for i in range(3))) - Vector((min(p[i] for p in bb) for i in range(3)))).length
k = 0.62 / max(0.0001, sz)
fp.data.transform(Matrix.Scale(k, 4))
arm.data.transform(Matrix.Scale(k, 4))
bpy.context.view_layer.update()
bb = [v.co for v in fp.data.vertices]
print("FPARMS scale %.3f" % k, "verts", len(fp.data.vertices), "bounds",
      tuple(round(min(p[i] for p in bb), 3) for i in range(3)),
      tuple(round(max(p[i] for p in bb), 3) for i in range(3)))
only([arm, fp])
export([arm, fp], os.path.join(OUT, "Technician_FPArms.fbx"))

# tools, rebuilt at true size
bpy.ops.wm.read_factory_settings(use_empty=True)
bpy.ops.import_scene.gltf(filepath=DL + "utility_rig.glb")
parts = [o for o in bpy.data.objects if o.type == 'MESH']
only(parts)
bpy.ops.object.transform_apply(location=True, rotation=True, scale=True)
bpy.ops.mesh.separate(type='LOOSE')
save_textures("tool")
parts = [o for o in bpy.data.objects if o.type == 'MESH']
groups = {'Magnet': [], 'Grapple': [], 'Laser': []}
for o in parts:
    bb = [o.matrix_world @ v.co for v in o.data.vertices]
    cx = (min(p.x for p in bb) + max(p.x for p in bb)) / 2
    groups['Magnet' if cx < -0.15 else ('Laser' if cx > 0.25 else 'Grapple')].append(o)
for name, lst in groups.items():
    only(lst)
    bpy.ops.object.join()
    ob = bpy.context.object
    ob.name = "Tool_" + name
    ob.data.transform(ob.matrix_world)
    ob.matrix_world = Matrix.Identity(4)
    bb = [v.co for v in ob.data.vertices]
    mn = Vector((min(p[i] for p in bb) for i in range(3)))
    mx = Vector((max(p[i] for p in bb) for i in range(3)))
    c = (mn + mx) / 2
    ob.data.transform(Matrix.Translation(Vector((-c.x, -c.y, -mn.z))))
    ob.data.transform(Matrix.Rotation(math.radians(90), 4, 'X'))
    bb = [v.co for v in ob.data.vertices]
    size = (Vector((max(p[i] for p in bb) for i in range(3))) - Vector((min(p[i] for p in bb) for i in range(3)))).length
    ob.data.transform(Matrix.Scale(TOOL_MAG / size, 4))
    bb = [v.co for v in ob.data.vertices]
    print("TOOL", name, "verts", len(ob.data.vertices), "bounds",
          tuple(round(min(p[i] for p in bb), 3) for i in range(3)),
          tuple(round(max(p[i] for p in bb), 3) for i in range(3)))
    export([ob], os.path.join(OUT, "Tool_" + name + ".fbx"))
print("BUILD DONE")
