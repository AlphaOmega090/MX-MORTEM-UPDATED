# MX Mortem - smooth skin weights: Blender's automatic (heat) weighting on a simplified copy, transferred back to the full mesh.
# Set NAME (lowercase, e.g. "tick") then exec. Saves <Name>.blend and re-exports Resources/Omega/<Name>_Rigged.fbx.
import bpy, time
D = "/Users/adhiparamkusham/MX Mortem/Omega3D/"
RES = "/Users/adhiparamkusham/MX Mortem/Assets/MXMortem/Resources/Omega/"
Nm = BLEND if 'BLEND' in globals() else NAME.capitalize()
bpy.ops.wm.open_mainfile(filepath=D + Nm + '.blend') if False else None
rig = [o for o in bpy.data.objects if o.type == 'ARMATURE'][0]
meshes = [o for o in bpy.data.objects if o.type == 'MESH']
body = max(meshes, key=lambda o: len(o.data.vertices))
win = bpy.context.window_manager.windows[0]
area = [a for a in win.screen.areas if a.type == 'VIEW_3D'][0]; region = [r for r in area.regions if r.type == 'WINDOW'][0]
def ctx(active, sel):
    return bpy.context.temp_override(window=win, area=area, region=region, active_object=active, object=active, selected_objects=sel, selected_editable_objects=sel)
t0 = time.time()
# keep the Head group as it was (the TV screen / face pieces rely on it) for meshes that have a separate Screen
keep_head = any(o.name == 'Screen' for o in bpy.data.objects)
# 1. a simplified proxy of the body, in the same place
proxy = body.copy(); proxy.data = body.data.copy(); proxy.name = 'wproxy'
bpy.context.scene.collection.objects.link(proxy)
for m in list(proxy.modifiers): proxy.modifiers.remove(m)
for vg in list(proxy.vertex_groups): proxy.vertex_groups.remove(vg)
proxy.parent = None; proxy.matrix_world = body.matrix_world.copy()
dec = proxy.modifiers.new('dec', 'DECIMATE'); dec.ratio = min(1.0, 7000.0 / max(1, len(body.data.vertices)))
with ctx(proxy, [proxy]):
    bpy.ops.object.modifier_apply(modifier='dec')
rem = proxy.modifiers.new('fix', 'WELD'); rem.merge_threshold = 0.002
with ctx(proxy, [proxy]):
    bpy.ops.object.modifier_apply(modifier='fix')
# 2. heat weighting on the proxy (pose must be rest)
rig.data.pose_position = 'REST'
for o in bpy.data.objects: o.select_set(False)
proxy.select_set(True); rig.select_set(True); bpy.context.view_layer.objects.active = rig
with ctx(rig, [proxy, rig]):
    bpy.ops.object.parent_set(type='ARMATURE_AUTO')
ok = len(proxy.vertex_groups) > 0 and sum(1 for v in proxy.data.vertices if len(v.groups) == 0) < len(proxy.data.vertices) * 0.2
print(Nm, 'proxy verts', len(proxy.data.vertices), 'heat ok', ok, round(time.time() - t0, 1), 's')
if ok:
    headw = {}
    if keep_head and 'Head' in body.vertex_groups:
        hg = body.vertex_groups['Head'].index
        for v in body.data.vertices:
            for g in v.groups:
                if g.group == hg and g.weight > 0.5: headw[v.index] = g.weight
    # 3. transfer to the full body
    for vg in list(body.vertex_groups): body.vertex_groups.remove(vg)
    for m in list(body.modifiers): body.modifiers.remove(m)
    for g in proxy.vertex_groups: body.vertex_groups.new(name=g.name)
    dt = body.modifiers.new('wt', 'DATA_TRANSFER')
    dt.object = proxy; dt.use_vert_data = True; dt.data_types_verts = {'VGROUP_WEIGHTS'}
    dt.vert_mapping = 'POLYINTERP_NEAREST'; dt.layers_vgroup_select_src = 'ALL'; dt.layers_vgroup_select_dst = 'NAME'
    with ctx(body, [body]):
        bpy.ops.object.modifier_apply(modifier='wt')
    if headw:
        hg = body.vertex_groups['Head'] if 'Head' in body.vertex_groups else body.vertex_groups.new(name='Head')
        idx = list(headw.keys())
        for g in list(body.vertex_groups):
            if g.name != 'Head': g.remove(idx)
        hg.add(idx, 1.0, 'REPLACE')
    with ctx(body, [body]):
        bpy.ops.object.vertex_group_limit_total(group_select_mode='ALL', limit=4)
        bpy.ops.object.vertex_group_normalize_all(group_select_mode='ALL', lock_active=False)
    am = body.modifiers.new('Armature', 'ARMATURE'); am.object = rig
    body.parent = rig; body.matrix_parent_inverse = rig.matrix_world.inverted()
bpy.data.objects.remove(proxy, do_unlink=True)
rig.data.pose_position = 'POSE'
if ok:
    bpy.ops.wm.save_as_mainfile(filepath=D + Nm + '.blend')
    objs = [o for o in bpy.data.objects if o.type in ('ARMATURE', 'MESH')]
    for o in bpy.data.objects: o.select_set(False)
    for o in objs: o.select_set(True)
    with ctx(rig, objs):
        bpy.ops.export_scene.fbx(filepath=RES + Nm + '_Rigged.fbx', use_selection=True, object_types={'ARMATURE', 'MESH'}, apply_scale_options='FBX_SCALE_ALL',
                                 axis_forward='-Z', axis_up='Y', add_leaf_bones=False, bake_anim=False, mesh_smooth_type='FACE',
                                 use_armature_deform_only=True, path_mode='STRIP')
    print(Nm, 'reweighted + exported', round(time.time() - t0, 1), 's')
else:
    print(Nm, 'heat weighting failed - kept the old weights')
