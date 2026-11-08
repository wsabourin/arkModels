# headless Blender motion gate: asserts the merged GLB actually deforms per clip
# blender -b --python check_motion.py -- <glb> [clip ...]
#
# This is the check that should have existed from day one: it samples a pose
# bone across a clip's frames and fails if nothing moves. Importing/assigning an
# action is NOT proof — Blender 4.4+ slots can silently make an assignment inert.
import sys

import bpy

args = sys.argv[sys.argv.index("--") + 1:]
glb = args[0]
wanted = args[1:] or None

bpy.ops.import_scene.gltf(filepath=glb)
arms = [o for o in bpy.data.objects if o.type == "ARMATURE"]
assert len(arms) == 1, f"expected 1 armature, got {[a.name for a in arms]}"
arm = arms[0]
meshes = [o for o in bpy.data.objects if o.type == "MESH"
          and any(m.type == "ARMATURE" for m in o.modifiers)]
assert meshes, "no skinned mesh in file"
assert arm.animation_data and arm.animation_data.action, "no action assigned on import"

sc = bpy.context.scene
actions = sorted((a for a in bpy.data.actions if not a.name.startswith("__")), key=lambda a: a.name)
tested = [a for a in actions if wanted is None or a.name in wanted]
assert tested, f"none of {wanted} present; have {len(actions)} actions"

PROBE_LIMIT = None  # scan all bones; a moving clip exits on the first moving bone

failed = []
skipped = 0
for act in tested:
    arm.animation_data.action = act
    lo, hi = int(round(act.frame_range[0])), int(round(act.frame_range[1]))
    if hi - lo < 2:
        skipped += 1  # static hold clips (e.g. 1-2 key aim holds) cannot move
        continue
    frames = [lo, (lo + hi) // 2, max(hi - 1, lo + 1), hi]
    moved = False
    for bone in list(arm.data.bones)[:PROBE_LIMIT]:
        seen = set()
        for f in frames:
            sc.frame_set(f)
            bpy.context.view_layer.update()
            seen.add(tuple(round(v, 5) for v in arm.pose.bones[bone.name].matrix.translation))
            if len(seen) > 1:
                moved = True
                break
        if moved:
            break
    status = "ok" if moved else "FROZEN"
    if not moved:
        failed.append(act.name)
    print(f"MOTION {act.name}: {status} (frames {lo}-{hi})")

print(f"checked {len(tested) - skipped} clips ({skipped} static skips), {len(failed)} frozen"
      + (": " + ", ".join(failed) if failed else ""))
sys.exit(1 if failed else 0)
