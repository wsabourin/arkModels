# render a pose from an animation-only GLB on the textured base rig
# blender -b --python preview_anim.py -- <blend> <anim_glb> <out_png> <frame>
#
# Blender 4.4+/5.x layered actions bind their fcurves to a slot identified by the
# importing object's name. Rebinding the slot identifier to the base armature is
# what makes the curves evaluate on it; without that the assignment is inert.
import math
import sys

import bpy
import mathutils

BASE_ARMATURE = "Raptor_new.ao"

args = sys.argv[sys.argv.index("--") + 1:]
blend, anim_glb, out_png, frame = args[0], args[1], args[2], int(args[3])

bpy.ops.wm.open_mainfile(filepath=blend)
base_arm = next(o for o in bpy.data.objects if o.type == "ARMATURE")
before = set(bpy.data.objects)

bpy.ops.import_scene.gltf(filepath=anim_glb)
added = [o for o in bpy.data.objects if o not in before]
imported_arm = next(o for o in added if o.type == "ARMATURE")
action = imported_arm.animation_data.action
if action is None:
    raise SystemExit(f"{anim_glb}: import produced no animation")

for layer in action.layers:
    for strip in layer.strips:
        for bag in strip.channelbags:
            if bag.slot.identifier != f"OB{BASE_ARMATURE}":
                bag.slot.identifier = f"OB{BASE_ARMATURE}"

if base_arm.animation_data is None:
    base_arm.animation_data_create()
base_arm.animation_data.action = action
for o in added:
    bpy.data.objects.remove(o, do_unlink=True)

bpy.context.scene.frame_set(frame)

scene = bpy.context.scene
scene.render.engine = "BLENDER_WORKBENCH"
scene.display.shading.light = "FLAT"
scene.display.shading.color_type = "TEXTURE"
cam_data = bpy.data.cameras.new("Cam")
cam_data.lens = 32
cam = bpy.data.objects.new("Cam", cam_data)
scene.collection.objects.link(cam)
scene.camera = cam
cam.location = mathutils.Vector((3.0, 0.0, 0.85))
cam.rotation_euler = (math.radians(90), 0, math.radians(90))
scene.render.resolution_x = 900
scene.render.resolution_y = 900
scene.render.filepath = out_png
bpy.ops.render.render(write_still=True)
print(f"anim preview -> {out_png} (frame {frame}, action {action.name})")
