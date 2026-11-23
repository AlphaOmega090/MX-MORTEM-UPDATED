# MX Mortem - hand-picked colours per body part (rig weights decide the part) + the face lined up with the ORIGINAL sheet.
# Set NAME then exec. Re-bakes <Name>_BaseColor.png, saves the .blend, re-exports <Name>_Rigged.fbx.
import bpy, json, numpy as np
D = "/Users/adhiparamkusham/MX Mortem/Omega3D/"
RES = "/Users/adhiparamkusham/MX Mortem/Assets/MXMortem/Resources/Omega/"
def hx(h): h = h.lstrip('#'); return np.array([int(h[i:i + 2], 16) / 255 for i in (0, 2, 4)])
# parts: Hips Spine Chest Neck Head Shoulder UpperArm LowerArm Hand UpperLeg LowerLeg Foot Toes ; ':n' = band n along the bone (0 = top)
SPEC = {
 'hush':     {'default': '#2b3550', 'head': '#59627a', 'Neck': '#c9ced8', 'Hand': '#e8e6e0', 'UpperLeg:1': '#9fb0c8', 'UpperLeg:2': '#9fb0c8',
              'LowerLeg': '#9fb0c8', 'Foot': '#2b3550', 'Toes': '#2b3550'},
 'sudden':   {'default': '#d9661e', 'head': '#d9661e', 'Hand': '#eeeae4', 'Foot': '#1e1e22', 'Toes': '#1e1e22', 'Neck': '#ece6dc'},
 'tick':     {'default': '#e6c56e', 'head': '#3b4566', 'Hand': '#f1eee6', 'UpperLeg:2': '#e8d8ac', 'LowerLeg': '#e8d8ac', 'Foot': '#3b4566', 'Toes': '#3b4566', 'Neck': '#efdcb8'},
 'x':        {'default': '#27b2ae', 'head': '#27b2ae', 'Hand': '#222326', 'Neck': '#2a2b2e', 'UpperLeg': '#1e1f22', 'LowerLeg': '#1e1f22', 'Foot': '#1b1b1d', 'Toes': '#e8e8e8'},
 'echo':     {'default': '#a9c0dc', 'head': '#c9a24a', 'Hand': '#f1efe9', 'Foot': '#7f9cc6', 'Toes': '#7f9cc6', 'Neck': '#c9a24a'},
 'exceller': {'default': '#1d1a1c', 'head': '#1d1a1c', 'Hand': '#1d1a1c'},
 'allas':    {'default': '#e9a6bd', 'head': '#f0a9c4', 'Hips': '#f1b9ca', 'LowerArm': '#efe9ee', 'Hand': '#efe9ee', 'UpperLeg': '#ebe6ec',
              'LowerLeg:0': '#ebe6ec', 'LowerLeg:1': '#e7a5bb', 'LowerLeg:2': '#e7a5bb', 'Foot': '#e7a5bb', 'Toes': '#e7a5bb', 'Neck': '#cfe0f0'},
}
S = SPEC[NAME]; Nm = NAME.capitalize()
mesh = bpy.data.objects[NAME + 'Mesh']; me = mesh.data; rig = mesh.parent
nv = len(me.vertices)
p = np.array([v.co for v in me.vertices]); n = np.array([v.normal for v in me.vertices])
gi = {vg.index: vg.name for vg in mesh.vertex_groups}
dom = np.full(nv, -1); best = np.zeros(nv)
for v in me.vertices:
    for g in v.groups:
        if g.weight > best[v.index]: best[v.index] = g.weight; dom[v.index] = g.group
bones = {b.name: (np.array(b.head_local), np.array(b.tail_local)) for b in rig.data.bones}
col = np.tile(hx(S['default']), (nv, 1)); ishead = np.zeros(nv, bool)
for gidx, nm in gi.items():
    m = dom == gidx
    if not m.any(): continue
    base = nm.replace('Left', '').replace('Right', '')
    if base == 'Head': ishead |= m; col[m] = hx(S['head']); continue
    h, t = bones[nm]; ax = t - h; L = max(np.dot(ax, ax), 1e-6)
    band = (np.clip(((p[m] - h) @ ax) / L, 0, 0.999) * 3).astype(int)
    c = np.tile(hx(S.get(base, S['default'])), (m.sum(), 1))
    for b in range(3):
        k = base + ':' + str(b)
        if k in S: c[band == b] = hx(S[k])
    col[m] = c
# ---- a clean cartoon face drawn straight onto the front of the head (u across, v up, both -1..1 over the head)
FACE = {
 'tick':     dict(skin='#f0dcb4', fc=-0.22, r=(0.78, 0.62), eye='#2a2430', ey=-0.12, ex=0.30, es=(0.10, 0.14), hi=True, cheek='#e7a08a', mouth='#7a3b34', my=-0.48, mw=0.22),
 'hush':     dict(skin='#dcd8d2', fc=-0.15, r=(0.62, 0.62), eye='#2a2a33', ey=-0.05, ex=0.26, es=(0.07, 0.09), ring='#3a3a44', mouth='#4a4a55', my=-0.45, mw=0.14),
 'echo':     dict(skin='#c9ccd0', fc=0.0, r=(0.74, 0.74), eye='#1e1e22', ey=0.12, ex=0.28, es=(0.10, 0.16), hi=True, mouth='#1e1e22', my=-0.30, mw=0.42),
 'x':        dict(skin='#c4c7cc', fc=-0.05, r=(0.62, 0.70), eye='#18181b', ey=0.08, ex=0.24, es=(0.08, 0.12), mouth='#18181b', my=-0.32, mw=0.36),
 'sudden':   dict(skin='#ece6dc', fc=-0.30, r=(0.70, 0.58), eye='#1e1e22', ey=-0.18, ex=0.26, es=(0.08, 0.11), hi=True, mouth='#1e1e22', my=-0.55, mw=0.24),
 'exceller': dict(skin=None, fc=0.0, r=(0.7, 0.7), eye='#f08a24', ey=0.05, ex=0.28, es=(0.13, 0.13), pupil='#151214', mouth=None),
 'allas':    dict(skin='#cfe0f0', fc=-0.22, r=(0.72, 0.62), eye='#2c2c48', ey=-0.12, ex=0.30, es=(0.11, 0.16), hi=True, cheek='#f0a0b8', mouth='#a0405a', my=-0.50, mw=0.16),
}
F = FACE[NAME]
if globals().get('NOFACE'): F = dict(skin=None, fc=0, r=(0.1, 0.1), eye=S['head'], ey=5, ex=5, es=(0.01, 0.01))
hp = p[ishead]; cx = np.median(hp[:, 0]); hw = np.percentile(np.abs(hp[:, 0] - cx), 97)
z0, z1 = hp[:, 2].min(), hp[:, 2].max(); zc = (z0 + z1) / 2; hh = (z1 - z0) / 2
u = (p[:, 0] - cx) / hw; v = (p[:, 2] - zc) / hh
front = ishead & (n[:, 1] < -0.10)
def ell(cu, cv, ru, rv): return ((u - cu) / ru) ** 2 + ((v - cv) / rv) ** 2 < 1
facem = front & ell(0, F['fc'], *F['r'])
if F['skin']: col[facem] = hx(F['skin'])
if F.get('cheek'):
    for sx in (-1, 1): col[facem & ell(sx * (F['ex'] + 0.12), F['ey'] - 0.22, 0.12, 0.08)] = hx(F['cheek'])
for sx in (-1, 1):
    eu, ev = sx * F['ex'], F['ey']; ru, rv = F['es']
    if F.get('ring'):
        col[front & ell(eu, ev, ru * 2.0, rv * 1.7) & ~ell(eu, ev, ru * 1.6, rv * 1.35)] = hx(F['ring'])
    col[front & ell(eu, ev, ru, rv)] = hx(F['eye'])
    if F.get('pupil'): col[front & ell(eu, ev, ru * 0.45, rv * 0.6)] = hx(F['pupil'])
    if F.get('hi'): col[front & ell(eu - ru * 0.3, ev + rv * 0.35, ru * 0.33, rv * 0.28)] = hx('#ffffff')
if F.get('mouth'):
    mw = F['mw']; curve = F['my'] + 0.9 * (u ** 2) * (0.35 / max(mw, 0.1))
    col[front & (np.abs(u) < mw) & (np.abs(v - curve) < 0.045)] = hx(F['mouth'])
print(NAME, 'face drawn on', int(facem.sum()), 'verts')
col = col * (0.82 + 0.18 * np.clip(n[:, 2] * 0.5 + 0.5, 0, 1))[:, None]
lin = np.where(col <= 0.04045, col / 12.92, ((col + 0.055) / 1.055) ** 2.4)
ca = me.color_attributes.get('Col') or me.color_attributes.new('Col', 'FLOAT_COLOR', 'POINT')
ca.data.foreach_set('color', np.concatenate([lin, np.ones((nv, 1))], 1).astype(np.float32).ravel()); me.update()
# ---- bake + export (same as repaint_zones)
win = bpy.context.window_manager.windows[0]
area = [x for x in win.screen.areas if x.type == 'VIEW_3D'][0]; region = [x for x in area.regions if x.type == 'WINDOW'][0]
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
objs = [rig, mesh]
for o in bpy.data.objects: o.select_set(False)
for o in objs: o.select_set(True)
with bpy.context.temp_override(window=win, area=area, region=region, active_object=objs[0], object=objs[0], selected_objects=objs):
    bpy.ops.export_scene.fbx(filepath=RES + Nm + '_Rigged.fbx', use_selection=True, object_types={'ARMATURE', 'MESH'}, apply_scale_options='FBX_SCALE_ALL',
                             axis_forward='-Z', axis_up='Y', add_leaf_bones=False, bake_anim=False, mesh_smooth_type='FACE',
                             use_armature_deform_only=True, path_mode='STRIP')
print(NAME, 'zone painted + exported')
