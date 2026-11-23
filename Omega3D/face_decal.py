# MX Mortem - put the real face from the design sheet onto the head, per texel (sharp), over the existing BaseColor.
# Set NAME (blend already open). Humanoids: front view -> front of the head. Pup: side view -> both sides of the head.
import bpy, json, numpy as np
D = "/Users/adhiparamkusham/MX Mortem/Omega3D/"
RES = "/Users/adhiparamkusham/MX Mortem/Assets/MXMortem/Resources/Omega/"
g = dict(globals()); g['__name__'] = 'tp'; exec(open(D + 'texel_paint.py').read(), g)
Nm = NAME.capitalize(); P = json.load(open(D + 'mx_batch.json'))[NAME]
mesh = bpy.data.objects[NAME + 'Mesh']; me = mesh.data
win = bpy.context.window_manager.windows[0]
area = [x for x in win.screen.areas if x.type == 'VIEW_3D'][0]; region = [x for x in area.regions if x.type == 'WINDOW'][0]
RESN = 2048
with bpy.context.temp_override(window=win, area=area, region=region, active_object=mesh, object=mesh, selected_objects=[mesh]):
    valid, pos, nrm = g['bake_maps'](mesh, RESN)
base = bpy.data.images.load(RES + Nm + '_BaseColor.png', check_existing=False)
img = np.array(base.pixels[:], np.float32).reshape(RESN, RESN, 4)
sh, W, H = g['load'](D + NAME + '_sheet.png')
bg = np.median(np.r_[sh[2:12, 2:12].reshape(-1, 3), sh[2:12, -12:-2].reshape(-1, 3)], 0)
p = np.array([v.co for v in me.vertices]); zmax = p[:, 2].max(); zmin = p[:, 2].min()
sc = (P['bot'] - P['top']) / (zmax - zmin)
def bilin(u, r):
    u = np.clip(u, 0, W - 1.001); r = np.clip(r, 0, H - 1.001); u0 = u.astype(int); r0 = r.astype(int)
    fu = (u - u0)[:, None]; fr = (r - r0)[:, None]
    return sh[r0, u0] * (1 - fu) * (1 - fr) + sh[r0, u0 + 1] * fu * (1 - fr) + sh[r0 + 1, u0] * (1 - fu) * fr + sh[r0 + 1, u0 + 1] * fu * fr
if NAME == 'pup':
    # head = front 40% along -X, upper half; side view columns run head(left) -> tail(right)
    x0, x1 = p[:, 0].min(), p[:, 0].max()
    sel = valid & (pos[..., 0] < x0 + 0.42 * (x1 - x0)) & (pos[..., 2] > zmin + 0.45 * (zmax - zmin)) & (np.abs(nrm[..., 1]) > 0.25)
    q = pos[sel]; a, b = P['side_box']
    u = a + (q[:, 0] - x0) / (x1 - x0) * (b - a); r = P['top'] + (zmax - q[:, 2]) * sc
    w = np.clip((np.abs(nrm[sel][:, 1]) - 0.25) / 0.3, 0, 1)
else:
    gi = {vg.index: vg.name for vg in mesh.vertex_groups}; hid = [k for k, v in gi.items() if v == 'Head'][0]
    hv = np.array([any(gg.group == hid and gg.weight > 0.5 for gg in v.groups) for v in me.vertices])
    hp = p[hv]; hz0, hz1 = hp[:, 2].min(), hp[:, 2].max(); hx0, hx1 = np.percentile(hp[:, 0], [0.5, 99.5]); hyc = np.median(hp[:, 1])
    r0 = P['top']; r1 = int(P['top'] + (zmax - hz0) * sc)
    a, b = P['box_front']; reg = sh[r0:r1, a:b]; fg = np.linalg.norm(reg - bg, axis=2) > 0.10
    cols = np.where(fg.mean(0) > 0.04)[0]; cc = P['front_c'] - a
    runs = np.split(cols, np.where(np.diff(cols) > 3)[0] + 1)
    run = min(runs, key=lambda rr: 0 if rr[0] <= cc <= rr[-1] else min(abs(rr[0] - cc), abs(rr[-1] - cc)))
    c0, c1 = a + run[0], a + run[-1]
    # rows: first foreground row of that column run
    rows = np.where(fg[:, run[0]:run[-1] + 1].mean(1) > 0.03)[0]; r0 = r0 + rows[0]
    sel = valid & (pos[..., 2] > hz0) & (pos[..., 0] > hx0 - 0.02) & (pos[..., 0] < hx1 + 0.02) & (pos[..., 1] < hyc + 0.05) & (nrm[..., 1] < -0.05)
    q = pos[sel]
    u = c0 + (q[:, 0] - hx0) / (hx1 - hx0) * (c1 - c0); r = r0 + (hz1 - q[:, 2]) / (hz1 - hz0) * (r1 - r0)
    w = np.clip((-nrm[sel][:, 1] - 0.05) / 0.35, 0, 1)
    print(NAME, 'sheet head cols', c0, c1, 'rows', r0, r1)
smp = bilin(u, r)
w = w * (np.linalg.norm(smp - bg, axis=1) > 0.10)
cur = img[sel][:, :3]
img_sel = cur * (1 - w[:, None]) + smp * w[:, None]
tmp = img[..., :3].copy(); tmp[sel] = img_sel; img[..., :3] = tmp
base.pixels.foreach_set(img.ravel()); base.filepath_raw = RES + Nm + '_BaseColor.png'; base.file_format = 'PNG'; base.save()
# show it on the model in Blender too
mat = me.materials[0]
for nd in mat.node_tree.nodes:
    if nd.type == 'TEX_IMAGE': nd.image = base
print(NAME, 'face decal texels', int(sel.sum()))
