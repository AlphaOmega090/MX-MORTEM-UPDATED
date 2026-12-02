# Build the Session G assets from the two source GLBs:
#   Technician_Rigged.fbx  - full body, simple spine/neck/head/shoulder/arm/hand chain, automatic weights
#   Technician_FPArms.fbx  - both arms from mid-upper-arm down, posed at the camera, same bones
#   Tool_Magnet/Grapple/Laser.fbx - the utility rig split by X, origin at the wrist cuff
# and 1024 textures beside them. Run headless:
#   Blender -b --factory-startup --python build_technician.py -- <outdir>
import bpy, bmesh, sys, os, math
from mathutils import Vector, Matrix

OUT = sys.argv[sys.argv.index("--") + 1]
DL = os.path.expanduser("~/Downloads/")
os.makedirs(OUT, exist_ok=True)
os.makedirs(os.path.join(OUT, "tex"), exist_ok=True)

H = 1.077                      # measured height of the technician in the source
EYE = Vector((0.0, -0.06, 0.99))   # eye point that becomes the FP arms origin


def clear():
    bpy.ops.wm.read_factory_settings(use_empty=True)


def only(objs):
    bpy.ops.object.select_all(action='DESELECT')
    for o in objs:
        o.select_set(True)
    bpy.context.view_layer.objects.active = objs[0]


def mesh_of():
    return [o for o in bpy.data.objects if o.type == 'MESH'][0]


# ------------------------------------------------------------------ textures
def save_textures(prefix):
    """Resize every source texture to 1024 and write it next to the models."""
    made = {}
    for img in list(bpy.data.images):
        if img.size[0] == 0:
            continue
        base = img.name
        low = base.lower()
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
        except Exception as e:
            print("TEXFAIL", name, e)
            continue
        made[name] = path
        print("TEX", name, os.path.getsize(path) // 1024, "KB", img.size[:])
    return made


# ------------------------------------------------------------------ skeleton (T-pose, measured from the mesh)
BONES = [
    # name, head, tail, parent
    ("Hips",     (0, 0, 0.50), (0, 0, 0.60), None),
    ("Spine",    (0, 0, 0.60), (0, 0, 0.72), "Hips"),
    ("Chest",    (0, 0, 0.72), (0, 0, 0.82), "Spine"),
    ("Neck",     (0, 0, 0.82), (0, 0, 0.91), "Chest"),
    ("Head",     (0, 0, 0.91), (0, 0, 1.06), "Neck"),
    ("Shoulder_R", (0.035, 0, 0.815), (0.115, 0, 0.820), "Chest"),
    ("UpperArm_R", (0.115, 0, 0.820), (0.300, 0, 0.825), "Shoulder_R"),
    ("Forearm_R",  (0.300, 0, 0.825), (0.430, 0, 0.820), "UpperArm_R"),
    ("Hand_R",     (0.430, 0, 0.820), (0.535, 0, 0.815), "Forearm_R"),
    ("Shoulder_L", (-0.035, 0, 0.815), (-0.115, 0, 0.820), "Chest"),
    ("UpperArm_L", (-0.115, 0, 0.820), (-0.300, 0, 0.825), "Shoulder_L"),
    ("Forearm_L",  (-0.300, 0, 0.825), (-0.430, 0, 0.820), "UpperArm_L"),
    ("Hand_L",     (-0.430, 0, 0.820), (-0.535, 0, 0.815), "Forearm_L"),
]


def build_rig():
    arm_data = bpy.data.armatures.new("TechRig")
    arm = bpy.data.objects.new("TechRig", arm_data)
    bpy.context.collection.objects.link(arm)
    bpy.context.view_layer.objects.active = arm
    bpy.ops.object.mode_set(mode='EDIT')
    made = {}
    for name, h, t, parent in BONES:
        b = arm_data.edit_bones.new(name)
        b.head = Vector(h)
        b.tail = Vector(t)
        b.use_connect = False
        if parent:
            b.parent = made[parent]
        made[name] = b
    bpy.ops.object.mode_set(mode='OBJECT')
    arm.show_in_front = True
    return arm


# ------------------------------------------------------------------ weights
def dist_seg(p, a, b):
    ab = b - a
    t = max(0.0, min(1.0, (p - a).dot(ab) / max(1e-9, ab.dot(ab))))
    return (p - (a + ab * t)).length


def auto_weights(mesh, arm):
    """Automatic (heat) weights; if the solver gives up, fall back to distance weights."""
    only([mesh, arm])
    try:
        bpy.ops.object.parent_set(type='ARMATURE_AUTO')
        have = [g.name for g in mesh.vertex_groups if any(v.groups for v in mesh.data.vertices)]
        if have:
            print("WEIGHTS automatic", len(mesh.vertex_groups), "groups")
            return
    except Exception as e:
        print("WEIGHTS automatic failed:", e)
    # distance fallback
    for g in list(mesh.vertex_groups):
        mesh.vertex_groups.remove(g)
    for name, h, t, _p in BONES:
        mesh.vertex_groups.new(name=name)
    segs = [(n, Vector(h), Vector(t)) for n, h, t, _p in BONES]
    mw = mesh.matrix_world
    for v in mesh.data.vertices:
        p = mw @ v.co
        ds = sorted(((dist_seg(p, a, b), n) for n, a, b in segs))[:2]
        ws = [(1.0 / (d + 0.004) ** 3, n) for d, n in ds]
        tot = sum(w for w, _ in ws)
        for w, n in ws:
            mesh.vertex_groups[n].add([v.index], w / tot, 'REPLACE')
    mod = mesh.modifiers.new("Armature", 'ARMATURE')
    mod.object = arm
    mesh.parent = arm
    print("WEIGHTS distance fallback")


def set_bone(pb, head, tail):
    d = (Vector(tail) - Vector(head)).normalized()
    q = d.to_track_quat('Y', 'Z')
    pb.matrix = Matrix.Translation(Vector(head)) @ q.to_matrix().to_4x4()
    bpy.context.view_layer.update()


# ------------------------------------------------------------------ technician + FP arms
def build_technician():
    clear()
    bpy.ops.import_scene.gltf(filepath=DL + "saldgs.glb")
    mesh = mesh_of()
    mesh.name = "Technician"
    # bake the import transform into the mesh so the rig works in world space
    only([mesh])
    bpy.ops.object.transform_apply(location=True, rotation=True, scale=True)
    save_textures("tech")
    arm = build_rig()
    auto_weights(mesh, arm)

    # ---- full body, rest pose
    only([arm, mesh])
    fb = os.path.join(OUT, "Technician_Rigged.fbx")
    bpy.ops.export_scene.fbx(filepath=fb, use_selection=True, object_types={'ARMATURE', 'MESH'},
                             add_leaf_bones=False, bake_anim=False, mesh_smooth_type='FACE',
                             axis_forward='-Z', axis_up='Y', path_mode='AUTO')
    print("FBX Technician_Rigged", os.path.getsize(fb) // 1024, "KB")

    # ---- first-person arms: duplicate, cut to the arms, pose them at the camera
    only([mesh])
    bpy.ops.object.duplicate()
    fp = bpy.context.object
    fp.name = "Technician_FPArms"
    bm = bmesh.new()
    bm.from_mesh(fp.data)
    kill = [v for v in bm.verts if not (abs(v.co.x) > 0.215 and 0.66 < v.co.z < 0.96)]
    bmesh.ops.delete(bm, geom=kill, context='VERTS')
    bm.to_mesh(fp.data)
    bm.free()
    print("FPARMS verts", len(fp.data.vertices))

    # pose the arm chain: elbows forward and a little out, wrists in toward the middle
    bpy.context.view_layer.objects.active = arm
    bpy.ops.object.mode_set(mode='POSE')
    for side, sx in (("_R", 1.0), ("_L", -1.0)):
        S = Vector((0.115 * sx, -0.02, 0.820))
        E = Vector((0.195 * sx, -0.205, 0.745))
        W = Vector((0.175 * sx, -0.350, 0.732))
        T = W + Vector((-0.012 * sx, -0.095, -0.004))
        set_bone(arm.pose.bones["UpperArm" + side], S, E)
        set_bone(arm.pose.bones["Forearm" + side], E, W)
        set_bone(arm.pose.bones["Hand" + side], W, T)
    bpy.ops.object.mode_set(mode='OBJECT')

    # bake the pose into the arm mesh, then make that pose the rest pose so the skin deforms by zero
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
    print("FPARMS bones", len(arm.data.bones), "groups", len(fp.vertex_groups), "mods", [m.type for m in fp.modifiers])
    # put the eye point at the origin: the view model then sits at the camera with a zero offset
    shift = Matrix.Translation(-EYE)
    fp.data.transform(shift)
    arm.data.transform(shift)
    bpy.context.view_layer.update()
    bb = [v.co for v in fp.data.vertices]
    print("FPARMS bounds", tuple(round(min(p[i] for p in bb), 3) for i in range(3)),
          tuple(round(max(p[i] for p in bb), 3) for i in range(3)))
    only([arm, fp])
    fb = os.path.join(OUT, "Technician_FPArms.fbx")
    bpy.ops.export_scene.fbx(filepath=fb, use_selection=True, object_types={'ARMATURE', 'MESH'},
                             add_leaf_bones=False, bake_anim=False, mesh_smooth_type='FACE',
                             axis_forward='-Z', axis_up='Y', path_mode='AUTO')
    print("FBX Technician_FPArms", os.path.getsize(fb) // 1024, "KB", "selected", [o.name for o in bpy.context.selected_objects])


# ------------------------------------------------------------------ the 3 tools
def build_tools():
    clear()
    bpy.ops.import_scene.gltf(filepath=DL + "utility_rig.glb")
    meshes = [o for o in bpy.data.objects if o.type == 'MESH']
    only(meshes)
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
        bpy.ops.object.transform_apply(location=True, rotation=True, scale=True)
        ob.data.transform(ob.matrix_world)          # a clean, unrotated, unscaled object
        ob.matrix_world = Matrix.Identity(4)
        bb = [v.co for v in ob.data.vertices]
        mn = Vector((min(p[i] for p in bb) for i in range(3)))
        mx = Vector((max(p[i] for p in bb) for i in range(3)))
        c = (mn + mx) / 2
        # origin at the wrist cuff: bottom end, centred, on the tool's own axis
        ob.data.transform(Matrix.Translation(Vector((-c.x, -c.y, -mn.z))))
        # lay it along Blender -Y (forward) so it lands pointing +Z in Unity, cuff at the origin
        ob.data.transform(Matrix.Rotation(math.radians(90), 4, 'X'))
        # handheld size: the sources are display props ~0.65 tall
        s = 0.52
        ob.data.transform(Matrix.Scale(s, 4))
        bb = [v.co for v in ob.data.vertices]
        print("TOOL", name, "verts", len(ob.data.vertices),
              "bounds", tuple(round(min(p[i] for p in bb), 3) for i in range(3)),
              tuple(round(max(p[i] for p in bb), 3) for i in range(3)))
        only([ob])
        fb = os.path.join(OUT, "Tool_" + name + ".fbx")
        bpy.ops.export_scene.fbx(filepath=fb, use_selection=True, object_types={'MESH'},
                                 add_leaf_bones=False, bake_anim=False, mesh_smooth_type='FACE',
                                 axis_forward='-Z', axis_up='Y', path_mode='AUTO')
        print("FBX Tool_" + name, os.path.getsize(fb) // 1024, "KB")


build_technician()
build_tools()
print("BUILD DONE")
