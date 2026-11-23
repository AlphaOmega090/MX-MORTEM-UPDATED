# MX Mortem - repaint Aagar / Kabob per texel (sharp), give Aagar a working jaw, re-export.
import bpy, numpy as np, math
from mathutils import Vector, Matrix
D = "/Users/adhiparamkusham/MX Mortem/Omega3D/"
RES = "/Users/adhiparamkusham/MX Mortem/Assets/MXMortem/Resources/Omega/"
exec(open(D + 'texel_paint.py').read(), globals())

def pose_arms(rig, dirs):
    bpy.ops.object.select_all(action='DESELECT'); rig.select_set(True); bpy.context.view_layer.objects.active = rig
    bpy.ops.object.mode_set(mode='POSE')
    for side, sx in (('Left', 1), ('Right', -1)):
        for n in ('UpperArm', 'LowerArm', 'Hand'):
            d = Vector(dirs[n]); d.x *= sx
            pb = rig.pose.bones[side + n]; bpy.context.view_layer.update()
            q = (pb.tail - pb.head).normalized().rotation_difference(d.normalized())
            M = pb.matrix.copy(); loc = M.to_translation()
            pb.matrix = Matrix.Translation(loc) @ q.to_matrix().to_4x4() @ Matrix.Translation(-loc) @ M
            bpy.context.view_layer.update()
    bpy.ops.object.mode_set(mode='OBJECT')

def reset_pose(rig):
    for pb in rig.pose.bones:
        pb.matrix_basis = Matrix.Identity(4)
    bpy.context.view_layer.update()

def export(rig, mesh, name):
    bpy.ops.wm.save_as_mainfile(filepath=D + name + '.blend')
    bpy.ops.object.select_all(action='DESELECT'); rig.select_set(True); mesh.select_set(True)
    bpy.context.view_layer.objects.active = rig
    bpy.ops.export_scene.fbx(filepath=RES + name + '_Rigged.fbx', use_selection=True, object_types={'ARMATURE', 'MESH'}, apply_scale_options='FBX_SCALE_ALL',
                             axis_forward='-Z', axis_up='Y', add_leaf_bones=False, bake_anim=False, mesh_smooth_type='FACE',
                             use_armature_deform_only=True, path_mode='STRIP')

def add_jaw(rig, mesh, hinge, tip, zlo, zhi, yfront, yhinge, xmax):
    bpy.ops.object.select_all(action='DESELECT'); rig.select_set(True); bpy.context.view_layer.objects.active = rig
    bpy.ops.object.mode_set(mode='EDIT')
    eb = rig.data.edit_bones
    j = eb.get('Jaw') or eb.new('Jaw')
    j.head = hinge; j.tail = tip; j.parent = eb['Head']; j.use_deform = True
    bpy.ops.object.mode_set(mode='OBJECT')
    vg = mesh.vertex_groups.get('Jaw') or mesh.vertex_groups.new(name='Jaw')
    hv = mesh.vertex_groups['Head']
    n = 0
    for v in mesh.data.vertices:
        c = v.co
        if zlo < c.z < zhi and c.y < yhinge and abs(c.x) < xmax:
            w = min(1.0, max(0.0, (yhinge - c.y) / (yhinge - yfront)))          # fades in toward the front
            w *= min(1.0, max(0.0, (zhi - c.z) / 0.012))                          # crisp at the lip line
            if w > 0.02:
                vg.add([v.index], w, 'REPLACE'); hv.add([v.index], 1.0 - w, 'REPLACE'); n += 1
    return n

which = WHICH
if which == 'aagar':
    pass
    rig = bpy.data.objects['Aagar_Rig']; mesh = bpy.data.objects['AagarMesh']
    pose_arms(rig, {'UpperArm': (0.22, -0.05, -0.08), 'LowerArm': (0.18, -0.16, -0.08), 'Hand': (0.12, -0.17, -0.05)})
    C = dict(sheet=D + 'aagar_sheet.png', filled=D + 'aagar_sheet_filled.png', top_row=25.0, sz=448.8, sx=484.7,
             front_c=371.5, back_c=1235.0, side_win=lambda r: (725, 905 if 470 < r < 650 else 935), mask_thr=0.27, mask_cut=[(300, 325)])
    img = paint(mesh, C); reset_pose(rig)
    save(img, RES + 'Aagar_BaseColor.png')
    n = add_jaw(rig, mesh, hinge=(0, -0.12, 1.835), tip=(0, -0.33, 1.79), zlo=1.735, zhi=1.835, yfront=-0.24, yhinge=-0.13, xmax=0.2)
    print('jaw verts', n)
    export(rig, mesh, 'Aagar')
else:
    pass
    rig = bpy.data.objects['Kabob_Rig']; mesh = bpy.data.objects['KabobMesh']
    pose_arms(rig, {'UpperArm': (0.17, -0.05, -0.05), 'LowerArm': (0.15, -0.14, -0.04), 'Hand': (0.15, -0.14, -0.04)})
    C = dict(sheet=D + 'kabob_sheet.png', filled=D + 'kabob_sheet_filled.png', top_row=6.0, sz=(1003 - 6) / 2.15, sx=472.5,
             front_c=364.5, back_c=1264.0, arm_x=0.26, back_arm_c=1239.0, back_arm_k=0.82, side_win=lambda r: (722, 919), mask_thr=0.16, warm=True)
    img = paint(mesh, C); reset_pose(rig)
    save(img, RES + 'Kabob_BaseColor.png')
    export(rig, mesh, 'Kabob')
print('done', which)
