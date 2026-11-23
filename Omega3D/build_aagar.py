# MX Mortem - builds Aagar (beagle animatronic) on an Omega-style humanoid skeleton and exports a Unity-ready FBX
import bpy, bmesh, math
from mathutils import Vector, Matrix
OUT_BLEND = "/Users/adhiparamkusham/MX Mortem/Omega3D/Aagar.blend"
OUT_FBX = "/Users/adhiparamkusham/MX Mortem/Assets/MXMortem/Resources/Omega/Aagar_Rigged.fbx"

for o in list(bpy.data.objects): bpy.data.objects.remove(o, do_unlink=True)
sc = bpy.context.scene

# ---------------- skeleton: Omega's bone layout, re-proportioned (shorter, stockier, bigger head) + a tail
B = {
 'Hips': (None, (0, 0, 0.92), (0, 0, 1.08)),
 'Spine': ('Hips', (0, 0, 1.08), (0, 0, 1.28)),
 'Chest': ('Spine', (0, 0, 1.28), (0, 0, 1.50)),
 'Neck': ('Chest', (0, 0, 1.50), (0, -0.02, 1.64)),
 'Head': ('Neck', (0, -0.02, 1.64), (0, -0.02, 2.02)),
 'Tail': ('Hips', (0, 0.17, 1.0), (0, 0.30, 1.30)),
 'LeftShoulder': ('Chest', (0.05, 0, 1.45), (0.24, 0, 1.47)),
 'LeftUpperArm': ('LeftShoulder', (0.24, 0, 1.47), (0.52, 0, 1.47)),
 'LeftLowerArm': ('LeftUpperArm', (0.52, 0, 1.47), (0.78, 0, 1.47)),
 'LeftHand': ('LeftLowerArm', (0.78, 0, 1.47), (0.94, 0, 1.47)),
 'LeftUpperLeg': ('Hips', (0.13, 0, 0.92), (0.15, -0.02, 0.52)),
 'LeftLowerLeg': ('LeftUpperLeg', (0.15, -0.02, 0.52), (0.16, 0.02, 0.14)),
 'LeftFoot': ('LeftLowerLeg', (0.16, 0.02, 0.14), (0.16, -0.15, 0.05)),
 'LeftToes': ('LeftFoot', (0.16, -0.15, 0.05), (0.16, -0.27, 0.04)),
}
for n in [n for n in B if n.startswith('Left')]:
    p, h, t = B[n]
    B['Right' + n[4:]] = (p.replace('Left', 'Right') if p and p.startswith('Left') else p, (-h[0], h[1], h[2]), (-t[0], t[1], t[2]))
arm = bpy.data.armatures.new('Aagar_Rig'); rig = bpy.data.objects.new('Aagar_Rig', arm); sc.collection.objects.link(rig)
bpy.context.view_layer.objects.active = rig; rig.select_set(True)
bpy.ops.object.mode_set(mode='EDIT')
eb = {}
for n, (p, h, t) in B.items():
    b = arm.edit_bones.new(n); b.head = h; b.tail = t; eb[n] = b
for n, (p, h, t) in B.items():
    if p: eb[n].parent = eb[p]
bpy.ops.object.mode_set(mode='OBJECT')
def bh(n): return Vector(B[n][1])
def bt(n): return Vector(B[n][2])

# ---------------- materials (from the friend's character sheet: khaki body, dark spots, dark brown ears, black bow tie)
def mat(name, col, rough=0.5, metal=0.0, emit=None, strength=1.5):
    m = bpy.data.materials.get(name) or bpy.data.materials.new(name)
    m.use_nodes = True
    bs = m.node_tree.nodes.get('Principled BSDF')
    bs.inputs['Base Color'].default_value = (*col, 1)
    bs.inputs['Roughness'].default_value = rough
    bs.inputs['Metallic'].default_value = metal
    if emit:
        bs.inputs['Emission Color'].default_value = (*emit, 1); bs.inputs['Emission Strength'].default_value = strength
    else:
        bs.inputs['Emission Strength'].default_value = 0.0
    m.diffuse_color = (*col, 1)
    return m
M = {
 'tan': mat('Aagar_Tan', (0.30, 0.24, 0.085), 0.55),          # khaki / olive coat
 'white': mat('Aagar_White', (0.55, 0.47, 0.27), 0.55),       # lighter muzzle, belly and paws
 'black': mat('Aagar_Black', (0.07, 0.05, 0.025), 0.5),       # dark spots
 'ear': mat('Aagar_Ear', (0.06, 0.035, 0.015), 0.6),          # dark brown ears
 'collar': mat('Aagar_Collar', (0.02, 0.02, 0.022), 0.35),    # black bow tie
 'gold': mat('Aagar_Gold', (0.85, 0.62, 0.18), 0.25, 1.0),
 'eye': mat('Aagar_Eye', (0.01, 0.01, 0.012), 0.08),          # big black eye sockets
 'iris': mat('Aagar_Iris', (0.55, 0.75, 0.9), 0.2, 0.0, (0.45, 0.7, 1.0), 2.5),  # pale, clouded blue: he's blind
 'metal': mat('Aagar_Metal', (0.12, 0.12, 0.13), 0.4, 0.85),  # endoskeleton
 'mouth': mat('Aagar_Mouth', (0.13, 0.03, 0.02), 0.6),
 'teeth': mat('Aagar_Teeth', (0.9, 0.86, 0.72), 0.3),
 'nose': mat('Aagar_Nose', (0.02, 0.015, 0.01), 0.2),
}

parts = []
def piece(obj, matkey, bone):
    obj.data.materials.append(M[matkey])
    vg = obj.vertex_groups.new(name=bone)
    vg.add(list(range(len(obj.data.vertices))), 1.0, 'REPLACE')
    for p in obj.data.polygons: p.use_smooth = True
    parts.append(obj)
    return obj

def ellip(name, c, s, matkey, bone, rot=(0, 0, 0), seg=28, ring=16):
    bpy.ops.mesh.primitive_uv_sphere_add(segments=seg, ring_count=ring, radius=1, location=c, rotation=rot)
    o = bpy.context.active_object; o.name = name; o.scale = s
    bpy.ops.object.transform_apply(location=False, rotation=True, scale=True)
    return piece(o, matkey, bone)

def limb(name, a, b, r, matkey, bone, squash=1.0):
    a = Vector(a); b = Vector(b); d = b - a
    q = d.to_track_quat('Z', 'Y')
    bpy.ops.mesh.primitive_uv_sphere_add(segments=24, ring_count=14, radius=1, location=(a + b) / 2)
    o = bpy.context.active_object; o.name = name
    o.rotation_mode = 'QUATERNION'; o.rotation_quaternion = q
    o.scale = (r, r * squash, d.length / 2 + r * 0.35)
    bpy.ops.object.transform_apply(location=False, rotation=True, scale=True)
    return piece(o, matkey, bone)

def rod(name, a, b, r, matkey, bone):
    a = Vector(a); b = Vector(b); d = b - a
    bpy.ops.mesh.primitive_cylinder_add(vertices=16, radius=r, depth=d.length, location=(a + b) / 2)
    o = bpy.context.active_object; o.name = name
    o.rotation_mode = 'QUATERNION'; o.rotation_quaternion = d.to_track_quat('Z', 'Y')
    bpy.ops.object.transform_apply(location=False, rotation=True, scale=True)
    return piece(o, matkey, bone)

def ring(name, c, axis, R, r, matkey, bone):
    bpy.ops.mesh.primitive_torus_add(major_radius=R, minor_radius=r, major_segments=28, minor_segments=8, location=c)
    o = bpy.context.active_object; o.name = name
    o.rotation_mode = 'QUATERNION'; o.rotation_quaternion = Vector(axis).to_track_quat('Z', 'Y')
    bpy.ops.object.transform_apply(location=False, rotation=True, scale=True)
    return piece(o, matkey, bone)

def joint(name, c, r, bone): return ellip(name, c, (r, r, r), 'metal', bone, seg=20, ring=12)

# ---------------- head: long skull-like snout, big black eye sockets, wide fanged grin, a tuft on top, long dark ears
H = 'Head'
ellip('cranium', (0, 0.03, 1.87), (0.24, 0.24, 0.22), 'tan', H)
ellip('snout', (0, -0.24, 1.8), (0.13, 0.22, 0.095), 'tan', H, rot=(math.radians(6), 0, 0))
ellip('snout_under', (0, -0.22, 1.755), (0.12, 0.2, 0.06), 'white', H)
ellip('jaw', (0, -0.2, 1.64), (0.12, 0.21, 0.05), 'tan', H, rot=(math.radians(-16), 0, 0))
ellip('jaw_under', (0, -0.19, 1.625), (0.105, 0.18, 0.04), 'white', H, rot=(math.radians(-16), 0, 0))
ellip('mouth', (0, -0.21, 1.69), (0.1, 0.18, 0.055), 'mouth', H)
ellip('tongue', (0, -0.2, 1.665), (0.07, 0.13, 0.025), 'mouth', H)
for i in range(9):
    x = -0.085 + i * 0.02125
    ellip('tooth_u', (x * 0.9, -0.395 + x * x * 5.5, 1.735), (0.012, 0.011, 0.026), 'teeth', H, seg=10, ring=6)
    ellip('tooth_l', (x * 0.8, -0.36 + x * x * 5.5, 1.66), (0.011, 0.01, 0.022), 'teeth', H, seg=10, ring=6)
for sx in (-1, 1):
    # the two big fangs
    bpy.ops.mesh.primitive_cone_add(vertices=12, radius1=0.022, depth=0.09, location=(sx * 0.075, -0.33, 1.69), rotation=(math.pi, 0, 0))
    piece(bpy.context.active_object, 'teeth', H)
    bpy.ops.mesh.primitive_cone_add(vertices=12, radius1=0.018, depth=0.07, location=(sx * 0.065, -0.3, 1.675))
    piece(bpy.context.active_object, 'teeth', H)
ellip('nose', (0, -0.455, 1.83), (0.055, 0.04, 0.04), 'nose', H)
ellip('spot_brow', (0, -0.14, 1.98), (0.04, 0.03, 0.035), 'black', H)
for sx in (-1, 1):
    # big round black eye sockets with a pale, clouded blue pupil
    ellip('socket', (sx * 0.1, -0.165, 1.92), (0.085, 0.06, 0.085), 'eye', H)
    ellip('iris', (sx * 0.1, -0.218, 1.905), (0.022, 0.012, 0.022), 'iris', H, seg=14, ring=8)
    ellip('cheek_spot', (sx * 0.15, -0.27, 1.82), (0.02, 0.015, 0.02), 'black', H, seg=12, ring=8)
    # long, flat, dark ears hanging from the top of the head
    ellip('ear_root', (sx * 0.2, 0.04, 2.02), (0.06, 0.08, 0.05), 'ear', H)
    ellip('ear', (sx * 0.3, 0.04, 1.8), (0.035, 0.12, 0.26), 'ear', H, rot=(0, math.radians(sx * -14), 0))
    ellip('ear_tip', (sx * 0.34, 0.04, 1.56), (0.034, 0.12, 0.07), 'ear', H, rot=(0, math.radians(sx * -14), 0))
# the tuft of hair on top: three rounded bumps
for i, (x, z, r) in enumerate(((-0.05, 2.1, 0.045), (0.0, 2.13, 0.05), (0.05, 2.1, 0.045))):
    ellip('tuft', (x, 0.0, z), (r, r * 0.7, r * 1.3), 'tan', H, rot=(0, math.radians(x * -300), 0))

# ---------------- neck (exposed endoskeleton) and the black bow tie
rod('neck_rod', bh('Neck') + Vector((0, 0, -0.02)), bt('Neck') + Vector((0, 0, 0.04)), 0.045, 'metal', 'Neck')
ring('neck_ring', (0, -0.01, 1.6), (0, 0, 1), 0.06, 0.015, 'metal', 'Neck')
for sx in (-1, 1):
    bpy.ops.mesh.primitive_cone_add(vertices=4, radius1=0.09, depth=0.16, location=(sx * 0.085, -0.2, 1.5), rotation=(0, math.radians(sx * -90), math.radians(45)))
    o = bpy.context.active_object; o.scale = (1, 0.45, 1); bpy.ops.object.transform_apply(scale=True)
    piece(o, 'collar', 'Chest')
ellip('bow_knot', (0, -0.215, 1.5), (0.035, 0.03, 0.035), 'collar', 'Chest')

# ---------------- torso: khaki plates, a lighter belly and dark spots, gaps showing the endoskeleton
ellip('chest', (0, 0.0, 1.38), (0.3, 0.21, 0.19), 'tan', 'Chest')
ellip('chest_plate', (0, -0.11, 1.35), (0.2, 0.11, 0.15), 'white', 'Chest')
ellip('spot_chest', (0.17, -0.14, 1.42), (0.07, 0.05, 0.06), 'black', 'Chest')
ellip('spot_back', (-0.12, 0.15, 1.4), (0.09, 0.06, 0.08), 'black', 'Chest')
rod('spine_rod', (0, 0.02, 1.08), (0, 0.02, 1.3), 0.05, 'metal', 'Spine')
ellip('belly', (0, -0.01, 1.17), (0.25, 0.19, 0.14), 'tan', 'Spine')
ellip('belly_plate', (0, -0.12, 1.16), (0.17, 0.09, 0.11), 'white', 'Spine')
ellip('spot_belly', (-0.15, -0.1, 1.2), (0.05, 0.04, 0.045), 'black', 'Spine')
ellip('pelvis', (0, 0.0, 0.96), (0.24, 0.18, 0.11), 'tan', 'Hips')
# a long tail, sweeping down and back then curling up
pts = [Vector((0, 0.17, 0.98)), Vector((0, 0.3, 0.86)), Vector((0, 0.45, 0.8)), Vector((0, 0.6, 0.84)), Vector((0, 0.72, 0.96))]
for i in range(len(pts) - 1):
    limb('tail', pts[i], pts[i + 1], 0.05 - i * 0.008, 'tan', 'Tail')
ellip('tail_tip', tuple(pts[-1] + Vector((0, 0.03, 0.05))), (0.03, 0.04, 0.06), 'white', 'Tail')

# ---------------- arms: chunky plates on a dark metal endoskeleton, big round mitten paws
for sd, sx in (('Left', 1), ('Right', -1)):
    ua, la, hd = sd + 'UpperArm', sd + 'LowerArm', sd + 'Hand'
    ellip('shoulder', tuple(bh(ua) + Vector((sx * 0.01, 0, 0.0))), (0.12, 0.12, 0.12), 'tan', ua)
    rod('upperarm_rod', bh(ua), bt(ua), 0.03, 'metal', ua)
    limb('upperarm', bh(ua) + Vector((sx * 0.1, 0, 0)), bt(ua) - Vector((sx * 0.05, 0, 0)), 0.095, 'tan', ua)
    joint('elbow', bh(la), 0.055, la)
    rod('lowerarm_rod', bh(la), bt(la), 0.028, 'metal', la)
    limb('lowerarm', bh(la) + Vector((sx * 0.06, 0, 0)), bt(la) - Vector((sx * 0.05, 0, 0)), 0.09, 'tan', la)
    ellip('spot_arm', tuple(bh(la) + Vector((sx * 0.12, -0.06, 0.05))), (0.04, 0.035, 0.035), 'black', la)
    joint('wrist', bt(la), 0.04, hd)
    ellip('palm', tuple(bh(hd) + Vector((sx * 0.1, 0, 0))), (0.12, 0.095, 0.06), 'tan', hd)
    for k, (dy, ln) in enumerate(((-0.06, 0.1), (-0.02, 0.11), (0.02, 0.11), (0.06, 0.09))):
        a = bh(hd) + Vector((sx * 0.19, dy, 0)); limb('finger', a, a + Vector((sx * ln, 0, -0.03)), 0.032, 'tan', hd)
    a = bh(hd) + Vector((sx * 0.07, -0.08, 0)); limb('thumb', a, a + Vector((sx * 0.04, -0.09, 0)), 0.033, 'tan', hd)

# ---------------- legs: thick plates, metal knees and ankles, big rounded feet with lighter toes
for sd, sx in (('Left', 1), ('Right', -1)):
    ul, ll, ft, te = sd + 'UpperLeg', sd + 'LowerLeg', sd + 'Foot', sd + 'Toes'
    rod('thigh_rod', bh(ul), bt(ul), 0.035, 'metal', ul)
    limb('thigh', bh(ul) - Vector((0, 0, 0.05)), bt(ul) + Vector((0, 0, 0.06)), 0.125, 'tan', ul)
    joint('knee', bh(ll), 0.06, ll)
    rod('shin_rod', bh(ll), bt(ll), 0.032, 'metal', ll)
    limb('shin', bh(ll) - Vector((0, 0, 0.07)), bt(ll) + Vector((0, 0, 0.07)), 0.11, 'tan', ll)
    if sx > 0: ellip('spot_leg', tuple(bh(ll) + Vector((sx * 0.08, -0.06, -0.08))), (0.04, 0.04, 0.05), 'black', ll)
    joint('ankle', bt(ll) + Vector((0, 0, 0.02)), 0.045, ft)
    ellip('foot', (sx * 0.16, -0.07, 0.075), (0.125, 0.2, 0.08), 'tan', ft)
    for k, dx in enumerate((-0.075, 0.0, 0.075)):
        ellip('toe', (sx * 0.16 + dx, -0.23, 0.05), (0.048, 0.06, 0.048), 'white', te, seg=16, ring=10)

# ---------------- join into one skinned mesh
bpy.ops.object.select_all(action='DESELECT')
for o in parts: o.select_set(True)
bpy.context.view_layer.objects.active = parts[0]
bpy.ops.object.join()
body = bpy.context.active_object; body.name = 'Aagar'
body.parent = rig
mod = body.modifiers.new('Armature', 'ARMATURE'); mod.object = rig
print('verts', len(body.data.vertices), 'mats', len(body.data.materials), 'groups', [g.name for g in body.vertex_groups][:30])

bpy.ops.wm.save_as_mainfile(filepath=OUT_BLEND)
if not globals().get('NO_EXPORT'):
  bpy.ops.object.select_all(action='DESELECT'); rig.select_set(True); body.select_set(True)
  bpy.ops.export_scene.fbx(filepath=OUT_FBX, use_selection=True, object_types={'ARMATURE', 'MESH'}, apply_scale_options='FBX_SCALE_ALL',
                         axis_forward='-Z', axis_up='Y', add_leaf_bones=False, bake_anim=False, mesh_smooth_type='FACE', use_armature_deform_only=True)
  print('exported', OUT_FBX)
