# MX Mortem - Aagar: paint the turnaround sheet onto the Hunyuan mesh, bake it to a texture, rig it, export to Unity.
import bpy, numpy as np
from mathutils import Vector
D = "/Users/adhiparamkusham/MX Mortem/Omega3D/"
FBX = "/Users/adhiparamkusham/MX Mortem/Assets/MXMortem/Resources/Omega/Aagar_Rigged.fbx"
TEX = "/Users/adhiparamkusham/MX Mortem/Assets/MXMortem/Resources/Omega/Aagar_BaseColor.png"
m = bpy.data.objects['AagarMesh']; me = m.data
# ---------- 1. project the sheet (background filled so edges don't pick up grey)
src = bpy.data.images.get('aagar_sheet.png') or bpy.data.images.load(D + 'aagar_sheet.png')
W, H = src.size
sp = np.array(src.pixels[:], dtype=np.float32).reshape(H, W, 4)[::-1, :, :3]
bg = np.median(np.concatenate([sp[:, :8], sp[:, -8:]], 1), 1)[:, None, :]
mask = np.abs(sp - bg).sum(2) > 0.27; mask[300:325, :] = False
fi = bpy.data.images.load(D + 'aagar_sheet_filled.png', check_existing=True)
px = np.array(fi.pixels[:], dtype=np.float32).reshape(H, W, 4)[::-1, :, :3]
co = np.array([v.co for v in me.vertices]); nrm = np.array([v.normal for v in me.vertices])
rows = np.clip(25 + (2.15 - co[:, 2]) * 448.8, 0, H - 1)
def sample(u, r):
    u = np.clip(u, 0, W - 1.001); r = np.clip(r, 0, H - 1.001)
    u0 = u.astype(int); r0 = r.astype(int); fu = (u - u0)[:, None]; fr = (r - r0)[:, None]
    return px[r0, u0] * (1 - fu) * (1 - fr) + px[r0, u0 + 1] * fu * (1 - fr) + px[r0 + 1, u0] * (1 - fu) * fr + px[r0 + 1, u0 + 1] * fu * fr
rr = rows.astype(int); out = {}
for r in range(20, 995):
    k = np.abs(rr - r) <= 2
    if k.sum() < 5: continue
    m0, m1 = co[k, 1].min(), co[k, 1].max()
    xs = np.where(mask[r, 725:(905 if 470 < r < 650 else 935)])[0]
    if len(xs) > 2 and m1 - m0 > 0.03: out[r] = (725 + xs.min(), 725 + xs.max(), m0, m1)
ks = np.array(sorted(out)); a = np.array([out[k] for k in ks], float)
def sm(x): return np.array([np.median(x[max(0, i - 6):i + 7]) for i in range(len(x))])
sc = sm((a[:, 1] - a[:, 0]) / (a[:, 3] - a[:, 2])); ic = sm((a[:, 0] + a[:, 1]) / 2); mc = sm((a[:, 2] + a[:, 3]) / 2)
us = np.interp(rows, ks, ic) + (co[:, 1] - np.interp(rows, ks, mc)) * np.interp(rows, ks, sc)
Cs = sample(us, rows); Cf = sample(371.5 + co[:, 0] * 484.7, rows); Cb = sample(1235.0 - co[:, 0] * 484.7, rows)
p = 4
wf = np.maximum(-nrm[:, 1], 0) ** p + 0.03; wb = np.maximum(nrm[:, 1], 0) ** p; ws = np.abs(nrm[:, 0]) ** p * 0.8
col = (Cf * wf[:, None] + Cb * wb[:, None] + Cs * ws[:, None]) / (wf + wb + ws)[:, None]
col = np.where(col <= 0.04045, col / 12.92, ((col + 0.055) / 1.055) ** 2.4)        # sRGB -> linear
ca = me.color_attributes.get('Col') or me.color_attributes.new('Col', 'FLOAT_COLOR', 'POINT')
ca.data.foreach_set('color', np.concatenate([col, np.ones((len(col), 1))], 1).astype(np.float32).ravel())
me.update()
print('1. painted')

# ---------- 2. bake the vertex colours into a 2048 texture on a fresh UV map
bpy.ops.object.select_all(action='DESELECT'); m.select_set(True); bpy.context.view_layer.objects.active = m
while me.uv_layers: me.uv_layers.remove(me.uv_layers[0])
me.uv_layers.new(name='UVMap')
bpy.ops.object.mode_set(mode='EDIT'); bpy.ops.mesh.select_all(action='SELECT')
bpy.ops.uv.smart_project(angle_limit=1.15, island_margin=0.004)
bpy.ops.object.mode_set(mode='OBJECT')
tex = bpy.data.images.get('Aagar_BaseColor') or bpy.data.images.new('Aagar_BaseColor', 2048, 2048)
mat = bpy.data.materials.get('Aagar_Body') or bpy.data.materials.new('Aagar_Body'); mat.use_nodes = True
nt = mat.node_tree; nt.nodes.clear()
vc = nt.nodes.new('ShaderNodeVertexColor'); vc.layer_name = 'Col'
em = nt.nodes.new('ShaderNodeEmission'); outn = nt.nodes.new('ShaderNodeOutputMaterial')
nt.links.new(vc.outputs[0], em.inputs[0]); nt.links.new(em.outputs[0], outn.inputs[0])
tn = nt.nodes.new('ShaderNodeTexImage'); tn.image = tex; nt.nodes.active = tn
me.materials.clear(); me.materials.append(mat)
sc_ = bpy.context.scene; sc_.render.engine = 'CYCLES'; sc_.cycles.samples = 4
sc_.render.bake.margin = 8
bpy.ops.object.bake(type='EMIT')
tex.filepath_raw = TEX; tex.file_format = 'PNG'; tex.save()
# final material: the baked texture (what Unity imports)
nt.nodes.clear()
tn = nt.nodes.new('ShaderNodeTexImage'); tn.image = tex
bs = nt.nodes.new('ShaderNodeBsdfPrincipled'); outn = nt.nodes.new('ShaderNodeOutputMaterial')
nt.links.new(tn.outputs[0], bs.inputs['Base Color']); nt.links.new(bs.outputs[0], outn.inputs[0])
bs.inputs['Roughness'].default_value = 0.55
print('2. baked', TEX)

# ---------- 3. skeleton fitted to this body (Omega's bone layout)
rig = bpy.data.objects['Aagar_Rig']
B = {
 'Hips': ((0, 0, 1.08), (0, 0, 1.25)), 'Spine': ((0, 0, 1.25), (0, 0, 1.42)), 'Chest': ((0, 0, 1.42), (0, 0, 1.64)),
 'Neck': ((0, -0.02, 1.64), (0, -0.04, 1.76)), 'Head': ((0, -0.04, 1.76), (0, -0.04, 2.1)),
 'Tail': ((0, 0.15, 1.1), (0, 0.25, 1.2)),
 'LeftShoulder': ((0.05, -0.02, 1.64), (0.2, -0.04, 1.68)), 'LeftUpperArm': ((0.2, -0.04, 1.68), (0.42, -0.09, 1.6)),
 'LeftLowerArm': ((0.42, -0.09, 1.6), (0.6, -0.25, 1.52)), 'LeftHand': ((0.6, -0.25, 1.52), (0.72, -0.42, 1.47)),
 'LeftUpperLeg': ((0.13, 0, 1.08), (0.165, 0.0, 0.64)), 'LeftLowerLeg': ((0.165, 0.0, 0.64), (0.19, 0.01, 0.2)),
 'LeftFoot': ((0.19, 0.01, 0.2), (0.21, -0.17, 0.07)), 'LeftToes': ((0.21, -0.17, 0.07), (0.22, -0.32, 0.05)),
}
for n in [n for n in B if n.startswith('Left')]:
    h, t = B[n]; B['Right' + n[4:]] = ((-h[0], h[1], h[2]), (-t[0], t[1], t[2]))
bpy.ops.object.select_all(action='DESELECT'); rig.select_set(True); bpy.context.view_layer.objects.active = rig
bpy.ops.object.mode_set(mode='EDIT')
for n, (h, t) in B.items():
    b = rig.data.edit_bones[n]; b.head = h; b.tail = t; b.roll = 0
bpy.ops.object.mode_set(mode='OBJECT')
print('3. skeleton fitted')

# ---------- 4. skin weights: distance to each bone segment, smooth falloff over the nearest two
names = [n for n in B if n != 'Tail']
segs = np.array([[B[n][0], B[n][1]] for n in names], float)
P = co[:, None, :]; A = segs[None, :, 0, :]; Bv = segs[None, :, 1, :]
AB = Bv - A; t = np.clip(((P - A) * AB).sum(2) / (AB * AB).sum(2), 0, 1)
d = np.linalg.norm(P - (A + AB * t[:, :, None]), axis=2)
# keep sides apart: a vertex on the left (+x) can't be moved by right-side bones and vice versa
side = np.array([1 if n.startswith('Left') else (-1 if n.startswith('Right') else 0) for n in names])
bad = ((co[:, 0:1] < -0.04) & (side[None, :] == 1)) | ((co[:, 0:1] > 0.04) & (side[None, :] == -1))
d = np.where(bad, 9.0, d)
# ears and the whole head stay on the head (not the shoulders)
hi = names.index('Head'); head_zone = (co[:, 2] > 1.73) & (np.abs(co[:, 0]) < 0.27)
order = np.argsort(d, 1)[:, :2]
w = np.exp(-np.take_along_axis(d, order, 1) / 0.035); w /= w.sum(1, keepdims=True)
for g in list(m.vertex_groups): m.vertex_groups.remove(g)
vg = {n: m.vertex_groups.new(name=n) for n in B}
for i in range(len(co)):
    if head_zone[i]:
        vg['Head'].add([i], 1.0, 'REPLACE'); continue
    for j in range(2):
        if w[i, j] > 0.02: vg[names[order[i, j]]].add([i], float(w[i, j]), 'REPLACE')
for md in list(m.modifiers): m.modifiers.remove(md)
m.parent = rig
mod = m.modifiers.new('Armature', 'ARMATURE'); mod.object = rig
print('4. skinned')

# ---------- 5. save + export
for o in list(bpy.data.objects):
    if o.name not in ('AagarMesh', 'Aagar_Rig') and o.type in ('MESH',): bpy.data.objects.remove(o, do_unlink=True)
bpy.ops.wm.save_as_mainfile(filepath=D + 'Aagar.blend')
bpy.ops.object.select_all(action='DESELECT'); rig.select_set(True); m.select_set(True)
bpy.ops.export_scene.fbx(filepath=FBX, use_selection=True, object_types={'ARMATURE', 'MESH'}, apply_scale_options='FBX_SCALE_ALL',
                         axis_forward='-Z', axis_up='Y', add_leaf_bones=False, bake_anim=False, mesh_smooth_type='FACE',
                         use_armature_deform_only=True, path_mode='STRIP')
print('5. exported', FBX)
