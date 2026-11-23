# MX Mortem - turn a Hunyuan3D mesh + its turnaround sheet into a painted, rigged, Unity-ready MX
# (same pipeline as Aagar).  Set CFG before exec-ing this file.
import bpy, numpy as np
from mathutils import Vector, Matrix
C = CFG
D = "/Users/adhiparamkusham/MX Mortem/Omega3D/"
RES = "/Users/adhiparamkusham/MX Mortem/Assets/MXMortem/Resources/Omega/"
NAME = C['name']
HT = 2.15
# ---------- 0. import + normalise
for o in list(bpy.data.objects): bpy.data.objects.remove(o, do_unlink=True)
bpy.ops.import_scene.gltf(filepath=C['glb'])
mesh = [o for o in bpy.context.scene.objects if o.type == 'MESH'][0]
mesh.name = NAME + 'Mesh'
for o in list(bpy.context.scene.objects):
    if o.type == 'MESH': continue
    for ch in o.children: 
        mw = ch.matrix_world.copy(); ch.parent = None; ch.matrix_world = mw
    bpy.data.objects.remove(o, do_unlink=True)
bpy.ops.object.select_all(action='DESELECT'); mesh.select_set(True); bpy.context.view_layer.objects.active = mesh
bpy.ops.object.transform_apply(location=True, rotation=True, scale=True)
me = mesh.data
co = np.array([v.co for v in me.vertices])
co[:, 2] -= co[:, 2].min(); co[:, 0] -= (co[:, 0].min() + co[:, 0].max()) / 2
co *= HT / co[:, 2].max()
tor = co[(co[:, 2] > 0.85) & (co[:, 2] < 1.25) & (np.abs(co[:, 0]) < 0.25)]
co[:, 1] -= np.median(tor[:, 1])
if C.get('center_body'):
    co[:, 0] -= np.median(tor[:, 0])      # the generated mesh can sit off-centre: put the spine at x = 0
me.vertices.foreach_set('co', co.astype(np.float32).ravel()); me.update()
for p in me.polygons: p.use_smooth = True
nrm = np.array([v.normal for v in me.vertices])
TOPR, BOTR = C['rows']
SZ = (BOTR - TOPR) / HT
SX = C['span_px'] / (co[:, 0].max() - co[:, 0].min())
rowz = lambda r: HT - (r - TOPR) / SZ
print('0. normalised', len(co), 'SX', round(SX, 1), 'SZ', round(SZ, 1))

# ---------- 1. paint from the sheet
src = bpy.data.images.load(C['sheet'], check_existing=True); W, H = src.size
sp = np.array(src.pixels[:], dtype=np.float32).reshape(H, W, 4)[::-1, :, :3]
bg = np.median(np.concatenate([sp[:, :6], sp[:, -6:]], 1), 1)[:, None, :]
mask = (np.abs(sp - bg).sum(2) > 0.16) | ((sp[:, :, 0] - sp[:, :, 2]) > 0.055)
fi = bpy.data.images.load(C['filled'], check_existing=True)
px = np.array(fi.pixels[:], dtype=np.float32).reshape(H, W, 4)[::-1, :, :3]
rows = np.clip(TOPR + (HT - co[:, 2]) * SZ, 0, H - 1)
def sample(u, r):
    u = np.clip(u, 0, W - 1.001); r = np.clip(r, 0, H - 1.001)
    u0 = u.astype(int); r0 = r.astype(int); fu = (u - u0)[:, None]; fr = (r - r0)[:, None]
    return px[r0, u0] * (1 - fu) * (1 - fr) + px[r0, u0 + 1] * fu * (1 - fr) + px[r0 + 1, u0] * (1 - fu) * fr + px[r0 + 1, u0 + 1] * fu * fr
sa, sb = C['side_win']
rr = rows.astype(int); out = {}
for r in range(int(TOPR), int(BOTR)):
    k = np.abs(rr - r) <= 2
    if k.sum() < 5: continue
    m0, m1 = co[k, 1].min(), co[k, 1].max()
    xs = np.where(mask[r, sa:sb])[0]
    if len(xs) > 2 and m1 - m0 > 0.03: out[r] = (sa + xs.min(), sa + xs.max(), m0, m1)
ks = np.array(sorted(out)); a = np.array([out[k] for k in ks], float)
def sm(x): return np.array([np.median(x[max(0, i - 6):i + 7]) for i in range(len(x))])
sc = sm((a[:, 1] - a[:, 0]) / (a[:, 3] - a[:, 2])); ic = sm((a[:, 0] + a[:, 1]) / 2); mc = sm((a[:, 2] + a[:, 3]) / 2)
us = np.interp(rows, ks, ic) + (co[:, 1] - np.interp(rows, ks, mc)) * np.interp(rows, ks, sc)
Cs = sample(us, rows)
Cf = sample(C['front_c'] + co[:, 0] * SX, rows)
arm = np.abs(co[:, 0]) > C['arm_x']
ub = np.where(arm, C['back_arm_c'] - co[:, 0] * SX * C['back_arm_k'], C['back_c'] - co[:, 0] * SX)
Cb = sample(ub, rows)
p = 4
wf = np.maximum(-nrm[:, 1], 0) ** p + 0.03; wb = np.maximum(nrm[:, 1], 0) ** p; ws = np.abs(nrm[:, 0]) ** p * 0.8
col = (Cf * wf[:, None] + Cb * wb[:, None] + Cs * ws[:, None]) / (wf + wb + ws)[:, None]
col = np.where(col <= 0.04045, col / 12.92, ((col + 0.055) / 1.055) ** 2.4)
ca = me.color_attributes.get('Col') or me.color_attributes.new('Col', 'FLOAT_COLOR', 'POINT')
ca.data.foreach_set('color', np.concatenate([col, np.ones((len(col), 1))], 1).astype(np.float32).ravel())
me.update()
print('1. painted')

# ---------- 2. skeleton from the sheet's joint rows, refined against the mesh
def slab(sel):
    k = sel
    return co[k].mean(0) if k.sum() > 3 else None
def spine_pt(r):
    z = rowz(r); pnt = slab((np.abs(co[:, 2] - z) < 0.02) & (np.abs(co[:, 0]) < 0.2))
    return Vector((0, pnt[1] if pnt is not None else 0, z))
def arm_pt(dx, side):
    x = side * dx / SX; z0 = rowz(C['arm_row'])
    pnt = slab((np.abs(co[:, 0] - x) < 0.02) & (np.abs(co[:, 2] - z0) < 0.2))
    return Vector((x, pnt[1], pnt[2])) if pnt is not None else Vector((x, 0, z0))
def leg_pt(r, side):
    z = rowz(r); pnt = slab((np.abs(co[:, 2] - z) < 0.02) & (co[:, 0] * side > 0.02) & (np.abs(co[:, 0]) < 0.4))
    return Vector((pnt[0], pnt[1], z)) if pnt is not None else Vector((side * 0.15, 0, z))
R = C['spine_rows']    # hips, spine, chest, neck, head base, head top
sp_ = [spine_pt(r) for r in R]
B = {'Hips': (sp_[0], sp_[1]), 'Spine': (sp_[1], sp_[2]), 'Chest': (sp_[2], sp_[3]), 'Neck': (sp_[3], sp_[4]), 'Head': (sp_[4], sp_[5])}
for side, sd in ((1, 'Left'), (-1, 'Right')):
    sh0 = Vector((side * 0.04, sp_[3].y, rowz(C['arm_row']) + 0.02))
    j = [arm_pt(d, side) for d in C['arm_px']]          # shoulder joint, elbow, wrist, tip
    B[sd + 'Shoulder'] = (sh0, j[0]); B[sd + 'UpperArm'] = (j[0], j[1]); B[sd + 'LowerArm'] = (j[1], j[2]); B[sd + 'Hand'] = (j[2], j[3])
    hip, knee, ank = [leg_pt(r, side) for r in C['leg_rows']]
    toe_y = co[(co[:, 2] < 0.08) & (co[:, 0] * side > 0.02), 1].min()
    foot = Vector((ank.x, ank.y + (toe_y - ank.y) * 0.55, 0.07)); toes = Vector((ank.x, toe_y + 0.02, 0.04))
    B[sd + 'UpperLeg'] = (hip, knee); B[sd + 'LowerLeg'] = (knee, ank); B[sd + 'Foot'] = (ank, foot); B[sd + 'Toes'] = (foot, toes)
arm_d = bpy.data.armatures.new(NAME + '_Rig'); rig = bpy.data.objects.new(NAME + '_Rig', arm_d); bpy.context.scene.collection.objects.link(rig)
bpy.ops.object.select_all(action='DESELECT'); rig.select_set(True); bpy.context.view_layer.objects.active = rig
bpy.ops.object.mode_set(mode='EDIT')
PAR = {'Spine': 'Hips', 'Chest': 'Spine', 'Neck': 'Chest', 'Head': 'Neck'}
for sd in ('Left', 'Right'):
    PAR.update({sd + 'Shoulder': 'Chest', sd + 'UpperArm': sd + 'Shoulder', sd + 'LowerArm': sd + 'UpperArm', sd + 'Hand': sd + 'LowerArm',
                sd + 'UpperLeg': 'Hips', sd + 'LowerLeg': sd + 'UpperLeg', sd + 'Foot': sd + 'LowerLeg', sd + 'Toes': sd + 'Foot'})
eb = {}
for n, (h, t) in B.items():
    b = arm_d.edit_bones.new(n); b.head = h; b.tail = t if (t - h).length > 0.01 else h + Vector((0, 0, 0.05)); eb[n] = b
for n, pn in PAR.items(): eb[n].parent = eb[pn]
bpy.ops.object.mode_set(mode='OBJECT')
print('2. skeleton', {k: tuple(round(c, 2) for c in v[0]) for k, v in B.items() if 'Left' in k or k in ('Hips', 'Neck', 'Head')})

# ---------- 3. weights
names = list(B)
segs = np.array([[tuple(B[n][0]), tuple(B[n][1])] for n in names], float)
P = co[:, None, :]; A = segs[None, :, 0, :]; Bv = segs[None, :, 1, :]
AB = Bv - A; t = np.clip(((P - A) * AB).sum(2) / np.maximum((AB * AB).sum(2), 1e-6), 0, 1)
d = np.linalg.norm(P - (A + AB * t[:, :, None]), axis=2)
side = np.array([1 if n.startswith('Left') else (-1 if n.startswith('Right') else 0) for n in names])
bad = ((co[:, 0:1] < -0.04) & (side[None, :] == 1)) | ((co[:, 0:1] > 0.04) & (side[None, :] == -1))
d = np.where(bad, 9.0, d)
head_zone = (co[:, 2] > C['head_z']) & (np.abs(co[:, 0]) < C['head_x'])
order = np.argsort(d, 1)[:, :2]
w = np.exp(-np.take_along_axis(d, order, 1) / 0.035); w /= w.sum(1, keepdims=True)
vg = {n: mesh.vertex_groups.new(name=n) for n in names}
for i in range(len(co)):
    if head_zone[i]: vg['Head'].add([i], 1.0, 'REPLACE'); continue
    for jj in range(2):
        if w[i, jj] > 0.02: vg[names[order[i, jj]]].add([i], float(w[i, jj]), 'REPLACE')
mesh.parent = rig
mod = mesh.modifiers.new('Armature', 'ARMATURE'); mod.object = rig
print('3. skinned')

# ---------- 4. true T-pose for Unity's humanoid: straighten the arms, apply as rest
bpy.ops.object.select_all(action='DESELECT'); rig.select_set(True); bpy.context.view_layer.objects.active = rig
bpy.ops.object.mode_set(mode='POSE')
for sd, sx in (('Left', 1), ('Right', -1)):
    for n in ('UpperArm', 'LowerArm', 'Hand'):
        pb = rig.pose.bones[sd + n]; bpy.context.view_layer.update()
        q = (pb.tail - pb.head).normalized().rotation_difference(Vector((sx, 0, 0)))
        M = pb.matrix.copy(); loc = M.to_translation()
        pb.matrix = Matrix.Translation(loc) @ q.to_matrix().to_4x4() @ Matrix.Translation(-loc) @ M
        bpy.context.view_layer.update()
bpy.ops.object.mode_set(mode='OBJECT')
bpy.ops.object.select_all(action='DESELECT'); mesh.select_set(True); bpy.context.view_layer.objects.active = mesh
bpy.ops.object.modifier_apply(modifier='Armature')
bpy.ops.object.select_all(action='DESELECT'); rig.select_set(True); bpy.context.view_layer.objects.active = rig
bpy.ops.object.mode_set(mode='POSE'); bpy.ops.pose.select_all(action='SELECT'); bpy.ops.pose.armature_apply(selected=False)
bpy.ops.object.mode_set(mode='OBJECT')
mod = mesh.modifiers.new('Armature', 'ARMATURE'); mod.object = rig
print('4. T-pose')

# ---------- 5. bake the colours to a texture
bpy.ops.object.select_all(action='DESELECT'); mesh.select_set(True); bpy.context.view_layer.objects.active = mesh
while me.uv_layers: me.uv_layers.remove(me.uv_layers[0])
me.uv_layers.new(name='UVMap')
bpy.ops.object.mode_set(mode='EDIT'); bpy.ops.mesh.select_all(action='SELECT')
bpy.ops.uv.smart_project(angle_limit=1.15, island_margin=0.004)
bpy.ops.object.mode_set(mode='OBJECT')
tex = bpy.data.images.new(NAME + '_BaseColor', 2048, 2048)
mat = bpy.data.materials.new(NAME + '_Body'); mat.use_nodes = True
nt = mat.node_tree; nt.nodes.clear()
vc = nt.nodes.new('ShaderNodeVertexColor'); vc.layer_name = 'Col'
em = nt.nodes.new('ShaderNodeEmission'); outn = nt.nodes.new('ShaderNodeOutputMaterial')
nt.links.new(vc.outputs[0], em.inputs[0]); nt.links.new(em.outputs[0], outn.inputs[0])
tn = nt.nodes.new('ShaderNodeTexImage'); tn.image = tex; nt.nodes.active = tn
me.materials.clear(); me.materials.append(mat)
scn = bpy.context.scene; scn.render.engine = 'CYCLES'; scn.cycles.samples = 4; scn.render.bake.margin = 8
bpy.ops.object.bake(type='EMIT')
tex.filepath_raw = RES + NAME + '_BaseColor.png'; tex.file_format = 'PNG'; tex.save()
nt.nodes.clear()
tn = nt.nodes.new('ShaderNodeTexImage'); tn.image = tex
bs = nt.nodes.new('ShaderNodeBsdfPrincipled'); outn = nt.nodes.new('ShaderNodeOutputMaterial')
nt.links.new(tn.outputs[0], bs.inputs['Base Color']); nt.links.new(bs.outputs[0], outn.inputs[0])
print('5. baked')

# ---------- 6. save + export
bpy.ops.wm.save_as_mainfile(filepath=D + NAME + '.blend')
bpy.ops.object.select_all(action='DESELECT'); rig.select_set(True); mesh.select_set(True)
bpy.ops.export_scene.fbx(filepath=RES + NAME + '_Rigged.fbx', use_selection=True, object_types={'ARMATURE', 'MESH'}, apply_scale_options='FBX_SCALE_ALL',
                         axis_forward='-Z', axis_up='Y', add_leaf_bones=False, bake_anim=False, mesh_smooth_type='FACE',
                         use_armature_deform_only=True, path_mode='STRIP')
print('6. exported', RES + NAME + '_Rigged.fbx')
