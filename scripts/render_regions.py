# Region verification renders: for each defined colour region, that region red
# and every other region albino, from a front three-quarter view, the same
# convention as the ark.wiki.gg <Dino>_PaintRegion<N>_ASA images.
# blender -b <output/<name>/<name>.blend> --python render_regions.py -- <out_dir> [frame] [--colors]
#   --colors : also render the blend's current (default) colours as colors.png
import math
import os
import sys

import bpy
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from ark_rig import find_head  # noqa: E402
from mathutils import Vector

args = sys.argv[sys.argv.index("--") + 1:]
out_dir = os.path.abspath(args[0])
frame = int(args[1]) if len(args) > 1 and not args[1].startswith("--") else 0
os.makedirs(out_dir, exist_ok=True)

RED = (1.0, 0.0, 0.0)
ALBINO = (0.9, 0.8, 0.6)  # game colour table ID 36 "Dino Albino"

scene = bpy.context.scene
dino = next(o for o in scene.objects if "ark_dino" in o)
arm = dino.find_armature()
scene.frame_set(frame)

# frame the evaluated (posed) mesh
deps = bpy.context.evaluated_depsgraph_get()
ev = dino.evaluated_get(deps)
pts = [ev.matrix_world @ v.co for v in ev.to_mesh().vertices]
ev.to_mesh_clear()
lo = Vector((min(p.x for p in pts), min(p.y for p in pts), min(p.z for p in pts)))
hi = Vector((max(p.x for p in pts), max(p.y for p in pts), max(p.z for p in pts)))
center = (lo + hi) / 2
size = (hi - lo).length

# forward = from the root towards the head bone
head = find_head(arm)
fwd = (arm.matrix_world @ head.head - arm.matrix_world @ arm.pose.bones[0].head) if head else Vector((1, 0, 0))
fwd.z = 0
fwd.normalize()
side = Vector((-fwd.y, fwd.x, 0))
view_dir = (fwd * math.cos(math.radians(40)) + side * math.sin(math.radians(40))).normalized()

cam_data = bpy.data.cameras.new("RegionCam")
cam_data.lens = 50
cam = bpy.data.objects.new("RegionCam", cam_data)
scene.collection.objects.link(cam)
cam.location = center + view_dir * size * 1.6 + Vector((0, 0, size * 0.25))
cam.rotation_euler = (center - cam.location).to_track_quat("-Z", "Y").to_euler()
scene.camera = cam

if not any(o.type == "LIGHT" for o in scene.objects):  # blends from build_blend carry the calibrated rig
    sun_data = bpy.data.lights.new("RegionSun", "SUN")
    sun_data.energy = 1.5  # with world 0.12: matches the wiki renders at the game-given Dodo feather Brightness Factor
    sun = bpy.data.objects.new("RegionSun", sun_data)
    scene.collection.objects.link(sun)
    sun.rotation_euler = (center - (cam.location + Vector((0, 0, size)))).to_track_quat("-Z", "Y").to_euler()
    world = bpy.data.worlds.new("RegionWorld")
    world.use_nodes = True
    world.node_tree.nodes["Background"].inputs[0].default_value = (0.12, 0.12, 0.12, 1)
    world.node_tree.nodes["Background"].inputs[1].default_value = 1.0
    scene.world = world

scene.render.engine = "BLENDER_EEVEE"
scene.render.resolution_x, scene.render.resolution_y = 960, 540
scene.render.film_transparent = False
scene.view_settings.view_transform = "Standard"

defined = [i for i in range(6) if dino[f"ark_region_{i}_on"] > 0]
saved = {k: dino[k] for k in dino.keys() if k.startswith("ark_region_")}


def render(path):
    scene.render.filepath = path
    bpy.ops.render.render(write_still=True)
    print(f"RENDER {path}")


if "--colors" in args:
    render(os.path.join(out_dir, "colors.png"))

for target in defined:
    for i in range(6):
        dino[f"ark_region_{i}_on"] = 1.0 if i in defined else 0.0
        dino[f"ark_region_{i}_color"] = RED if i == target else ALBINO
    dino.update_tag()
    render(os.path.join(out_dir, f"region{target}.png"))

for k, v in saved.items():
    dino[k] = v
