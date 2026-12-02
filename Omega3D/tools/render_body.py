# Import the exported body back (round-trip scale check) and render it from the angles the
# game camera will see: straight down, front, three-quarter, and with the knees bent.
import bpy, sys, os, math
from mathutils import Vector, Matrix

out = sys.argv[sys.argv.index("--") + 1]
TEC = "/Users/adhiparamkusham/MX Mortem/Assets/MXMortem/Resources/Technician/"
bpy.ops.wm.read_factory_settings(use_empty=True)
bpy.ops.import_scene.fbx(filepath=TEC + "Technician_Body.fbx", global_scale=100.0)
arm = [o for o in bpy.data.objects if o.type == 'ARMATURE'][0]
mesh = [o for o in bpy.data.objects if o.type == 'MESH'][0]
co = [mesh.matrix_world @ v.co for v in mesh.data.vertices]
mn = Vector((min(p[i] for p in co) for i in range(3)))
mx = Vector((max(p[i] for p in co) for i in range(3)))
print("ROUNDTRIP body bbox", tuple(round(v, 3) for v in mn), tuple(round(v, 3) for v in mx),
      "height %.3f" % (mx.z - mn.z), "scale", tuple(round(v, 4) for v in mesh.scale))
print("ROUNDTRIP bones", len(arm.data.bones), "groups", len(mesh.vertex_groups))

sc = bpy.context.scene
sc.render.engine = 'BLENDER_WORKBENCH'
sc.render.resolution_x = 720
sc.render.resolution_y = 900
sc.display.shading.light = 'STUDIO'
sc.display.shading.color_type = 'TEXTURE'
sc.display.shading.show_cavity = True
sc.render.film_transparent = False
world_col = (0.05, 0.05, 0.06, 1)
bpy.data.worlds.new("W") if not bpy.data.worlds else None
sc.world = bpy.data.worlds[0] if bpy.data.worlds else None


def shot(name, loc, rot, ortho):
    bpy.ops.object.camera_add(location=loc, rotation=rot)
    cam = bpy.context.object
    cam.data.type = 'ORTHO'
    cam.data.ortho_scale = ortho
    sc.camera = cam
    sc.render.filepath = os.path.join(out, "body_" + name + ".png")
    bpy.ops.render.render(write_still=True)
    bpy.data.objects.remove(cam, do_unlink=True)
    print("SHOT", name)


shot("front", (0, -4, 0.95), (math.radians(90), 0, 0), 2.0)
shot("threeq", (2.6, -2.6, 1.6), (math.radians(75), 0, math.radians(45)), 2.0)
shot("down", (0, -0.02, 2.2), (0, 0, 0), 1.3)
shot("down_low", (0, -0.35, 1.62), (math.radians(55), 0, 0), 1.2)

# bend test: thigh forward, knee back, and the other leg straight
bpy.context.view_layer.objects.active = arm
bpy.ops.object.mode_set(mode='POSE')
for b in arm.pose.bones:
    b.rotation_mode = 'XYZ'
arm.pose.bones["Thigh_R"].rotation_euler.x = math.radians(-55)
arm.pose.bones["Shin_R"].rotation_euler.x = math.radians(80)
arm.pose.bones["Foot_R"].rotation_euler.x = math.radians(-25)
arm.pose.bones["Thigh_L"].rotation_euler.x = math.radians(20)
arm.pose.bones["Shin_L"].rotation_euler.x = math.radians(-15)
bpy.ops.object.mode_set(mode='OBJECT')
bpy.context.view_layer.update()
shot("bend", (2.2, -3.4, 0.9), (math.radians(90), 0, math.radians(33)), 2.0)
shot("bend_side", (4, 0, 0.9), (math.radians(90), 0, math.radians(90)), 2.0)
print("RENDER DONE")
