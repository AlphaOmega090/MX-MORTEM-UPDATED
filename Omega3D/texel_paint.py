# MX Mortem - sharp per-texel paint from a turnaround sheet (replaces the blotchy per-vertex paint).
# Bakes each texel's 3D position + normal, then projects the front / side / back views onto every texel.
import bpy, numpy as np
HT = 2.15

def bake_maps(obj, res):
    me = obj.data
    imgs = {}
    for name in ('pos', 'nrm'):
        im = bpy.data.images.get('_tp_' + name)
        if im: bpy.data.images.remove(im)
        im = bpy.data.images.new('_tp_' + name, res, res, alpha=True, float_buffer=True)
        im.colorspace_settings.name = 'Non-Color'
        im.pixels.foreach_set(np.zeros(res * res * 4, np.float32))
        imgs[name] = im
    mat = bpy.data.materials.new('_tp_bake'); mat.use_nodes = True
    nt = mat.node_tree; nt.nodes.clear()
    geo = nt.nodes.new('ShaderNodeNewGeometry')
    em = nt.nodes.new('ShaderNodeEmission'); out = nt.nodes.new('ShaderNodeOutputMaterial')
    nt.links.new(em.outputs[0], out.inputs[0])
    tn = nt.nodes.new('ShaderNodeTexImage'); nt.nodes.active = tn
    old = list(me.materials)
    me.materials.clear(); me.materials.append(mat)
    scn = bpy.context.scene; scn.render.engine = 'CYCLES'; scn.cycles.samples = 1
    scn.render.bake.margin = 0; scn.render.bake.use_clear = False
    bpy.ops.object.select_all(action='DESELECT'); obj.select_set(True); bpy.context.view_layer.objects.active = obj
    for name, sock in (('pos', 'Position'), ('nrm', 'Normal')):
        for l in list(em.inputs[0].links): nt.links.remove(l)
        mp = nt.nodes.new('ShaderNodeVectorMath'); mp.operation = 'MULTIPLY_ADD'
        mp.inputs[1].default_value = (0.25, 0.25, 0.25) if name == 'pos' else (0.5, 0.5, 0.5)
        mp.inputs[2].default_value = (0.5, 0.5, 0.25) if name == 'pos' else (0.5, 0.5, 0.5)
        nt.links.new(geo.outputs[sock], mp.inputs[0]); nt.links.new(mp.outputs[0], em.inputs[0])
        tn.image = imgs[name]
        bpy.ops.object.bake(type='EMIT')
    me.materials.clear()
    for m in old: me.materials.append(m)
    bpy.data.materials.remove(mat)
    P = np.array(imgs['pos'].pixels[:], np.float32).reshape(res, res, 4)
    N = np.array(imgs['nrm'].pixels[:], np.float32).reshape(res, res, 4)
    valid = P[..., 3] > 0.5
    pos = np.stack([(P[..., 0] - 0.5) * 4, (P[..., 1] - 0.5) * 4, (P[..., 2] - 0.25) * 4], -1)
    nrm = N[..., :3] * 2 - 1
    return valid, pos, nrm

def load(path):
    im = bpy.data.images.load(path, check_existing=True)
    W, H = im.size
    return np.array(im.pixels[:], np.float32).reshape(H, W, 4)[::-1, :, :3], W, H

def paint(obj, C, res=2048):
    """C: sheet, filled, top_row, sz, sx, front_c, back_c, side_win(r)->(a,b), mask_thr, warm, arm_x, back_arm_c, back_arm_k"""
    me = obj.data
    sp, W, H = load(C['sheet'])
    px, _, _ = load(C['filled'])
    bg = np.median(np.concatenate([sp[:, :6], sp[:, -6:]], 1), 1)[:, None, :]
    mask = np.abs(sp - bg).sum(2) > C['mask_thr']
    if C.get('warm'): mask |= (sp[:, :, 0] - sp[:, :, 2]) > 0.055
    for r0, r1 in C.get('mask_cut', []): mask[r0:r1, :] = False
    dg = bpy.context.evaluated_depsgraph_get(); ev = obj.evaluated_get(dg); em_ = ev.to_mesh()
    co = np.array([v.co for v in em_.vertices]); ev.to_mesh_clear()
    TOP, SZ, SX = C['top_row'], C['sz'], C['sx']
    rows_v = np.clip(TOP + (HT - co[:, 2]) * SZ, 0, H - 1)
    # side view: per image row, fit the mesh's depth range to the drawing's width
    rr = rows_v.astype(int); out = {}
    for r in range(int(TOP), min(H, int(TOP + HT * SZ))):
        k = np.abs(rr - r) <= 2
        if k.sum() < 5: continue
        m0, m1 = co[k, 1].min(), co[k, 1].max()
        a, b = C['side_win'](r)
        xs = np.where(mask[r, a:b])[0]
        if len(xs) > 2 and m1 - m0 > 0.03: out[r] = (a + xs.min(), a + xs.max(), m0, m1)
    ks = np.array(sorted(out)); A = np.array([out[k] for k in ks], float)
    def sm(x): return np.array([np.median(x[max(0, i - 6):i + 7]) for i in range(len(x))])
    sc = sm((A[:, 1] - A[:, 0]) / (A[:, 3] - A[:, 2])); ic = sm((A[:, 0] + A[:, 1]) / 2); mc = sm((A[:, 2] + A[:, 3]) / 2)
    valid, pos, nrm = bake_maps(obj, res)
    p = pos[valid]; n = nrm[valid]
    n /= np.maximum(np.linalg.norm(n, axis=1, keepdims=True), 1e-6)
    rows = np.clip(TOP + (HT - p[:, 2]) * SZ, 0, H - 1)
    def sample(u, r):
        u = np.clip(u, 0, W - 1.001); r = np.clip(r, 0, H - 1.001)
        u0 = u.astype(int); r0 = r.astype(int); fu = (u - u0)[:, None]; fr = (r - r0)[:, None]
        return px[r0, u0] * (1 - fu) * (1 - fr) + px[r0, u0 + 1] * fu * (1 - fr) + px[r0 + 1, u0] * (1 - fu) * fr + px[r0 + 1, u0 + 1] * fu * fr
    us = np.interp(rows, ks, ic) + (p[:, 1] - np.interp(rows, ks, mc)) * np.interp(rows, ks, sc)
    Cs = sample(us, rows)
    Cf = sample(C['front_c'] + p[:, 0] * SX, rows)
    if C.get('arm_x'):
        arm = np.abs(p[:, 0]) > C['arm_x']
        ub = np.where(arm, C['back_arm_c'] - p[:, 0] * SX * C['back_arm_k'], C['back_c'] - p[:, 0] * SX)
    else: ub = C['back_c'] - p[:, 0] * SX
    Cb = sample(ub, rows)
    pw = 6
    wf = np.maximum(-n[:, 1], 0) ** pw + 0.02; wb = np.maximum(n[:, 1], 0) ** pw; ws = np.abs(n[:, 0]) ** pw * 0.8
    col = (Cf * wf[:, None] + Cb * wb[:, None] + Cs * ws[:, None]) / (wf + wb + ws)[:, None]
    img = np.zeros((res, res, 3), np.float32); img[valid] = col
    # grow the colours past the island edges so no seams show (simple dilation)
    filled = valid.copy()
    for _ in range(10):
        if filled.all(): break
        acc = np.zeros_like(img); cnt = np.zeros((res, res), np.float32)
        for dy, dx in ((1, 0), (-1, 0), (0, 1), (0, -1)):
            sh = np.roll(np.roll(img, dy, 0), dx, 1); sf = np.roll(np.roll(filled, dy, 0), dx, 1)
            acc += sh * sf[..., None]; cnt += sf
        new = (~filled) & (cnt > 0)
        img[new] = acc[new] / cnt[new][:, None]; filled |= new
    return img   # sRGB values, row 0 = bottom (Blender order)

def save(img, path):
    res = img.shape[0]
    im = bpy.data.images.new('_tp_out', res, res, alpha=True)
    im.pixels.foreach_set(np.concatenate([img, np.ones((res, res, 1), np.float32)], 2).ravel())
    im.filepath_raw = path; im.file_format = 'PNG'; im.save()
    bpy.data.images.remove(im)
