# MX Mortem - batch build: Hunyuan3D mesh + turnaround sheet -> painted (flat cel colours), auto-rigged, Unity-ready MX.
# Set NAME, P (params from mx_batch.json) and RIG (True for humanoids) before exec-ing this file.
import bpy, json, numpy as np
from mathutils import Vector, Matrix
D = "/Users/adhiparamkusham/MX Mortem/Omega3D/"
RES = "/Users/adhiparamkusham/MX Mortem/Assets/MXMortem/Resources/Omega/"
HT = 2.15
g = dict(globals()); g['__name__'] = 'tp'
exec(open(D + 'texel_paint.py').read(), g)

def ctx():
    win = bpy.context.window_manager.windows[0]
    area = [a for a in win.screen.areas if a.type == 'VIEW_3D'][0]
    return win, area, [r for r in area.regions if r.type == 'WINDOW'][0]

def log(*a): print(NAME, *a)

# ---------------------------------------------------------------- 0. import + normalise (feet at 0, height HT, torso at x=0)
for o in list(bpy.data.objects): bpy.data.objects.remove(o, do_unlink=True)
bpy.ops.import_scene.gltf(filepath=D + 'mx_' + NAME + '.glb')
mesh = [o for o in bpy.context.scene.objects if o.type == 'MESH'][0]
mesh.name = NAME + 'Mesh'
for o in list(bpy.context.scene.objects):
    if o.type != 'MESH': bpy.data.objects.remove(o, do_unlink=True)
mw = mesh.matrix_world.copy(); mesh.parent = None
me = mesh.data; me.transform(mw); mesh.matrix_world = Matrix.Identity(4)
# drop loose flat bits on the floor (drawn ground shadows) and tiny floating crumbs
win, area, region = ctx()
bpy.ops.object.select_all(action='DESELECT'); mesh.select_set(True); bpy.context.view_layer.objects.active = mesh
with bpy.context.temp_override(window=win, area=area, region=region, active_object=mesh, object=mesh, selected_objects=[mesh]):
    bpy.ops.object.mode_set(mode='EDIT'); bpy.ops.mesh.select_all(action='SELECT')
    bpy.ops.mesh.separate(type='LOOSE'); bpy.ops.object.mode_set(mode='OBJECT')
parts = [o for o in bpy.context.scene.objects if o.type == 'MESH']
allz = np.concatenate([np.array([v.co.z for v in o.data.vertices]) for o in parts])
z0, z1 = allz.min(), allz.max(); Ht = z1 - z0
keep = []
for o in parts:
    z = np.array([v.co.z for v in o.data.vertices])
    if len(z) < 60 or ((z.max() - z.min()) < 0.05 * Ht and z.max() < z0 + 0.08 * Ht): bpy.data.objects.remove(o, do_unlink=True)
    else: keep.append(o)
keep.sort(key=lambda o: -len(o.data.vertices)); mesh = keep[0]
if len(keep) > 1:
    with bpy.context.temp_override(window=win, area=area, region=region, active_object=mesh, object=mesh, selected_objects=keep):
        bpy.ops.object.join()
mesh.name = NAME + 'Mesh'; me = mesh.data
log('parts', len(parts), 'kept', len(keep))
# a floor sheet fused to the feet: low vertices not under the body's lower band (2 cm grid footprint)
import bmesh
cz = np.array([v.co for v in me.vertices]); zb = cz[:, 2].min(); Hz = cz[:, 2].max() - zb
band = cz[(cz[:, 2] > zb + 0.05 * Hz) & (cz[:, 2] < zb + 0.25 * Hz)]
G = 0.02; o = cz[:, :2].min(0)
gi = ((band[:, :2] - o) / G).astype(int); nx, ny = ((cz[:, :2].max(0) - o) / G).astype(int) + 3
occ = np.zeros((nx, ny), bool); occ[gi[:, 0], gi[:, 1]] = True
for _ in range(3):
    o2 = occ.copy(); o2[1:] |= occ[:-1]; o2[:-1] |= occ[1:]; o2[:, 1:] |= occ[:, :-1]; o2[:, :-1] |= occ[:, 1:]; occ = o2
vi = ((cz[:, :2] - o) / G).astype(int)
bad = (cz[:, 2] < zb + 0.05 * Hz) & ~occ[vi[:, 0], vi[:, 1]]
if bad.sum() > 50:
    bm = bmesh.new(); bm.from_mesh(me); bm.verts.ensure_lookup_table()
    bmesh.ops.delete(bm, geom=[bm.verts[i] for i in np.where(bad)[0]], context='VERTS')
    bm.to_mesh(me); bm.free(); me.update()
    log('floor removed', int(bad.sum()))
co = np.array([v.co for v in me.vertices])
co[:, 2] -= co[:, 2].min(); co *= HT / co[:, 2].max()
tor = co[(co[:, 2] > 0.4 * HT) & (co[:, 2] < 0.6 * HT)]
co[:, 0] -= np.median(tor[:, 0]); co[:, 1] -= np.median(tor[:, 1])
me.vertices.foreach_set('co', co.astype(np.float32).ravel()); me.update()
for p in me.polygons: p.use_smooth = True
log('verts', len(co))

# ---------------------------------------------------------------- 1. UVs
win, area, region = ctx()
bpy.ops.object.select_all(action='DESELECT'); mesh.select_set(True); bpy.context.view_layer.objects.active = mesh
while me.uv_layers: me.uv_layers.remove(me.uv_layers[0])
me.uv_layers.new(name='UVMap')
with bpy.context.temp_override(window=win, area=area, region=region, active_object=mesh, object=mesh, selected_objects=[mesh]):
    bpy.ops.object.mode_set(mode='EDIT'); bpy.ops.mesh.select_all(action='SELECT')
    bpy.ops.uv.smart_project(angle_limit=1.15, island_margin=0.004)
    bpy.ops.object.mode_set(mode='OBJECT')

# ---------------------------------------------------------------- 2. paint: front view for front-facing texels, back view for the rest,
# from a de-inked sheet, then snapped to the sheet's own palette so it reads as flat cel colour (not grainy)
px, W, H = g['load'](D + NAME + '_sheet_clean.png')
p = np.array([v.co for v in me.vertices]); n = np.array([v.normal for v in me.vertices])
n /= np.maximum(np.linalg.norm(n, axis=1, keepdims=True), 1e-6)
top, bot = P['top'], P['bot']
S = (bot - top) / HT                                   # sheet pixels per metre
rows = top + (HT - p[:, 2]) * S
def sample(u, r):
    u = np.clip(u, 0, W - 1.001); r = np.clip(r, 0, H - 1.001)
    u0 = u.astype(int); r0 = r.astype(int); fu = (u - u0)[:, None]; fr = (r - r0)[:, None]
    return px[r0, u0] * (1 - fu) * (1 - fr) + px[r0, u0 + 1] * fu * (1 - fr) + px[r0 + 1, u0] * (1 - fu) * fr + px[r0 + 1, u0 + 1] * fu * fr
if P.get('side_box'):
    sx0, sx1 = P['side_box']
    Ls = (p[:, 0] - p[:, 0].min()) / (p[:, 0].max() - p[:, 0].min())
    Cs = sample(sx0 + Ls * (sx1 - sx0), rows)
    Cf = sample(P['front_c'] - p[:, 1] * S, rows)
    Cb = sample(P['back_c'] + p[:, 1] * S, rows)
    wf = np.maximum(-n[:, 0], 0) ** 4; wb = np.maximum(n[:, 0], 0) ** 4; ws = np.abs(n[:, 1]) ** 2 + 0.05
    col = (Cf * wf[:, None] * 0.6 + Cb * wb[:, None] * 0.6 + Cs * ws[:, None]) / (0.6 * wf + 0.6 * wb + ws)[:, None]
else:
    Cf = sample(P['front_c'] + p[:, 0] * S, rows)
    Cb = sample(P['back_c'] - p[:, 0] * S, rows)
    arm = np.abs(p[:, 0]) * S > (P['box_back'][1] - P['box_back'][0]) * 0.5
    t = np.clip((n[:, 1] + 0.2) / 0.4, 0, 1)
    t = np.where(arm, 0, t)
    col = Cf * (1 - t[:, None]) + Cb * t[:, None]
# palette from the T-pose figure (k-means), snap each vertex, then smooth the colour regions over the mesh
fx0, fx1 = P.get('side_box') or P['box_front']
fig = px[top:bot, fx0:fx1].reshape(-1, 3)
fig = fig[np.random.default_rng(1).choice(len(fig), min(60000, len(fig)), replace=False)]
K = 16; cen = fig[np.random.default_rng(2).choice(len(fig), K, replace=False)]
for _ in range(20):
    lab = ((fig[:, None, :] - cen[None]) ** 2).sum(2).argmin(1)
    cen = np.array([fig[lab == k].mean(0) if (lab == k).any() else cen[k] for k in range(K)])
lab = ((col[:, None, :] - cen[None]) ** 2).sum(2).argmin(1)
if P.get('recolor'):
    def rc(c):
        r, g_, b_ = c; L = c.mean(); sat = c.max() - c.min()
        if r > 0.45 and r > g_ + 0.2 and r > b_ + 0.2: return np.array([0.25, 0.95, 1.0])    # sensor -> cyan
        if L > 0.85: return np.array([0.82, 0.66, 0.22])                                     # highlights/trim -> gold
        if L > 0.40: return np.array([0.40, 0.22, 0.55])                                     # shell -> MX purple
        if L > 0.22: return np.array([0.10, 0.55, 0.55])                                     # band -> teal
        return np.array([0.10, 0.07, 0.14])
    cen = np.array([rc(c) for c in cen])
ed = np.array([e.vertices[:] for e in me.edges])
for _ in range(4):
    cnt = np.zeros((len(p), K), np.float32)
    np.add.at(cnt, (ed[:, 0], lab[ed[:, 1]]), 1); np.add.at(cnt, (ed[:, 1], lab[ed[:, 0]]), 1)
    cnt[np.arange(len(p)), lab] += 1.5
    lab = cnt.argmax(1)
vcol = cen[lab] * (0.85 + 0.15 * np.clip(n[:, 2] * 0.5 + 0.5, 0, 1))[:, None]
lin = np.where(vcol <= 0.04045, vcol / 12.92, ((vcol + 0.055) / 1.055) ** 2.4)
ca = me.color_attributes.get('Col') or me.color_attributes.new('Col', 'FLOAT_COLOR', 'POINT')
ca.data.foreach_set('color', np.concatenate([lin, np.ones((len(lin), 1))], 1).astype(np.float32).ravel())
me.update()
TEX = NAME.capitalize() + '_BaseColor.png'
im = bpy.data.images.new(NAME + '_BaseColor', 2048, 2048)
mat = bpy.data.materials.new(NAME + '_Body'); mat.use_nodes = True
nt = mat.node_tree; nt.nodes.clear()
vc = nt.nodes.new('ShaderNodeVertexColor'); vc.layer_name = 'Col'
em = nt.nodes.new('ShaderNodeEmission'); outn = nt.nodes.new('ShaderNodeOutputMaterial')
nt.links.new(vc.outputs[0], em.inputs[0]); nt.links.new(em.outputs[0], outn.inputs[0])
tn = nt.nodes.new('ShaderNodeTexImage'); tn.image = im; nt.nodes.active = tn
me.materials.clear(); me.materials.append(mat)
scn = bpy.context.scene; scn.render.engine = 'CYCLES'; scn.cycles.samples = 2; scn.render.bake.margin = 8
bpy.ops.object.select_all(action='DESELECT'); mesh.select_set(True); bpy.context.view_layer.objects.active = mesh
with bpy.context.temp_override(window=win, area=area, region=region, active_object=mesh, object=mesh, selected_objects=[mesh]):
    bpy.ops.object.bake(type='EMIT')
im.filepath_raw = RES + TEX; im.file_format = 'PNG'; im.save()
nt.nodes.clear()
tn = nt.nodes.new('ShaderNodeTexImage'); tn.image = im
bs = nt.nodes.new('ShaderNodeBsdfPrincipled'); outn = nt.nodes.new('ShaderNodeOutputMaterial')
nt.links.new(tn.outputs[0], bs.inputs['Base Color']); nt.links.new(bs.outputs[0], outn.inputs[0])
log('painted')

# ---------------------------------------------------------------- 3. auto skeleton from the mesh (T-pose humanoids)
objs = [mesh]
if RIG:
    co = np.array([v.co for v in me.vertices])
    ax = np.abs(co[:, 0]); xmax = np.percentile(ax, 99.7)
    arm_z = float(np.median(co[ax > 0.7 * xmax, 2]))
    sl = co[(co[:, 2] > arm_z - 0.3) & (co[:, 2] < arm_z - 0.12) & (ax < 0.4 * xmax)]
    w_t = float(np.percentile(np.abs(sl[:, 0]), 90)) if len(sl) > 20 else 0.14
    w_t = min(max(w_t, 0.08), 0.22)
    sh = w_t * 0.85; L = xmax - sh
    hips = arm_z * 0.6; neck = arm_z + 0.04; hb = neck + 0.07
    yy = lambda z: float(np.median(co[(np.abs(co[:, 2] - z) < 0.03) & (ax < 0.15), 1])) if ((np.abs(co[:, 2] - z) < 0.03) & (ax < 0.15)).any() else 0.0
    sp = [Vector((0, yy(z), z)) for z in (hips, hips + 0.3 * (neck - hips), hips + 0.65 * (neck - hips), neck, hb, HT)]
    B = {'Hips': (sp[0], sp[1]), 'Spine': (sp[1], sp[2]), 'Chest': (sp[2], sp[3]), 'Neck': (sp[3], sp[4]), 'Head': (sp[4], sp[5])}
    for side, sd in ((1, 'Left'), (-1, 'Right')):
        def ap(x):
            k = (np.abs(co[:, 0] - side * x) < 0.02) & (np.abs(co[:, 2] - arm_z) < 0.15)
            c = co[k].mean(0) if k.sum() > 3 else np.array([side * x, 0, arm_z])
            return Vector((side * x, c[1], c[2]))
        j = [ap(sh), ap(sh + 0.45 * L), ap(sh + 0.8 * L), ap(xmax)]
        B[sd + 'Shoulder'] = (Vector((side * 0.04, sp[3].y, arm_z)), j[0])
        B[sd + 'UpperArm'] = (j[0], j[1]); B[sd + 'LowerArm'] = (j[1], j[2]); B[sd + 'Hand'] = (j[2], j[3])
        lk = (co[:, 2] < 0.35 * HT) & (co[:, 2] > 0.1 * HT) & (co[:, 0] * side > 0.02)
        lx = float(np.median(co[lk, 0])) if lk.any() else side * 0.12
        ly = float(np.median(co[lk, 1])) if lk.any() else 0.0
        hip = Vector((lx, ly, hips)); knee = Vector((lx, ly, hips * 0.52)); ank = Vector((lx, ly, 0.08))
        fk = (co[:, 2] < 0.08) & (co[:, 0] * side > 0.0)
        toe_y = float(co[fk, 1].min()) if fk.any() else ly - 0.15
        foot = Vector((lx, ly + (toe_y - ly) * 0.55, 0.06)); toes = Vector((lx, toe_y + 0.02, 0.03))
        B[sd + 'UpperLeg'] = (hip, knee); B[sd + 'LowerLeg'] = (knee, ank); B[sd + 'Foot'] = (ank, foot); B[sd + 'Toes'] = (foot, toes)
    arm_d = bpy.data.armatures.new(NAME + '_Rig'); rig = bpy.data.objects.new(NAME.capitalize() + '_Rig', arm_d)
    bpy.context.scene.collection.objects.link(rig)
    bpy.ops.object.select_all(action='DESELECT'); rig.select_set(True); bpy.context.view_layer.objects.active = rig
    with bpy.context.temp_override(window=win, area=area, region=region, active_object=rig, object=rig, selected_objects=[rig]):
        bpy.ops.object.mode_set(mode='EDIT')
        PAR = {'Spine': 'Hips', 'Chest': 'Spine', 'Neck': 'Chest', 'Head': 'Neck'}
        for sd in ('Left', 'Right'):
            PAR.update({sd + 'Shoulder': 'Chest', sd + 'UpperArm': sd + 'Shoulder', sd + 'LowerArm': sd + 'UpperArm', sd + 'Hand': sd + 'LowerArm',
                        sd + 'UpperLeg': 'Hips', sd + 'LowerLeg': sd + 'UpperLeg', sd + 'Foot': sd + 'LowerLeg', sd + 'Toes': sd + 'Foot'})
        eb = {}
        for nme, (h, t_) in B.items():
            b = arm_d.edit_bones.new(nme); b.head = h; b.tail = t_ if (t_ - h).length > 0.01 else h + Vector((0, 0, 0.05)); eb[nme] = b
        for nme, pn in PAR.items(): eb[nme].parent = eb[pn]
        bpy.ops.object.mode_set(mode='OBJECT')
    # weights: two nearest bones, head block rigid, no cross-body bleeding
    names = list(B)
    segs = np.array([[tuple(B[nn][0]), tuple(B[nn][1])] for nn in names], float)
    Pv = co[:, None, :]; A = segs[None, :, 0, :]; Bv = segs[None, :, 1, :]
    AB = Bv - A; tt = np.clip(((Pv - A) * AB).sum(2) / np.maximum((AB * AB).sum(2), 1e-6), 0, 1)
    d = np.linalg.norm(Pv - (A + AB * tt[:, :, None]), axis=2)
    sidev = np.array([1 if nn.startswith('Left') else (-1 if nn.startswith('Right') else 0) for nn in names])
    bad = ((co[:, 0:1] < -0.04) & (sidev[None, :] == 1)) | ((co[:, 0:1] > 0.04) & (sidev[None, :] == -1))
    d = np.where(bad, 9.0, d)
    head_zone = (co[:, 2] > hb) & (np.abs(co[:, 0]) < max(0.3, w_t))
    order = np.argsort(d, 1)[:, :2]
    w = np.exp(-np.take_along_axis(d, order, 1) / 0.035); w /= w.sum(1, keepdims=True)
    vg = {nn: mesh.vertex_groups.new(name=nn) for nn in names}
    for i in range(len(co)):
        if head_zone[i]: vg['Head'].add([i], 1.0, 'REPLACE'); continue
        for jj in range(2):
            if w[i, jj] > 0.02: vg[names[order[i, jj]]].add([i], float(w[i, jj]), 'REPLACE')
    mesh.parent = rig
    mod = mesh.modifiers.new('Armature', 'ARMATURE'); mod.object = rig
    objs = [rig, mesh]
    log('rigged arm_z', round(arm_z, 2), 'shoulder', round(sh, 2), 'xmax', round(xmax, 2))

# ---------------------------------------------------------------- 4. save + export
bpy.ops.wm.save_as_mainfile(filepath=D + NAME.capitalize() + '.blend')
for o in bpy.data.objects: o.select_set(False)
for o in objs: o.select_set(True)
with bpy.context.temp_override(window=win, area=area, region=region, active_object=objs[0], object=objs[0], selected_objects=objs):
    bpy.ops.export_scene.fbx(filepath=RES + NAME.capitalize() + '_Rigged.fbx', use_selection=True,
                             object_types={'ARMATURE', 'MESH'}, apply_scale_options='FBX_SCALE_ALL',
                             axis_forward='-Z', axis_up='Y', add_leaf_bones=False, bake_anim=False, mesh_smooth_type='FACE',
                             use_armature_deform_only=True, path_mode='STRIP')
log('exported')
