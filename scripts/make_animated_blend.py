# Build raptor_animated.blend from the merged GLB: every clip kept as an action
# (fake user, so unused ones survive save), Raptor-Idle active, timeline fitted.
# blender -b --python make_animated_blend.py -- <raptor_animated.glb> <out.blend> [active_clip]
import sys

import bpy

args = sys.argv[sys.argv.index("--") + 1:]
glb, out = args[0], args[1]
active = args[2] if len(args) > 2 else "Raptor-Idle"

bpy.ops.wm.read_homefile(use_empty=True)
bpy.ops.import_scene.gltf(filepath=glb)
arm = next(o for o in bpy.data.objects if o.type == "ARMATURE")
for a in bpy.data.actions:
    a.use_fake_user = True
act = bpy.data.actions[active]
arm.animation_data.action = act
if act.slots:
    arm.animation_data.action_slot = act.slots[0]
sc = bpy.context.scene
sc.frame_start, sc.frame_end = int(act.frame_range[0]), int(act.frame_range[1])
bpy.ops.wm.save_as_mainfile(filepath=out)
print(f"{out}: {len(bpy.data.actions)} actions, active {active} frames {sc.frame_start}-{sc.frame_end}")
