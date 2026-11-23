# MX Mortem - turn multi-material downloaded props into one mesh + one baked colour texture (Resources/Props/<kind>.fbx + <kind>_tex.png)
import bpy
OUT = "/Users/adhiparamkusham/MX Mortem/Assets/MXMortem/Resources/Props/"
def CTX(objs, active):
    w = bpy.context.window_manager.windows[0]
    area = next((a for a in w.screen.areas if a.type == 'VIEW_3D'), w.screen.areas[0])
    return bpy.context.temp_override(window=w, screen=w.screen, area=area, scene=bpy.data.scenes[0], view_layer=bpy.data.scenes[0].view_layers[0],
                                     active_object=active, object=active, selected_objects=objs, selected_editable_objects=objs)
def bake_prop(kind, src_names, res=1024):
    scn = bpy.data.scenes[0]; vl = scn.view_layers[0]
    srcs = [bpy.data.objects[n] for n in src_names]
    for c in bpy.data.collections: c.hide_viewport = False; c.hide_render = False
    for o in srcs: o.hide_set(False); o.hide_viewport = False; o.hide_render = False
    # low copy: duplicate + join + fresh UVs
    dups = []
    for o in srcs:
        d = o.copy(); d.data = o.data.copy(); scn.collection.objects.link(d); dups.append(d)
    with CTX(dups, dups[0]): bpy.ops.object.join()
    low = dups[0]; low.name = kind + '_low'
    with CTX([low], low): bpy.ops.object.transform_apply(location=False, rotation=True, scale=True)
    me = low.data
    while me.uv_layers: me.uv_layers.remove(me.uv_layers[0])
    me.uv_layers.new(name='UVMap')
    for o in bpy.data.objects: o.select_set(o == low)
    vl.objects.active = low
    with CTX([low], low): bpy.ops.object.mode_set(mode='EDIT')
    w = bpy.context.window_manager.windows[0]
    area = next((a for a in w.screen.areas if a.type == 'VIEW_3D'), w.screen.areas[0])
    with bpy.context.temp_override(window=w, screen=w.screen, area=area, scene=scn, view_layer=vl, active_object=low, object=low, edit_object=low):
        bpy.ops.mesh.select_all(action='SELECT')
        bpy.ops.uv.smart_project(angle_limit=1.15, island_margin=0.006)
    with CTX([low], low): bpy.ops.object.mode_set(mode='OBJECT')
    img = bpy.data.images.new(kind + '_tex', res, res)
    mat = bpy.data.materials.new(kind + '_bake'); mat.use_nodes = True
    tn = mat.node_tree.nodes.new('ShaderNodeTexImage'); tn.image = img; mat.node_tree.nodes.active = tn
    me.materials.clear(); me.materials.append(mat)
    scn.render.engine = 'CYCLES'; scn.cycles.samples = 4
    b = scn.render.bake; b.use_selected_to_active = True; b.cage_extrusion = 0.02; b.margin = 8
    b.use_pass_direct = False; b.use_pass_indirect = False; b.use_pass_color = True
    with CTX(srcs + [low], low): bpy.ops.object.bake(type='DIFFUSE')
    b.use_selected_to_active = False
    img.filepath_raw = OUT + kind + '_tex.png'; img.file_format = 'PNG'; img.save()
    # centre on the floor, export
    import mathutils
    bb = [mathutils.Vector(c) for c in low.bound_box]
    cx = sum(v.x for v in bb) / 8; cy = sum(v.y for v in bb) / 8; mz = min(v.z for v in bb)
    for v in me.vertices: v.co -= mathutils.Vector((cx, cy, mz))
    low.location = (0, 0, 0)
    with CTX([low], low):
        bpy.ops.export_scene.fbx(filepath=OUT + kind + '.fbx', use_selection=True, object_types={'MESH'}, apply_scale_options='FBX_SCALE_ALL',
                                 axis_forward='-Z', axis_up='Y', mesh_smooth_type='FACE', path_mode='STRIP')
    print('baked', kind, len(me.polygons))
    return low
