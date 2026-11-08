# headless sanity check: blender -b --python verify_glb.py -- <glb> [blend_out]
import sys

import bpy

args = sys.argv[sys.argv.index("--") + 1:]
glb = args[0]
blend_out = args[1] if len(args) > 1 else None

bpy.ops.wm.read_factory_settings(use_empty=True)
bpy.ops.import_scene.gltf(filepath=glb)

# a registered addon in this build injects stray objects; keep only the armature and its children
arm = next((o for o in bpy.data.objects if o.type == 'ARMATURE'), None)
keep = {arm} | set(arm.children_recursive) if arm else set()
for o in [x for x in bpy.data.objects if x not in keep]:
    bpy.data.objects.remove(o, do_unlink=True)

for o in bpy.data.objects:
    if o.type == 'MESH':
        print(f"MESH {o.name}: verts={len(o.data.vertices)} polys={len(o.data.polygons)} "
              f"mats={[m.name for m in o.data.materials]} uv={[u.name for u in o.data.uv_layers]}")
        vs = [o.matrix_world @ v.co for v in o.data.vertices]
        print("BBOX min=(%.2f,%.2f,%.2f) max=(%.2f,%.2f,%.2f)" % (
            min(v.x for v in vs), min(v.y for v in vs), min(v.z for v in vs),
            max(v.x for v in vs), max(v.y for v in vs), max(v.z for v in vs)))
        weighted = sum(1 for v in o.data.vertices if len(v.groups) > 0)
        print(f"VERGROUPS {len(o.vertex_groups)} weighted_verts={weighted}")
        total_w = [sum(g.weight for g in v.groups) for v in o.data.vertices if v.groups]
        if total_w:
            print(f"WEIGHT_SUMS min={min(total_w):.3f} max={max(total_w):.3f}")
    elif o.type == 'ARMATURE':
        bones = o.data.bones
        roots = [b for b in bones if b.parent is None]
        print(f"ARMATURE {o.name}: bones={len(bones)} roots={[b.name for b in roots]} "
              f"sample={[b.name for b in list(bones)[:5]]}")

if blend_out:
    bpy.ops.wm.save_as_mainfile(filepath=blend_out)
    print(f"saved {blend_out}")
