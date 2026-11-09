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
ev = dino.evaluated_get(bpy.context.evaluated_depsgraph_get())
me = ev.to_mesh()
pts = [ev.matrix_world @ me.vertices[v].co for p in me.polygons if p.material_index in eyes for v in p.vertices]
ev.to_mesh_clear()
if not pts:
    print("EYES none: eye material on no face")
    sys.exit(0)
# one eye: the eyeball on the +X or -X side with more vertices (eyes are mirrored)
plus = [p for p in pts if p.x > 0]
minus = [p for p in pts if p.x <= 0]
side_pts = plus if len(plus) >= len(minus) else minus
side = 1 if side_pts is plus else -1
c = sum(side_pts, Vector()) / len(side_pts)
size = max(0.005, max((p - c).length for p in side_pts))
cam = bpy.data.objects.new("EyeCam", bpy.data.cameras.new("EyeCam"))
scene.collection.objects.link(cam)
scene.camera = cam
cam.data.lens = 50
cam.location = c + Vector((side * size * 12, 0, size * 1.5))
cam.rotation_euler = (c - cam.location).to_track_quat("-Z", "Y").to_euler()
cam.data.clip_start = size * 0.1
scene.render.resolution_x = scene.render.resolution_y = 400
scene.render.filepath = out_png
bpy.ops.render.render(write_still=True)
print(f"EYES {out_png}")
