# Gate for the hemisphere-wrapped eye: the eyeball's visible surface must be covered by the
# painted eye texture, not by the flat sclera or the body texture around it. Renders the eye
# close-up (camera like render_eyes.py) twice: once with every non-eye material as black
# emission (eye silhouette mask; occluded eyeball is excluded), once with the real materials.
# Reports the fraction of the visible eyeball that is grey (low chroma = sclera or body
# scales, not the painted eye). Exit 1 if that fraction exceeds the limit. Measured on the
# Raptor: window mapping 0.32, hemisphere wrap 0.02.
# blender -b -noaudio <output/<name>/<name>.blend> --python check_eye_wrap.py -- [--limit 0.15]
import os
import sys

import bpy
import numpy as np
from mathutils import Vector

args = sys.argv[sys.argv.index("--") + 1:] if "--" in sys.argv else []
limit = float(args[args.index("--limit") + 1]) if "--limit" in args else 0.15
out_png = os.path.join(os.path.expanduser(os.environ.get("TMPDIR", "/tmp")), "check_eye_wrap.png")

scene = bpy.context.scene
dino = next(o for o in scene.objects if o.type == "MESH" and "ark_region_0_on" in o.keys())
eyes = [m for m in dino.data.materials if m and "eye" in m.name.lower()]
if not eyes:
    sys.exit("EYE-WRAP FAIL: no eye material on the mesh")
eye_set = set(eyes)

# camera like render_eyes.py: from between the eyes outward through one, near clip at the eye
ev = dino.evaluated_get(bpy.context.evaluated_depsgraph_get())
me = ev.to_mesh()
eye_idx = {i for i, m in enumerate(dino.data.materials) if m in eye_set}
pts = [ev.matrix_world @ me.vertices[v].co for p in me.polygons if p.material_index in eye_idx for v in p.vertices]
ev.to_mesh_clear()
if not pts:
    sys.exit("EYE-WRAP FAIL: eye material on no face")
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
cam.data.clip_start = max(0.001, dist - size * 3)
scene.render.resolution_x = scene.render.resolution_y = 400


def render_probe(mask_mode):
    """Render twice-used setup: in mask_mode the eye slots are white emission and every
    other slot black (visible eyeball = white; occluded eyeball excluded); otherwise the
    real materials. Feather/fur slots (linked Alpha, like render_eyes.py) become
    transparent either way so they cannot cover the eyeball."""
    slots = list(dino.material_slots)
    keep = [s.material for s in slots]
    mats = {}
    for role in ("eye", "other", "clear"):
        mat = bpy.data.materials.new("eyewrap_probe_" + role)
        mat.use_nodes = True
        nt = mat.node_tree
        nt.nodes.clear()
        out = nt.nodes.new("ShaderNodeOutputMaterial")
        if role == "clear":
            nt.nodes.new("ShaderNodeBsdfTransparent")
            nt.links.new(nt.nodes[-1].outputs[0], out.inputs["Surface"])
        else:
            em = nt.nodes.new("ShaderNodeEmission")
            em.inputs["Color"].default_value = (1, 1, 1, 1) if role == "eye" else (0, 0, 0, 1)
            nt.links.new(em.outputs[0], out.inputs["Surface"])
        mats[role] = mat

    def role_of(m):
        if m in eye_set:
            return "eye"
        bsdf = m.node_tree.nodes.get("Principled BSDF") if m and m.use_nodes and m.node_tree else None
        if bsdf is not None and bsdf.inputs["Alpha"].is_linked:
            return "clear"
        return "other"
    for s in slots:
        role = role_of(s.material)
        if role == "clear":
            s.material = mats["clear"]
        elif mask_mode:
            s.material = mats[role]
    scene.render.filepath = out_png
    bpy.ops.render.render(write_still=True)
    px = np.empty(400 * 400 * 4, dtype=np.float32)
    img = bpy.data.images.load(out_png, check_existing=False)
    img.pixels.foreach_get(px)
    bpy.data.images.remove(img)
    for s, m in zip(slots, keep):
        s.material = m
    for mat in mats.values():
        bpy.data.materials.remove(mat)
    return px.reshape(-1, 400, 400, 4)


mask = render_probe(True)[0][:, :, 0] > 0.5   # visible eyeball surface
if mask.sum() < 400:
    sys.exit("EYE-WRAP FAIL: eyeball barely visible to the eye camera")
rgb = np.moveaxis(render_probe(False)[0][:, :, :3], 2, 0)   # 3 x H x W
rgb = np.clip(rgb, 0.0, 1.0)
chroma = rgb.max(axis=0) - rgb.min(axis=0)
value = rgb.mean(axis=0)
# grey = low chroma, mid value, and neutral-to-cool: the sclera and the body scales around
# the painted eye. The painted eye's dark limbus ring is warm (red above blue) and its
# highlights are bright, so neither counts
grey = (chroma < 0.15) & (value > 0.08) & (value < 0.85) & (rgb[2] >= rgb[0] - 0.02)
frac = float(grey[mask].mean())
print(f"EYE-WRAP {out_png} eyeball_px {int(mask.sum())} grey_fraction {frac:.3f} limit {limit}")
if frac > limit:
    sys.exit(f"EYE-WRAP FAIL: {frac:.0%} of the visible eyeball is grey (painted eye does not wrap it)")
print("EYE-WRAP PASS")
