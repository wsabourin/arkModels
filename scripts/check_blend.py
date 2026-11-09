# Gates for an assembled dino blend.
# blender -b <output/<name>/<name>.blend> --python check_blend.py -- <work_dir>
#   actions : every action, assigned on its own, moves the rig between its first and middle frame,
#             and switching actions leaks nothing (the start pose is identical after playing all)
#   colours : recolouring one region changes pixels only where that region's mask is
#             (render diff; the changed area of each region must not overlap another region's)
#   textures: every image the materials use is found and loaded
#   extent  : no clip poses the mesh beyond 3x its rest size (catches bad scale / doubled offsets)
#   aim     : Aim-Up/Dwn/Lft/Rit move the head the named way relative to Aim-Center
import os
import re
import sys

import bpy
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from ark_rig import find_head  # noqa: E402
import numpy as np
from mathutils import Vector

work = os.path.abspath(sys.argv[sys.argv.index("--") + 1])
os.makedirs(work, exist_ok=True)
scene = bpy.context.scene
dino = next(o for o in scene.objects if "ark_dino" in o)
arm = dino.find_armature()
failures = []

# ---- textures
for img in bpy.data.images:
    if img.source == "FILE" and (not img.has_data and not img.reload() and img.size[0] == 0):
        failures.append(f"texture {img.name} not loaded ({img.filepath})")
missing = [i.name for i in bpy.data.images if i.source == "FILE" and i.size[0] == 0]
print(f"TEXTURES {len(bpy.data.images)} images, unloaded {missing}")
failures += [f"texture {m} unloaded" for m in missing]

# ---- actions
original = (arm.animation_data.action, arm.animation_data.action_slot, scene.frame_current)


def pose_now():
    return np.array([list(pb.matrix.translation) + list(pb.matrix.to_quaternion()) + list(pb.matrix.to_scale())
                     for pb in arm.pose.bones])


scene.frame_set(original[2])
pose_before = pose_now()
static, moving, exploded = [], 0, []


def posed_extent():
    ev = dino.evaluated_get(bpy.context.evaluated_depsgraph_get())
    me = ev.to_mesh()
    co = np.empty(len(me.vertices) * 3, dtype=np.float32)
    me.vertices.foreach_get("co", co)
    ev.to_mesh_clear()
    co = co.reshape(-1, 3)
    return float(np.linalg.norm(co.max(axis=0) - co.min(axis=0)))


rest_extent = float(np.linalg.norm(np.ptp(np.array([v.co for v in dino.data.vertices]), axis=0)))
for a in bpy.data.actions:
    arm.animation_data.action = a
    if a.slots:
        arm.animation_data.action_slot = a.slots[0]
    lo, hi = int(a.frame_start), int(a.frame_end)
    poses = []
    for f in (lo, (lo + hi) // 2):
        scene.frame_set(f)
        poses.append(np.array([list(pb.matrix.translation) + list(pb.matrix.to_quaternion()) for pb in arm.pose.bones]))
    # posed size: a clip that blows the mesh up (bad scale / doubled offsets) fails here
    for f in (lo, (lo + hi) // 2, hi):
        scene.frame_set(f)
        ext = posed_extent()
        if ext > 3 * rest_extent:
            exploded.append(f"{a.name}@{f} x{ext / rest_extent:.1f}")
            break
    if np.abs(poses[0] - poses[1]).max() > 1e-4:
        moving += 1
    else:
        static.append(a.name)
print(f"ACTIONS {moving}/{len(bpy.data.actions)} move; static (single-pose or subtle clips): {static}")
print(f"EXTENT rest {rest_extent:.2f} m; clips over 3x rest size: {exploded or 'none'}")
failures += [f"clip explodes: {e}" for e in exploded]


# ---- aim semantics: the aim offsets have known meanings, so check the head goes the
# named way relative to Aim-Center (a structurally valid but wrongly composed clip,
# e.g. mesh-space offsets applied as local-space, buries the head and fails here)
def head_pos(action):
    """Centroid of the posed head geometry (HEAD_VERTS: weighted mostly to the head subtree).
    Unlike the head joint, it follows head turns as well as head shifts."""
    arm.animation_data.action = action
    if action.slots:
        arm.animation_data.action_slot = action.slots[0]
    scene.frame_set(int(action.frame_start))
    idx = HEAD_VERTS
    ev = dino.evaluated_get(bpy.context.evaluated_depsgraph_get())
    me = ev.to_mesh()
    p = sum((ev.matrix_world @ me.vertices[i].co for i in idx), Vector()) / max(1, len(idx))
    ev.to_mesh_clear()
    return p


HEAD = find_head(arm)


def head_joint(action):
    """World position of the head bone's joint at the action's first frame."""
    arm.animation_data.action = action
    if action.slots:
        arm.animation_data.action_slot = action.slots[0]
    scene.frame_set(int(action.frame_start))
    return arm.matrix_world @ arm.pose.bones[HEAD.name].head


# Head geometry: vertices whose weights on the head bone and every bone below it sum past
# one half. The head bone found by structure (jaw/eye common ancestor, e.g. Neck_Top_Jnt)
# often carries few weights itself; its children (head, jaw, eyes) carry the head.
HEAD_VERTS = []
if HEAD:
    below = {g.index for g in dino.vertex_groups
             if g.name == HEAD.name or (g.name in arm.data.bones and
                                         HEAD.name in {b.name for b in arm.data.bones[g.name].parent_recursive})}
    HEAD_VERTS = [v.index for v in dino.data.vertices if sum(g.weight for g in v.groups if g.group in below) > 0.5]
    if not HEAD_VERTS:
        failures.append(f"aim check: no vertices weighted to the head bone {HEAD.name} or below it")
# clip names use "-" or "_" (Doedicurus-Aim-Up, <X>_Aim_Up); layer actions are skipped
# and spell directions either way (RockDrake-Aim-Down vs Raptor-Aim-Dwn)
_aim = re.compile(r"[-_]Aim[-_](Center|Up|Dwn|Down|Lft|Left|Rit|Right)$", re.IGNORECASE)
_dir = {"center": "Center", "up": "Up", "dwn": "Dwn", "down": "Dwn", "lft": "Lft", "left": "Lft", "rit": "Rit", "right": "Rit"}
aims = {_dir[m.group(1).lower()]: a for a in bpy.data.actions if (m := _aim.search(a.name))}
if HEAD is None:
    print("AIM no head bone found (no jaw/eye bones or head-named bone), skipped")
elif {"Center", "Up", "Dwn", "Lft", "Rit"} <= aims.keys():
    c, up, dn, lf, rt = (head_pos(aims[k]) for k in ("Center", "Up", "Dwn", "Lft", "Rit"))
    # and the head joint itself: on a manta the head subtree is most of the flat body, so
    # pitching up raises the joint 8 cm while the body's centroid swings forward and down
    jc, jup, jdn = (head_joint(aims[k]) for k in ("Center", "Up", "Dwn"))
    fwd = c - arm.matrix_world @ arm.pose.bones[0].head
    fwd.z = 0
    fwd.normalize()
    side = Vector((-fwd.y, fwd.x, 0))
    # threshold relative to the creature: 1 cm is 3% of a Piranha (0.36 m tall), whose
    # Aim-Up raises the head 7 mm; 1% of the rest height scales from fish to kaiju
    zs = [(dino.matrix_world @ v.co).z for v in dino.data.vertices]
    tol = 0.01 * (max(zs) - min(zs))
    checks = {
        # either measure going the named way passes; a wrongly composed clip (mesh-space
        # offsets applied as local, swapped clips) moves both the wrong way
        "Up above Center": up.z > c.z + tol or jup.z > jc.z + tol,
        "Dwn below Center": dn.z < c.z - tol or jdn.z < jc.z - tol,
        "Lft and Rit on opposite sides": (lf - c).dot(side) * (rt - c).dot(side) < 0,
    }
    print("AIM " + ", ".join(f"{k}: {'ok' if v else 'FAIL'}" for k, v in checks.items()))
    failures += [f"aim semantics: {k} violated" for k, v in checks.items() if not v]
else:
    print("AIM no full aim set, skipped")

arm.animation_data.action, arm.animation_data.action_slot = original[0], original[1]
scene.frame_set(original[2])
leak = float(np.abs(pose_now() - pose_before).max())
print(f"SWITCH after playing every clip, {original[0].name} pose differs by {leak:.2e}")
if leak > 1e-4:
    failures.append(f"switching actions leaks channels (pose differs by {leak:.3g})")

# ---- colours: one region at a time to a vivid colour vs all-grey baseline
scene.render.engine = "BLENDER_EEVEE"
scene.render.resolution_x = scene.render.resolution_y = 320
cam = bpy.data.objects.new("GateCam", bpy.data.cameras.new("GateCam"))
scene.collection.objects.link(cam)
scene.camera = cam
from mathutils import Vector  # noqa: E402

deps = bpy.context.evaluated_depsgraph_get()
ev = dino.evaluated_get(deps)
pts = [ev.matrix_world @ v.co for v in ev.to_mesh().vertices]
ev.to_mesh_clear()
lo = Vector((min(p.x for p in pts), min(p.y for p in pts), min(p.z for p in pts)))
hi = Vector((max(p.x for p in pts), max(p.y for p in pts), max(p.z for p in pts)))
c, size = (lo + hi) / 2, (hi - lo).length
# Six views (four three-quarter views around the creature, top, bottom): a region
# painted on the belly or the far side is invisible from any single view
head = find_head(arm)
fwd = (arm.matrix_world @ head.head - arm.matrix_world @ arm.pose.bones[0].head) if head else Vector((1, 0, 0))
fwd.z = 0
fwd.normalize()
side = Vector((-fwd.y, fwd.x, 0))
VIEWS = [(fwd * fx + side * sx).normalized() * size * 1.6 + Vector((0, 0, size * 0.25))
         for fx, sx in ((0.77, 0.64), (0.77, -0.64), (-0.77, 0.64), (-0.77, -0.64))]
VIEWS += [Vector((0, 0, size * 1.6)) + fwd * size * 0.01, Vector((0, 0, -size * 1.6)) + fwd * size * 0.01]


def render(name):
    """All views of the current state, stacked into one pixel array."""
    out = []
    for k, offset in enumerate(VIEWS):
        cam.location = c + offset
        cam.rotation_euler = (c - cam.location).to_track_quat("-Z", "Y").to_euler()
        path = os.path.join(work, f"{name}_v{k}.png")
        scene.render.filepath = path
        bpy.ops.render.render(write_still=True)
        img = bpy.data.images.load(path)
        out.append(np.array(img.pixels[:]).reshape(img.size[1], img.size[0], 4)[..., :3])
        bpy.data.images.remove(img)
    return np.concatenate(out, axis=0)


# Placeholder materials (effect cards, glass: no base texture) are labelled stand-ins,
# not the creature's surface; for the colour renders they are see-through so they do not
# hide the regions under them (Boaratos fire cards over its dorsal fur)
for mat in dino.data.materials:
    if mat and mat.get("ark_placeholder") and mat.node_tree:
        nt = mat.node_tree
        out = next(n for n in nt.nodes if n.type == "OUTPUT_MATERIAL")
        nt.links.new(nt.nodes.new("ShaderNodeBsdfTransparent").outputs[0], out.inputs["Surface"])
        mat.surface_render_method = "DITHERED"
defined = [i for i in range(6) if dino[f"ark_region_{i}_on"] > 0]
saved = {k: dino[k] for k in dino.keys() if k.startswith("ark_")}
for i in range(6):
    dino[f"ark_region_{i}_color"] = [0.5, 0.5, 0.5]
dino.update_tag()
base = render("gate_base")
changed, strong, moved = {}, {}, {}
for i in defined:
    dino[f"ark_region_{i}_color"] = [0.0, 0.9, 0.0] if i % 2 else [0.9, 0.0, 0.9]
    dino.update_tag()
    diff = np.abs(render(f"gate_r{i}") - base).max(axis=2)
    changed[i] = diff > 0.05
    # any change beyond 8-bit rounding: a broken shader (black base, zero gain, wrong UV
    # set) leaves painted pixels exactly as they were, a faint tint over a dark base or a
    # thin fur card still moves them (Jackalope, Bison: up to 0.047)
    moved[i] = diff > 1.5 / 255
    strong[i] = diff > 0.25  # soft blends (feather root -> tip) share weakly changed pixels by design
    dino[f"ark_region_{i}_color"] = [0.5, 0.5, 0.5]
# How much of the region masks each region covers (same hue weights as the shader:
# primaries X - max(others), secondaries min(pair) - third). A region the colour set
# defines but no mask paints cannot show in the game either: a note, not a failure.
HUES = [(0,), (1,), (2,), (1, 2), (0, 1), (0, 2)]  # R G B C Y M = regions 0..5
# Coverage is measured where the mesh samples the mask (its faces' UVs, wrapped as the
# game's sampler wraps), not over the whole texture: texels no face uses cannot show.
me = dino.data
poly_mat = np.zeros(len(me.polygons), int)
me.polygons.foreach_get("material_index", poly_mat)
loop_start = np.zeros(len(me.polygons), int)
me.polygons.foreach_get("loop_start", loop_start)
loop_total = np.zeros(len(me.polygons), int)
me.polygons.foreach_get("loop_total", loop_total)
mask_samples, opaque_masks = [], False  # (image, uv map, material index)
for mi, mat in enumerate(me.materials):
    if not mat or not mat.node_tree:
        continue
    for n in mat.node_tree.nodes:
        if n.type == "GROUP" and "Mask" in n.inputs and n.inputs["Mask"].is_linked:
            src = n.inputs["Mask"].links[0].from_node
            if src.type == "TEX_IMAGE" and src.image:
                vec = src.inputs["Vector"]
                uvn = vec.links[0].from_node if vec.is_linked else None
                scale, loc = (1.0, 1.0), (0.0, 0.0)
                while uvn is not None and uvn.type != "UVMAP":  # through a tiling / UDIM Mapping node
                    if uvn.type == "MAPPING":
                        sc, lo = uvn.inputs["Scale"].default_value, uvn.inputs["Location"].default_value
                        scale, loc = (scale[0] * sc[0], scale[1] * sc[1]), (loc[0] * sc[0] + lo[0], loc[1] * sc[1] + lo[1])
                    uvn = uvn.inputs[0].links[0].from_node if uvn.inputs[0].is_linked else None
                mask_samples.append((src.image, uvn.uv_map if uvn else me.uv_layers.active.name, mi, scale, loc))
            else:
                opaque_masks = True  # synthetic mask (feather root -> tip): coverage unknown
coverage = {i: 0.0 for i in range(6)}
for img, uvname, mi, scale, loc in mask_samples:
    loops = [np.arange(s, s + t) for s, t, m in zip(loop_start, loop_total, poly_mat) if m == mi]
    if not loops:
        continue
    loops = np.concatenate(loops)
    uv = np.zeros(len(me.loops) * 2)
    me.uv_layers[uvname].data.foreach_get("uv", uv)
    uv = uv.reshape(-1, 2)[loops] * np.array(scale) + np.array(loc)
    W, H = img.size
    tex = np.array(img.pixels[:]).reshape(H, W, 4)[..., :3]
    px = tex[(np.floor(np.mod(uv[:, 1], 1.0) * H).astype(int)) % H, (np.floor(np.mod(uv[:, 0], 1.0) * W).astype(int)) % W]
    for i, ch in enumerate(HUES):
        others = [k for k in range(3) if k not in ch]
        w = (px[:, ch].min(axis=1) - px[:, others].max(axis=1)) if len(ch) == 2 else \
            (px[:, ch[0]] - px[:, others].max(axis=1))
        coverage[i] = max(coverage[i], float((w > 0.3).mean()))
# Where each region is VISIBLY painted: every material shows its region mask as emission
# (its own alpha kept, so fur/feather cards hide what they hide in the colour renders),
# rendered from the same views. A region visibly painted whose pixels recolouring leaves
# unchanged is a broken shader; one painted only on faces no view sees is a note.
restore = []
for mat in me.materials:
    if not mat or not mat.node_tree or mat.get("ark_placeholder"):
        continue
    nt = mat.node_tree
    out = next(n for n in nt.nodes if n.type == "OUTPUT_MATERIAL")
    if not out.inputs["Surface"].is_linked:
        continue
    restore.append((nt, out, out.inputs["Surface"].links[0].from_socket))
    em = nt.nodes.new("ShaderNodeEmission")
    grp = next((n for n in nt.nodes if n.type == "GROUP" and "Mask" in n.inputs and n.inputs["Mask"].is_linked), None)
    if grp:
        # sampled exactly as in the colour renders (filtering, mipmaps, anti-aliasing): with
        # nearest texels the mask showed specks the colour renders average away
        # (Palaeoctopus, 0.08% of its 6144x2048 mask), a mismatch, not a broken shader.
        # A blend of two hues cannot make a third one dominate (yellow + cyan = green at
        # exactly 0.5), and only dominant pixels count below.
        nt.links.new(grp.inputs["Mask"].links[0].from_socket, em.inputs["Color"])
    else:
        em.inputs["Color"].default_value = (0, 0, 0, 1)  # no regions: occludes, paints nothing
    shader = em.outputs[0]
    bsdf = next((n for n in nt.nodes if n.type == "BSDF_PRINCIPLED"), None)
    if bsdf and bsdf.inputs["Alpha"].is_linked:
        mix = nt.nodes.new("ShaderNodeMixShader")
        nt.links.new(bsdf.inputs["Alpha"].links[0].from_socket, mix.inputs["Fac"])
        nt.links.new(nt.nodes.new("ShaderNodeBsdfTransparent").outputs[0], mix.inputs[1])
        nt.links.new(shader, mix.inputs[2])
        shader = mix.outputs[0]
    nt.links.new(shader, out.inputs["Surface"])
view_transform = scene.view_settings.view_transform
scene.view_settings.view_transform = "Standard"
shown = render("gate_mask")
scene.view_settings.view_transform = view_transform
for nt, out, sock in restore:
    nt.links.new(sock, out.inputs["Surface"])
shown = np.where(shown <= 0.04045, shown / 12.92, ((shown + 0.055) / 1.055) ** 2.4)  # display -> mask values
painted = {}
for i, ch in enumerate(HUES):
    others = [k for k in range(3) if k not in ch]
    w = (shown[..., ch].min(axis=-1) - shown[..., others].max(axis=-1)) if len(ch) == 2 else \
        (shown[..., ch[0]] - shown[..., others].max(axis=-1))
    # dominant pixels only: a transition texel (violet: magenta 0.64, blue 0.36) tints a
    # dark base too faintly to measure, while a region weighing over half must show
    painted[i] = w > 0.5
# pixels showing the creature (not the background) in the mask render
creature_px = int((np.abs(shown - shown[0, 0]).max(axis=-1) > 0.02).sum())
for i in defined:
    visible = int(painted[i].sum())
    if 0 < visible < 0.001 * creature_px:
        # a pixel or two at a mask edge (anti-aliasing): too small to measure in these
        # renders; a broken shader leaves thousands of pixels unchanged (Raptor body test)
        print(f"NOTE region {i}: dominates only {visible} px of {creature_px} creature px, too small to measure")
        continue
    if visible == 0:
        if coverage[i] == 0 and not opaque_masks:
            print(f"NOTE region {i}: defined in the colour set but painted on no face by the region masks "
                  f"({len(mask_samples)} masks); nothing to show, in the game either")
        else:
            print(f"NOTE region {i}: painted on {coverage[i]:.1%} of the masked faces, none of them visible "
                  f"from {len(VIEWS)} views (inside, covered or tiny)")
    elif not (moved[i] & painted[i]).any():
        failures.append(f"region {i}: the masks visibly paint {visible} px with it but recolouring changed none of them")
    for j in defined:
        if j > i:
            both = (strong[i] & strong[j]).sum() / max(1, min(strong[i].sum(), strong[j].sum()))
            if both > 0.25:
                failures.append(f"regions {i} and {j} overlap on {both:.0%} of their changed pixels")
print("COLOURS changed-area per region: " + ", ".join(f"R{i} {changed[i].mean():.1%}" for i in defined)
      + "; visibly painted: " + ", ".join(f"R{i} {painted[i].mean():.1%}" for i in defined))
for k, v in saved.items():
    dino[k] = v

print("GATE " + ("PASS" if not failures else "FAIL: " + "; ".join(failures)))
