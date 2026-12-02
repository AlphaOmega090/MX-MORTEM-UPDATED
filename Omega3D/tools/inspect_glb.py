# Inspect the Session G source models (bounds, objects, materials, textures) before rigging.
import bpy, sys, os

def clear():
    bpy.ops.wm.read_factory_settings(use_empty=True)

def report(path):
    clear()
    bpy.ops.import_scene.gltf(filepath=path)
    print("==== " + os.path.basename(path))
    for o in bpy.data.objects:
        print("OBJ", o.name, o.type, "parent=", o.parent.name if o.parent else "-")
        if o.type == 'MESH':
            bb = [o.matrix_world @ v.co for v in o.data.vertices]
            mn = [min(p[i] for p in bb) for i in range(3)]
            mx = [max(p[i] for p in bb) for i in range(3)]
            print("   verts", len(o.data.vertices), "tris", len(o.data.loop_triangles), "dims", tuple(round(mx[i] - mn[i], 3) for i in range(3)))
            print("   min", tuple(round(v, 3) for v in mn), "max", tuple(round(v, 3) for v in mx))
            print("   mats", [m.name if m else None for m in o.data.materials])
            print("   uvs", [l.name for l in o.data.uv_layers], "vgroups", len(o.vertex_groups))
    for m in bpy.data.materials:
        print("MAT", m.name, "nodes=", [n.type for n in m.node_tree.nodes] if m.use_nodes else None)
    for i in bpy.data.images:
        print("IMG", i.name, i.size[:], "src", i.source, "packed", i.packed_file is not None, "path", i.filepath)
    for a in bpy.data.armatures:
        print("ARM", a.name, len(a.bones))

for p in sys.argv[sys.argv.index("--") + 1:]:
    report(p)
