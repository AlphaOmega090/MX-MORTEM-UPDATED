# MX Mortem - clean "toy" repaint of a sheet-built MX: one flat colour per body part (from the rig's own weights),
# taken as the most common sheet colour on that part. Only the face keeps projected detail.
# Run after auto_mx.py: set NAME, then exec. Re-bakes <Name>_BaseColor.png, re-saves the .blend and re-exports the FBX.
import bpy, numpy as np
D = "/Users/adhiparamkusham/MX Mortem/Omega3D/"
RES = "/Users/adhiparamkusham/MX Mortem/Assets/MXMortem/Resources/Omega/"
Nm = NAME.capitalize()
bpy.ops.wm.open_mainfile(filepath=D + Nm + '.blend') if False else None
mesh = bpy.data.objects[NAME + 'Mesh']; me = mesh.data
rig = mesh.parent if (mesh.parent and mesh.parent.type == 'ARMATURE') else None
nv = len(me.vertices)
p = np.array([v.co for v in me.vertices]); n = np.array([v.normal for v in me.vertices])
HT = p[:, 2].max() - p[:, 2].min(); z0 = p[:, 2].min(); zn = (p[:, 2] - z0) / HT
ca = me.color_attributes['Col']; lin = np.zeros(nv * 4, np.float32); ca.data.foreach_get('color', lin)
lin = lin.reshape(-1, 4)[:, :3]
srgb = np.where(lin <= 0.0031308, lin * 12.92, 1.055 * np.power(np.maximum(lin, 0), 1 / 2.4) - 0.055)
# undo the old soft shading, then cluster into a small palette
srgb = srgb / (0.85 + 0.15 * np.clip(n[:, 2] * 0.5 + 0.5, 0, 1))[:, None]
K = 10; rng = np.random.default_rng(3)
cen = srgb[rng.choice(nv, K, replace=False)]
smp = srgb[rng.choice(nv, min(40000, nv), replace=False)]
for _ in range(25):
    l = ((smp[:, None] - cen[None]) ** 2).sum(2).argmin(1)
    cen = np.array([smp[l == k].mean(0) if (l == k).any() else cen[k] for k in range(K)])
lab = ((srgb[:, None] - cen[None]) ** 2).sum(2).argmin(1)
ed = np.array([e.vertices[:] for e in me.edges])
def smooth(lab, it, keep=1.5):
    for _ in range(it):
        cnt = np.zeros((nv, K), np.float32)
        np.add.at(cnt, (ed[:, 0], lab[ed[:, 1]]), 1); np.add.at(cnt, (ed[:, 1], lab[ed[:, 0]]), 1)
        cnt[np.arange(nv), lab] += keep
        lab = cnt.argmax(1)
    return lab
# ---- segments: dominant bone x band along that bone (rigged) or spatial blobs (static models)
seg = np.zeros(nv, int); face = np.zeros(nv, bool)
if rig is not None:
    gi = {vg.index: vg.name for vg in mesh.vertex_groups}
    dom = np.full(nv, -1); best = np.zeros(nv)
    for v in me.vertices:
        for g in v.groups:
            if g.weight > best[v.index]: best[v.index] = g.weight; dom[v.index] = g.group
    bones = {b.name: (np.array(b.head_local), np.array(b.tail_local)) for b in rig.data.bones}
    names = sorted(set(gi[d] for d in dom if d >= 0))
    base = sorted(set(nm.replace('Left', '').replace('Right', '') for nm in names))   # left and right share colours
    for nm in names:
        bi = base.index(nm.replace('Left', '').replace('Right', ''))
        m = np.array([d >= 0 and gi[d] == nm for d in dom])
        h, t = bones.get(nm, (None, None))
        nb = 1 if nm in ('Neck', 'Head') else (2 if ('Hand' in nm or 'Foot' in nm or 'Toes' in nm) else 3)
        if h is not None and nb > 1:
            ax = t - h; L = max(np.dot(ax, ax), 1e-6)
            tt = np.clip(((p[m] - h) @ ax) / L, 0, 0.999)
            seg[m] = bi * 10 + (tt * nb).astype(int)
        else:
            seg[m] = bi * 10
        if nm == 'Head':
            hz = p[m, 2]; lo, hi = np.percentile(hz, 8), np.percentile(hz, 80)
            face[m] = (n[m, 1] < -0.25) & (hz > lo) & (hz < hi)
else:
    # static: cluster on position (height weighted) into blobs
    q = np.c_[p[:, 0], p[:, 1], p[:, 2] * 1.5]
    C = q[rng.choice(nv, 28, replace=False)]
    for _ in range(15):
        a = ((q[:, None] - C[None]) ** 2).sum(2).argmin(1)
        C = np.array([q[a == k].mean(0) if (a == k).any() else C[k] for k in range(len(C))])
    seg = a * 10 + (n[:, 1] > 0).astype(int)   # front and back of each blob can differ
    face[:] = False
# ---- flat colour per segment = most common palette colour on it (bands smaller than 2% of a part merge into the part)
out = lab.copy()
for s in np.unique(seg):
    m = (seg == s) & ~face
    if m.sum() == 0: continue
    out[m] = np.bincount(lab[m], minlength=K).argmax()
# the face keeps the drawing's detail, cleaned of speckle
fl = smooth(lab, 6)
out[face] = fl[face]
out = smooth(out, 2, keep=3.0)
col = cen[out] * (0.82 + 0.18 * np.clip(n[:, 2] * 0.5 + 0.5, 0, 1))[:, None]
lin2 = np.where(col <= 0.04045, col / 12.92, ((col + 0.055) / 1.055) ** 2.4)
ca.data.foreach_set('color', np.concatenate([lin2, np.ones((nv, 1))], 1).astype(np.float32).ravel()); me.update()
# ---- re-bake to the texture
win = bpy.context.window_manager.windows[0]
area = [a for a in win.screen.areas if a.type == 'VIEW_3D'][0]; region = [r for r in area.regions if r.type == 'WINDOW'][0]
mat = me.materials[0]; nt = mat.node_tree; nt.nodes.clear()
im = bpy.data.images.get(NAME + '_BaseColor') or bpy.data.images.new(NAME + '_BaseColor', 2048, 2048)
vc = nt.nodes.new('ShaderNodeVertexColor'); vc.layer_name = 'Col'
em = nt.nodes.new('ShaderNodeEmission'); on = nt.nodes.new('ShaderNodeOutputMaterial')
nt.links.new(vc.outputs[0], em.inputs[0]); nt.links.new(em.outputs[0], on.inputs[0])
tn = nt.nodes.new('ShaderNodeTexImage'); tn.image = im; nt.nodes.active = tn
scn = bpy.context.scene; scn.render.engine = 'CYCLES'; scn.cycles.samples = 2; scn.render.bake.margin = 8
for o in bpy.data.objects: o.select_set(False)
mesh.select_set(True); bpy.context.view_layer.objects.active = mesh
with bpy.context.temp_override(window=win, area=area, region=region, active_object=mesh, object=mesh, selected_objects=[mesh]):
    bpy.ops.object.bake(type='EMIT')
im.filepath_raw = RES + Nm + '_BaseColor.png'; im.file_format = 'PNG'; im.save()
nt.nodes.clear()
tn = nt.nodes.new('ShaderNodeTexImage'); tn.image = im
bs = nt.nodes.new('ShaderNodeBsdfPrincipled'); on = nt.nodes.new('ShaderNodeOutputMaterial')
nt.links.new(tn.outputs[0], bs.inputs['Base Color']); nt.links.new(bs.outputs[0], on.inputs[0])
bpy.ops.wm.save_as_mainfile(filepath=D + Nm + '.blend')
objs = [o for o in (rig, mesh) if o is not None]
for o in bpy.data.objects: o.select_set(False)
for o in objs: o.select_set(True)
with bpy.context.temp_override(window=win, area=area, region=region, active_object=objs[0], object=objs[0], selected_objects=objs):
    bpy.ops.export_scene.fbx(filepath=RES + Nm + '_Rigged.fbx', use_selection=True,
                             object_types={'ARMATURE', 'MESH'}, apply_scale_options='FBX_SCALE_ALL',
                             axis_forward='-Z', axis_up='Y', add_leaf_bones=False, bake_anim=False, mesh_smooth_type='FACE',
                             use_armature_deform_only=True, path_mode='STRIP')
print(NAME, 'repainted', len(np.unique(seg)), 'parts, face verts', int(face.sum()))
