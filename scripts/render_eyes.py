# Close-up of the creature's eye -> <out_png> (manual review aid: the eye material is built
# from its master's parameters; a skin-coloured or blank eyeball shows at a glance).
# blender -b <output/<name>/<name>.blend> --python render_eyes.py -- <out_png>
import os
import sys

import bpy
from mathutils import Vector

out_png = os.path.abspath(sys.argv[sys.argv.index("--") + 1])
scene = bpy.context.scene
dino = next(o for o in scene.objects if o.type == "MESH" and "ark_region_0_on" in o.keys())
eyes = [i for i, m in enumerate(dino.data.materials)
        if m and ("eye" in m.name.lower() or "eye" in str(m.get("ark_master", "")).lower())]
if not eyes:
    print("EYES none: no eye material on the mesh")
    sys.exit(0)
# fur and feather cards (materials with an opacity mask) can cover the eye (Bison): the
# close-up looks through them; the blend is not saved
for m in dino.data.materials:
    if m and m.node_tree and m.node_tree.nodes.get("Principled BSDF") is not None:
        bsdf = m.node_tree.nodes["Principled BSDF"]
        if bsdf.inputs["Alpha"].is_linked:
            out = next(n for n in m.node_tree.nodes if n.type == "OUTPUT_MATERIAL")
            m.node_tree.links.new(m.node_tree.nodes.new("ShaderNodeBsdfTransparent").outputs[0], out.inputs["Surface"])
ev = dino.evaluated_get(bpy.context.evaluated_depsgraph_get())
me = ev.to_mesh()
pts = [ev.matrix_world @ me.vertices[v].co for p in me.polygons if p.material_index in eyes for v in p.vertices]
ev.to_mesh_clear()
if not pts:
    print("EYES none: eye material on no face")
    sys.exit(0)
# one eye: the eyeball on the +X or -X side with more vertices (eyes are mirrored); the
# camera looks at it from outside, along the line from between the eyes through it
plus = [p for p in pts if p.x > 0]
minus = [p for p in pts if p.x <= 0]
side_pts = plus if len(plus) >= len(minus) else minus
other = minus if side_pts is plus else plus
c = sum(side_pts, Vector()) / len(side_pts)
size = max(0.005, max((p - c).length for p in side_pts))
mid = (c + sum(other, Vector()) / len(other)) / 2 if other else c - Vector((size, 0, 0))
out_dir = (c - mid).normalized() if (c - mid).length > 1e-6 else Vector((1, 0, 0))
cam = bpy.data.objects.new("EyeCam", bpy.data.cameras.new("EyeCam"))
scene.collection.objects.link(cam)
scene.camera = cam
cam.data.lens = 50
dist = size * 12
cam.location = c + out_dir * dist + Vector((0, 0, size * 1.5))
cam.rotation_euler = (c - cam.location).to_track_quat("-Z", "Y").to_euler()
# nothing between the camera and the eye's surroundings (horns, crests, fur) can cover it
cam.data.clip_start = max(0.001, dist - size * 3)
scene.render.resolution_x = scene.render.resolution_y = 400
scene.render.filepath = out_png
bpy.ops.render.render(write_still=True)
print(f"EYES {out_png}")
