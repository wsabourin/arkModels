# Contact sheet of every action at its middle frame -> <out_png> (manual review aid:
# a broken clip stands out at a glance where numeric gates can miss it).
# blender -b <output/<name>/<name>.blend> --python render_clips.py -- <out_png>
import math
import os
import sys
import tempfile

import bpy
import numpy as np

out_png = os.path.abspath(sys.argv[sys.argv.index("--") + 1])
sc = bpy.context.scene
arm = next(o for o in sc.objects if o.type == "ARMATURE")
sc.render.engine = "BLENDER_WORKBENCH"
sc.display.shading.light = "STUDIO"
sc.display.shading.color_type = "MATERIAL"
W, H = 320, 180
sc.render.resolution_x, sc.render.resolution_y, sc.render.resolution_percentage = W, H, 100
actions = sorted(bpy.data.actions, key=lambda a: a.name)
cols = 6
rows = math.ceil(len(actions) / cols)
sheet = np.zeros((rows * H, cols * W, 4), dtype=np.float32)
sheet[..., 3] = 1
tmp = tempfile.mkdtemp()
for i, a in enumerate(actions):
    arm.animation_data.action = a
    if a.slots:
        arm.animation_data.action_slot = a.slots[0]
    sc.frame_set(int((a.frame_start + a.frame_end) / 2))
    sc.render.filepath = os.path.join(tmp, f"{i}.png")
    bpy.ops.render.render(write_still=True)
    img = bpy.data.images.load(sc.render.filepath)
    px = np.array(img.pixels[:], dtype=np.float32).reshape(H, W, 4)
    bpy.data.images.remove(img)
    r, c = i // cols, i % cols
    sheet[(rows - 1 - r) * H:(rows - r) * H, c * W:(c + 1) * W] = px  # image rows are bottom-up
out = bpy.data.images.new("clips", cols * W, rows * H, alpha=True)
out.pixels.foreach_set(sheet.ravel())
out.filepath_raw, out.file_format = out_png, "PNG"
out.save()
with open(os.path.splitext(out_png)[0] + ".txt", "w") as f:
    for i, a in enumerate(actions):
        f.write(f"row {i // cols + 1} col {i % cols + 1}: {a.name}\n")
print(f"CLIPS {len(actions)} -> {out_png}")
