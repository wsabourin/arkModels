# Assemble output/<name>/<name>.blend from an extracted dino folder.
# blender -b --python build_blend.py -- <output/<name>> [--preview]
#
# Reads only the folder's own files: json/<name>_manifest.json (materials,
# texture roles, blend modes), json/<name>_colors.json (regions + palettes),
# json/<name>_report.json (clip timing) and <name>_animated.glb (mesh, skin,
# every clip). No dino names in code. Exported originals are never modified.
#
# Region colours (ARK's six dye regions) are driven by custom properties on the
# mesh object, read in the shader through Attribute (Object) nodes. One edit
# recolours every material on the dino; the ark_colors add-on gives a panel with
# the game's palette per region, but the properties work without it too:
#   ark_region_<i>_color     linear RGB
#   ark_region_<i>_on        0/1 (undefined regions start off = base colour only)
#   ark_region_<i>_strength  0..1
#   ark_tint_mode            0 multiply, 1 overlay, 2 colour
#   ark_base_brightness      multiplier on the base texture before tinting
#
# The game's master material graph is not recoverable from cooked data, so the
# tint is an approximation tuned against ark.wiki.gg region images; the mode and
# brightness controls exist so it can be matched by eye.
import json
import os
import re
import sys

import bpy
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from ark_rig import find_head  # noqa: E402

# region index -> hue in the _M mask (master material params name these masks
# RED/GREEN/BLUE/CYAN/YELLOW/MAGENTA; black = untinted)
REGION_HUES = ["red", "green", "blue", "cyan", "yellow", "magenta"]

args = sys.argv[sys.argv.index("--") + 1:]
root = os.path.abspath(args[0].rstrip("/"))
want_preview = "--preview" in args
name = os.path.basename(root)


# C# records serialize PascalCase; normalise record field names to camelCase but
# keep data-keyed dictionaries (material scalar parameter names) verbatim
VERBATIM = {"Scalars", "Vectors", "PackageSha256"}


def lower_keys(o):
    if isinstance(o, dict):
        return {k[:1].lower() + k[1:]: (v if k in VERBATIM else lower_keys(v)) for k, v in o.items()}
    if isinstance(o, list):
        return [lower_keys(v) for v in o]
    return o


def load_json(rel):
    with open(os.path.join(root, "json", rel)) as f:
        return lower_keys(json.load(f))


manifest = load_json(f"{name}_manifest.json")["manifest"]
colors = load_json(f"{name}_colors.json")
report = load_json(f"{name}_report.json")

# ------------------------------------------------------------------ import

bpy.ops.wm.read_homefile(use_empty=True)
# ARK clips are authored at 30 fps; importing at 30 puts every game frame on a
# Blender frame (Idle's 91 frames = 0..90) instead of between frames at 24
bpy.context.scene.render.fps = 30
bpy.context.scene.render.fps_base = 1.0
bpy.ops.import_scene.gltf(filepath=os.path.join(root, f"{name}_animated.glb"))
arm = next(o for o in bpy.data.objects if o.type == "ARMATURE")
skinned = [o for o in bpy.data.objects
           if o.type == "MESH" and any(md.type == "ARMATURE" and md.object == arm for md in o.modifiers)]
if len(skinned) != 1:
    raise SystemExit(f"expected one skinned mesh, found {[o.name for o in skinned]}")
dino = skinned[0]

# the importer's bone-shape placeholder (icosphere in a hidden collection) is unused
for o in [o for o in bpy.data.objects if o.type == "MESH" and o is not dino]:
    if not any(b.custom_shape == o for b in arm.pose.bones):
        bpy.data.objects.remove(o, do_unlink=True)
for c in [c for c in bpy.data.collections if not c.objects and not c.children]:
    bpy.data.collections.remove(c)

# ------------------------------------------------------------------ colour properties

regions = {r["index"]: r for r in colors["regions"]}
for i in range(6):
    r = regions.get(i)
    default = r["default"]["linear"] if r and r.get("default") else [1.0, 1.0, 1.0]
    # floats always: JSON gives [1, 0, 0] for pure colours, which would make an int property
    dino[f"ark_region_{i}_color"] = [float(x) for x in default]
    dino.id_properties_ui(f"ark_region_{i}_color").update(subtype="COLOR", min=0.0, soft_max=1.0, max=10.0,
                                                          description=f"Region {i} ({r['name'] if r else 'unused'}) colour, linear")
    dino[f"ark_region_{i}_on"] = 1.0 if r else 0.0
    dino.id_properties_ui(f"ark_region_{i}_on").update(min=0.0, max=1.0, description="1 = tint this region, 0 = base colour only")
    dino[f"ark_region_{i}_strength"] = 1.0
    dino.id_properties_ui(f"ark_region_{i}_strength").update(min=0.0, max=1.0, subtype="FACTOR")
dino["ark_tint_mode"] = 0.0
dino.id_properties_ui("ark_tint_mode").update(min=0.0, max=2.0, step=100, description="0 multiply, 1 overlay, 2 colour")
dino["ark_base_brightness"] = 1.0
dino.id_properties_ui("ark_base_brightness").update(min=0.0, soft_max=3.0, max=10.0)
# palette metadata for the ark_colors add-on (region names, allowed colours with IDs)
dino["ark_dino"] = name
bpy.context.scene["ark_sync_range"] = 1  # read by the ark_colors add-on: timeline follows the active clip
dino["ark_colors_json"] = json.dumps({
    "colorSet": colors.get("colorSet"),
    "regions": [{"index": r["index"], "name": r["name"],
                 "default": r["default"]["id"] if r.get("default") else None,
                 "defaultLinear": r["default"]["linear"] if r.get("default") else None,
                 "defaultSource": r.get("defaultSource"),
                 "palette": [{"id": c["id"], "name": c["name"], "linear": c["linear"], "hex": c["srgbHex"]} for c in r["palette"]]}
                for r in colors["regions"]],
    "unused": colors["unusedRegions"],
})

# ------------------------------------------------------------------ node helpers


def sock(sockets, identifier):
    return next(s for s in sockets if s.identifier == identifier)


def mix_rgb(nt, blend, fac=None, a=None, b=None):
    n = nt.nodes.new("ShaderNodeMix")
    n.data_type = "RGBA"
    n.blend_type = blend
    n.clamp_result = False
    if isinstance(fac, (int, float)):
        sock(n.inputs, "Factor_Float").default_value = fac
    elif fac is not None:
        nt.links.new(fac, sock(n.inputs, "Factor_Float"))
    if a is not None:
        nt.links.new(a, sock(n.inputs, "A_Color"))
    if b is not None:
        nt.links.new(b, sock(n.inputs, "B_Color"))
    return sock(n.outputs, "Result_Color")


def math(nt, op, a, b=None):
    n = nt.nodes.new("ShaderNodeMath")
    n.operation = op
    for idx, v in ((0, a), (1, b)):
        if v is None:
            continue
        if isinstance(v, (int, float)):
            n.inputs[idx].default_value = v
        else:
            nt.links.new(v, n.inputs[idx])
    return n.outputs[0]


def attr(nt, prop, output):
    n = nt.nodes.new("ShaderNodeAttribute")
    n.attribute_type = "OBJECT"
    n.attribute_name = prop
    return n.outputs[output]


def build_colorize_group():
    """ARK Colorize: (Base, Mask, Pow, Gain) -> tinted base.
    Pow/Gain are per material (the instance's own "Base Color Pow" / "Brightness
    Factor"); region colours come from the object's ark_* properties."""
    g = bpy.data.node_groups.new("ARK Colorize", "ShaderNodeTree")
    g.interface.new_socket("Base", in_out="INPUT", socket_type="NodeSocketColor")
    g.interface.new_socket("Mask", in_out="INPUT", socket_type="NodeSocketColor")
    s_pow = g.interface.new_socket("Pow", in_out="INPUT", socket_type="NodeSocketFloat")
    s_pow.default_value, s_pow.min_value = 1.0, 0.01
    s_gain = g.interface.new_socket("Gain", in_out="INPUT", socket_type="NodeSocketFloat")
    s_gain.default_value, s_gain.min_value = 1.0, 0.0
    g.interface.new_socket("Color", in_out="OUTPUT", socket_type="NodeSocketColor")
    gi = g.nodes.new("NodeGroupInput")
    go = g.nodes.new("NodeGroupOutput")

    sep = g.nodes.new("ShaderNodeSeparateColor")
    g.links.new(gi.outputs["Mask"], sep.inputs[0])
    r, gr, b = sep.outputs[0], sep.outputs[1], sep.outputs[2]
    # pure-hue decomposition: primaries exceed both others, secondaries are the
    # shared minimum of two channels above the third; black weighs zero everywhere
    weights = {
        "red": math(g, "SUBTRACT", r, math(g, "MAXIMUM", gr, b)),
        "green": math(g, "SUBTRACT", gr, math(g, "MAXIMUM", r, b)),
        "blue": math(g, "SUBTRACT", b, math(g, "MAXIMUM", r, gr)),
        "cyan": math(g, "SUBTRACT", math(g, "MINIMUM", gr, b), r),
        "yellow": math(g, "SUBTRACT", math(g, "MINIMUM", r, gr), b),
        "magenta": math(g, "SUBTRACT", math(g, "MINIMUM", r, b), gr),
    }
    weights = {k: math(g, "MAXIMUM", v, 0.0) for k, v in weights.items()}

    brightness = math(g, "MULTIPLY", attr(g, "ark_base_brightness", "Fac"), gi.outputs["Gain"])
    gamma = g.nodes.new("ShaderNodeGamma")
    g.links.new(gi.outputs["Base"], gamma.inputs["Color"])
    g.links.new(gi.outputs["Pow"], gamma.inputs["Gamma"])
    base = mix_rgb(g, "MULTIPLY", 1.0, gamma.outputs[0], None)
    bnode = base.node
    bright_rgb = g.nodes.new("ShaderNodeCombineColor")
    for k in range(3):
        g.links.new(brightness, bright_rgb.inputs[k])
    g.links.new(bright_rgb.outputs[0], sock(bnode.inputs, "B_Color"))

    mode = attr(g, "ark_tint_mode", "Fac")
    is_overlay = math(g, "GREATER_THAN", mode, 0.5)
    is_color = math(g, "GREATER_THAN", mode, 1.5)

    acc = base
    for i, hue in enumerate(REGION_HUES):
        col = attr(g, f"ark_region_{i}_color", "Color")
        tinted = mix_rgb(g, "MULTIPLY", 1.0, base, col)
        tinted = mix_rgb(g, "MIX", is_overlay, tinted, mix_rgb(g, "OVERLAY", 1.0, base, col))
        tinted = mix_rgb(g, "MIX", is_color, tinted, mix_rgb(g, "COLOR", 1.0, base, col))
        fac = math(g, "MULTIPLY", weights[hue],
                   math(g, "MULTIPLY", attr(g, f"ark_region_{i}_on", "Fac"), attr(g, f"ark_region_{i}_strength", "Fac")))
        acc = mix_rgb(g, "MIX", math(g, "MINIMUM", fac, 1.0), acc, tinted)
    g.links.new(acc, go.inputs["Color"])
    return g


COLORIZE = build_colorize_group()

# ------------------------------------------------------------------ materials

tex_dir = os.path.join(root, "textures")


def image(stem, non_color):
    path = os.path.join(tex_dir, f"{stem}.png")
    img = bpy.data.images.load(path, check_existing=True)
    img.filepath = bpy.path.relpath(path, start=root)  # resolved against the saved blend's folder
    img.colorspace_settings.name = "Non-Color" if non_color else "sRGB"
    # Unreal texture alpha is a data channel (emissive/roughness masks), never coverage:
    # straight-alpha loading would premultiply the colour by it and blacken a base whose
    # alpha is ~0 (BrainSlug, Eel, Phoenix body)
    img.alpha_mode = "CHANNEL_PACKED"
    return img


def png_size(path):
    """(width, height) from a PNG header."""
    import struct
    with open(path, "rb") as f:
        head = f.read(24)
    return struct.unpack(">II", head[16:24]) if head[:8] == b"\x89PNG\r\n\x1a\n" else (0, 0)


CURRENT_MATERIAL = None  # the material being built (tex_node reads its faces' UV extent)
_uv_tiles = {}


def uv_tiles(index, mat):
    """How many UDIM tiles the faces of `mat` span in U and V on UV set `index`."""
    import math as _m
    import numpy as np
    key = (index, mat.name if mat else None)
    if key not in _uv_tiles:
        me = dino.data
        uv = np.zeros(len(me.loops) * 2)
        me.uv_layers[index].data.foreach_get("uv", uv)
        uv = uv.reshape(-1, 2)
        if mat is not None:
            slot = next((i for i, x in enumerate(me.materials) if x == mat), None)
            pm = np.zeros(len(me.polygons), int)
            me.polygons.foreach_get("material_index", pm)
            ls = np.zeros(len(me.polygons), int)
            me.polygons.foreach_get("loop_start", ls)
            lt = np.zeros(len(me.polygons), int)
            me.polygons.foreach_get("loop_total", lt)
            sel = [np.arange(a, a + b) for a, b, m in zip(ls, lt, pm) if m == slot]
            uv = uv[np.concatenate(sel)] if sel else uv[:0]
        if len(uv) == 0 or uv.min() < -1e-4:
            _uv_tiles[key] = (1, 1)
        else:
            _uv_tiles[key] = (max(1, _m.ceil(uv[:, 0].max() - 1e-4)), max(1, _m.ceil(uv[:, 1].max() - 1e-4)))
    return _uv_tiles[key]


def tex_node(nt, stem, uv_index, non_color=False, tiling=1.0):
    t = nt.nodes.new("ShaderNodeTexImage")
    t.image = image(stem, non_color)
    t.label = stem
    uv = nt.nodes.new("ShaderNodeUVMap")
    uv.uv_map = dino.data.uv_layers[uv_index].name
    src = uv.outputs[0]
    # UDIM in one virtual texture: the texture is exactly N:1 and the faces' UVs run past 1
    # but within N tiles (Lumina: UVs 0..4, T_Lumina_colorized_BC 16384x4096), so tile n is
    # the n-th of N parts of the strip: sample at U/N. Wrapping instead overlays every tile on the whole
    # image. A square texture under UVs past 1 (fur cards, Mammoth) keeps wrapping.
    tiles_u, tiles_v = uv_tiles(uv_index, CURRENT_MATERIAL)
    w, h = png_size(os.path.join(tex_dir, f"{stem}.png"))  # image.size is 0 until pixels load
    strip = w // h if h and w % h == 0 else 1  # an N:1 texture holds N tiles side by side
    # the faces use tiles within the strip (Lumina's wings only tile 3 of 4)
    if strip > 1 and 1 < tiles_u <= strip and tiles_v == 1:
        mp = nt.nodes.new("ShaderNodeMapping")
        mp.label = f"UDIM {strip}x1"
        mp.inputs["Scale"].default_value = (1.0 / strip, 1.0, 1.0)
        nt.links.new(src, mp.inputs["Vector"])
        src = mp.outputs[0]
        if tiling != 1.0:
            raise SystemExit(f"texture {stem}: UDIM strip with Tiling {tiling} is not implemented")
    elif tiles_v > 1 and strip == 1 and h and w * tiles_v == h * tiles_u:
        raise SystemExit(f"texture {stem}: {tiles_u}x{tiles_v} UDIM tiles (more than one row) are not implemented")
    if tiling != 1.0:
        # the material samples at UV * Tiling in Unreal's top-left UV space; the
        # glTF import flipped V, so scale about the top edge (v' = T*v + 1 - T)
        mp = nt.nodes.new("ShaderNodeMapping")
        mp.inputs["Scale"].default_value = (tiling, tiling, 1.0)
        mp.inputs["Location"].default_value = (0.0, 1.0 - tiling, 0.0)
        nt.links.new(src, mp.inputs["Vector"])
        src = mp.outputs[0]
    nt.links.new(src, t.inputs[0])
    return t


HUE_RGB = {"red": (1, 0, 0), "green": (0, 1, 0), "blue": (0, 0, 1),
           "cyan": (0, 1, 1), "yellow": (1, 1, 0), "magenta": (1, 0, 1)}


def root_tip_mask(nt, root_region, tip_region, uv_index=0):
    """Synthetic region mask for root/tip feathers: the root region's hue blending to
    the tip region's hue along each atlas card (root at the bottom of a tile, tip at
    the top; in Blender UV space that is frac(v) of the card UV)."""
    uv = nt.nodes.new("ShaderNodeUVMap")
    uv.uv_map = dino.data.uv_layers[uv_index].name
    sep = nt.nodes.new("ShaderNodeSeparateXYZ")
    nt.links.new(uv.outputs[0], sep.inputs[0])
    along = math(nt, "FRACT", sep.outputs[1])
    ramp = nt.nodes.new("ShaderNodeMapRange")
    ramp.interpolation_type = "SMOOTHSTEP"
    ramp.inputs["From Min"].default_value = 0.55
    ramp.inputs["From Max"].default_value = 0.8
    nt.links.new(along, ramp.inputs["Value"])
    root_rgb = nt.nodes.new("ShaderNodeRGB")
    root_rgb.outputs[0].default_value = (*HUE_RGB[REGION_HUES[root_region]], 1)
    tip_rgb = nt.nodes.new("ShaderNodeRGB")
    tip_rgb.outputs[0].default_value = (*HUE_RGB[REGION_HUES[tip_region]], 1)
    return mix_rgb(nt, "MIX", ramp.outputs[0], root_rgb.outputs[0], tip_rgb.outputs[0])


def uv_varies(index, mat=None):
    """True when UV set `index` carries real coordinates (unused sets are a constant) on the
    faces of material `mat` (all faces when None): a set can be real on the fur cards and
    constant on the body (Andrewsarchus UV2), so a whole-mesh sample is not enough."""
    import numpy as np
    me = dino.data
    if index >= len(me.uv_layers):
        return False
    uv = np.zeros(len(me.loops) * 2)
    me.uv_layers[index].data.foreach_get("uv", uv)
    uv = uv.reshape(-1, 2)
    if mat is not None:
        slot = next((i for i, x in enumerate(me.materials) if x == mat), None)
        pm = np.zeros(len(me.polygons), int)
        me.polygons.foreach_get("material_index", pm)
        ls = np.zeros(len(me.polygons), int)
        me.polygons.foreach_get("loop_start", ls)
        lt = np.zeros(len(me.polygons), int)
        me.polygons.foreach_get("loop_total", lt)
        sel = [np.arange(a, a + b) for a, b, m in zip(ls, lt, pm) if m == slot]
        if not sel:
            return False
        uv = uv[np.concatenate(sel)]
    return bool(len(uv)) and bool((np.abs(uv - uv[0]) > 1e-6).any())


def common_prefix(a, b):
    n = 0
    while n < min(len(a), len(b)) and a[n].lower() == b[n].lower():
        n += 1
    return n


def pick(textures, role, near=None):
    # a texture bound to a material parameter outranks one guessed from its file suffix
    cands = [t["name"] for t in textures if t["role"] == role and t.get("parameter")] or \
            [t["name"] for t in textures if t["role"] == role]
    if not cands:
        return None
    if near:
        cands.sort(key=lambda s: -common_prefix(s, near))
    return cands[0]


def normal_chain(nt, stem, uv_index, tiling=1.0):
    t = tex_node(nt, stem, uv_index, non_color=True, tiling=tiling)
    # Unreal normal maps are DirectX-style (green down); Blender expects OpenGL (green up)
    sep = nt.nodes.new("ShaderNodeSeparateColor")
    nt.links.new(t.outputs["Color"], sep.inputs[0])
    comb = nt.nodes.new("ShaderNodeCombineColor")
    nt.links.new(sep.outputs[0], comb.inputs[0])
    nt.links.new(math(nt, "SUBTRACT", 1.0, sep.outputs[1]), comb.inputs[1])
    nt.links.new(sep.outputs[2], comb.inputs[2])
    nm = nt.nodes.new("ShaderNodeNormalMap")
    nm.uv_map = dino.data.uv_layers[uv_index].name
    nt.links.new(comb.outputs[0], nm.inputs["Color"])
    return nm.outputs["Normal"]


# Exposure calibration. The game gives a "Brightness Factor" only on some
# instances (Dodo feathers: 5.15 with Base Color Pow 0.65, which puts the
# tinted area's mean at ~1.6 and matches the wiki's near-white albino renders).
# Materials without one are normalised to that same level. This is an
# approximation of the unrecoverable master shader and is recorded as such.
REFERENCE_LEVEL = 1.6
gains = {}


def _pixels(stem, size=256):
    import numpy as np
    img = bpy.data.images.load(os.path.join(tex_dir, f"{stem}.png"), check_existing=False)
    img.scale(size, size)
    px = np.empty(size * size * 4, dtype=np.float32)
    img.pixels.foreach_get(px)
    bpy.data.images.remove(img)
    return px.reshape(-1, 4)


def normalized_gain(base, mask, opacity, pow_):
    import numpy as np
    srgb = _pixels(base)[:, :3]
    lin = np.where(srgb <= 0.04045, srgb / 12.92, ((srgb + 0.055) / 1.055) ** 2.4).mean(axis=1)
    sel = np.ones(len(lin), dtype=bool)
    if mask:
        sel = _pixels(mask)[:, :3].max(axis=1) > 0.2
    if opacity:
        sel = _pixels(opacity)[:, 0] > 0.5
    level = float((lin[sel] ** pow_).mean()) if sel.any() else 0.0
    return (REFERENCE_LEVEL / level if level > 1e-4 else 1.0), f"normalised to {REFERENCE_LEVEL} (level {level:.3f})"


def uv_points(index, mat):
    """Distinct UV points of set `index` on the faces of `mat` (rounded)."""
    import numpy as np
    me = dino.data
    uv = np.zeros(len(me.loops) * 2)
    me.uv_layers[index].data.foreach_get("uv", uv)
    uv = uv.reshape(-1, 2)
    slot = next((i for i, x in enumerate(me.materials) if x == mat), None)
    pm = np.zeros(len(me.polygons), int)
    me.polygons.foreach_get("material_index", pm)
    ls = np.zeros(len(me.polygons), int)
    me.polygons.foreach_get("loop_start", ls)
    lt = np.zeros(len(me.polygons), int)
    me.polygons.foreach_get("loop_total", lt)
    sel = [np.arange(a, a + b) for a, b, m in zip(ls, lt, pm) if m == slot]
    if not sel:
        return []
    pts = np.unique(np.round(uv[np.concatenate(sel)], 4), axis=0)
    return [tuple(p) for p in pts]


def sclera(sc, vecs):
    """The sclera colour: the DinoScleraColorInner vector (linear RGB), else a dark grey."""
    v = vecs.get("DinoScleraColorInner") or vecs.get("ScleraColor")
    if v and max(v[:3]) > 0:
        return (v[0], v[1], v[2], 1.0)
    return (0.1, 0.1, 0.1, 1.0)


def build_eye(nt, bsdf, m, mat):
    """The game's eye from its master's parameters (approximation: the refraction and iris
    depth of the refractive masters become a flat iris on the eyeball surface).

    Baked (MM_Dino_Eye_Refractive_Baked; Simple when it carries a UV1 point): the iris is
    painted into the body texture (IrisColor = the body base). UV1 holds one constant point
    per eyeball (or a small patch), the iris centre on that texture; UV0 is the eyeball's own
    layout centred on 0.5. Inside `Iris UV Radius` of the centre the body texture is sampled at
    UV1 + (UV0 - 0.5) x DinoIrisUVRadius / Iris UV Radius + DinoPupilOffset x DinoIrisUVRadius;
    outside is the sclera colour. When UV0 reaches further than Iris UV Radius and UV1 is one
    constant point per eyeball (the Raptor: 0.358 against 0.2), that window would cover only
    the middle of the eyeball with body scales and sclera around it: the painted eye instead
    wraps the eyeball's hemisphere, DinoIrisUVRadius landing on the UV0 rim (its silhouette)
    along arcsine-spaced angles; the sclera then sits only on the eyeball's back, which shares
    the planar UV0 and is inside the head. Unwrap-patch eyes (Acrocanthosaurus, Xiphactinus)
    are painted per patch and keep the window mapping, as do eyes whose UV0 already ends at
    the window.
    Simple: the same with the iris point from the Pupil Texcoord vector (body texture or a
    dedicated eye texture), rotated by Rotate Eye and mirrored by Flip Eye.
    Texture (MM_Dino_Eye_Refractive_Texture, MM_Umbra_Eye, ...): a dedicated eye texture
    with the iris centred covers the eyeball: sampled at 0.5 + (UV0 - 0.5) / (2 IrisScale),
    flipped by Flip Iris Texture X/Y, clamped at its edge (the sclera)."""
    sc = m.get("scalars", {})
    master = (m.get("master") or "").rsplit("/", 1)[-1]
    iris = next((t for t in m["textures"] if t.get("parameter") == "IrisColor"), None)
    bsdf.inputs["Roughness"].default_value = 0.1
    if iris is None:
        bsdf.inputs["Base Color"].default_value = (0.05, 0.03, 0.02, 1.0)
        print(f"WARNING material {m['name']}: eye master {master} names no IrisColor texture; dark placeholder")
        return f"eye placeholder ({master}: no IrisColor)"

    def uvmap(i):
        n = nt.nodes.new("ShaderNodeUVMap")
        n.uv_map = dino.data.uv_layers[i].name
        return n.outputs[0]

    def vec(op, a, b=None, scale=None):
        n = nt.nodes.new("ShaderNodeVectorMath")
        n.operation = op
        for k, x in enumerate((a, b)):
            if x is None:
                continue
            if isinstance(x, tuple):
                n.inputs[k].default_value = (x[0], x[1], 0.0)
            else:
                nt.links.new(x, n.inputs[k])
        if scale is not None:
            n.inputs["Scale"].default_value = scale
        return n.outputs[1] if op == "LENGTH" else n.outputs[0]

    def image_node(stem, at, repeat=False):
        t = nt.nodes.new("ShaderNodeTexImage")
        t.image = image(stem, False)
        t.label = stem
        # the body texture wraps as in the game (TA_Wrap); an eye texture clamps at its edge
        t.extension = "REPEAT" if repeat else "EXTEND"
        nt.links.new(at, t.inputs[0])
        return t.outputs["Color"]

    vecs = m.get("vectors", {})
    # UV1 marks where the iris sits on the body texture: one point per eyeball (Raptor) or the
    # eyeball unwrapped into a small patch (Acrocanthosaurus, Xiphactinus). An unused set is a
    # constant corner ((0,0) in UE is (0,1) after the V flip); a copy of UV0 is not a patch.
    # Each eyeball may have its own point (Gorilla, GiantTurtle: 2; SpaceWhale: 7, far apart).
    pts = [p for p in (uv_points(1, mat) if len(dino.data.uv_layers) > 1 else [])
           if not (p[0] in (0.0, 1.0) and p[1] in (0.0, 1.0))]
    patch = bool(pts) and (len(pts) <= 8 or (max(p[0] for p in pts) - min(p[0] for p in pts) <= 0.1 and
                                            max(p[1] for p in pts) - min(p[1] for p in pts) <= 0.1))
    # one iris point per eyeball rather than an unwrap patch: the wrap needs a constant anchor
    point = bool(pts) and max(max(p[0] for p in pts) - min(p[0] for p in pts),
                              max(p[1] for p in pts) - min(p[1] for p in pts)) <= 0.005
    own_texture = iris["name"] not in BODY_BASES  # a dedicated eye texture (Bison, Ceratosaurus)
    if master.endswith("_Baked") or (master.endswith("_Simple") and patch):
        iris_r = sc.get("Iris UV Radius", 0.2)
        ratio = sc.get("DinoIrisUVRadius", iris_r) / iris_r
        # The pupil offset moves the lookup on the texture, in units of DinoIrisUVRadius:
        # GrandTortugar's UV1 sits in a corner (0.013, 0.007) and (3.9, -1.95) x 0.0984 lands
        # on its painted eye at (0.40, 0.82) after wrapping; Bison's 10 x 0.5 is a whole
        # number of texture widths (no shift). Fractional part, V sign flipped for glTF.
        off = (sc.get("DinoPupilOffsetU", 0.0), sc.get("DinoPupilOffsetV", 0.0))
        r_tex = sc.get("DinoIrisUVRadius", iris_r)
        shift = ((off[0] * r_tex) % 1.0, (-off[1] * r_tex) % 1.0)
        d = vec("SUBTRACT", uvmap(0), (0.5, 0.5))
        if patch:
            at, where = uvmap(1), f"UV1 ({len(pts)} point(s))"
        elif own_texture:
            at, where = (0.5, 0.5), "the centre of its eye texture"
        else:
            raise SystemExit(f"eye {m['name']} ({master}): no iris position: UV1 is not a small patch "
                             f"({len(pts)} points) and {iris['name']} is the body texture")
        # how far UV0 reaches from centre on this eyeball; past the iris window the window
        # mapping shows the body texture around the painted eye, then sclera across most of
        # the visible front (the Raptor): the painted eye instead wraps the eyeball's
        # hemisphere, arcsine-spaced so the texture's iris radius lands on the UV0 rim
        # (the silhouette); sclera remains only on the hidden back, which shares the planar UV0
        e0 = uv_points(0, mat)
        rim = max(((p[0] - 0.5) ** 2 + (p[1] - 0.5) ** 2 for p in e0), default=0.0) ** 0.5
        if point and rim > iris_r * 1.1:
            # Blender 5.2's Map Range has no arcsine interpolation: t = clamp(r/rim), then
            # texture radius = arcsin(t) x DinoIrisUVRadius x 2/pi (maps rim -> r_tex with
            # equal steps of surface angle)
            t01 = nt.nodes.new("ShaderNodeMapRange")
            t01.inputs[2].default_value = rim
            t01.inputs[5].default_value = True
            nt.links.new(vec("LENGTH", d), t01.inputs[0])
            ang = nt.nodes.new("ShaderNodeMath")
            ang.operation = "ARCSINE"
            nt.links.new(t01.outputs[0], ang.inputs[0])
            rad = nt.nodes.new("ShaderNodeMath")
            rad.operation = "MULTIPLY"
            rad.inputs[1].default_value = r_tex * 2.0 / 3.141592653589793
            nt.links.new(ang.outputs[0], rad.inputs[0])
            scl = nt.nodes.new("ShaderNodeVectorMath")
            scl.operation = "SCALE"
            nt.links.new(vec("NORMALIZE", d), scl.inputs[0])
            nt.links.new(rad.outputs[0], scl.inputs["Scale"])
            colour = image_node(iris["name"], vec("ADD", vec("ADD", scl.outputs[0], shift), at),
                                repeat=not own_texture)
            nt.links.new(colour, bsdf.inputs["Base Color"])
            return (f"eye baked (hemisphere wrap): {iris['name']} at {where}, texture radius "
                    f"{r_tex} over UV0 rim {rim:.3g}, texture shift {tuple(round(x, 3) for x in shift)}")
        look = vec("ADD", vec("SCALE", d, scale=ratio), shift)
        colour = image_node(iris["name"], vec("ADD", at, look) if not isinstance(at, tuple) else vec("ADD", look, at),
                            repeat=not own_texture)
        edge = nt.nodes.new("ShaderNodeMapRange")  # soft limbus
        nt.links.new(vec("LENGTH", d), edge.inputs[0])
        edge.inputs[1].default_value, edge.inputs[2].default_value = iris_r * 0.92, iris_r * 1.04
        mix = nt.nodes.new("ShaderNodeMix")
        mix.data_type = "RGBA"
        nt.links.new(edge.outputs[0], mix.inputs[0])
        nt.links.new(colour, mix.inputs[6])
        mix.inputs[7].default_value = sclera(sc, vecs)
        nt.links.new(mix.outputs[2], bsdf.inputs["Base Color"])
        return f"eye baked: {iris['name']} at {where}, iris radius {iris_r}, ratio {ratio:.3g}, texture shift {tuple(round(x, 3) for x in shift)}"
    if master.endswith("_Simple"):
        # the iris point is the vector Pupil Texcoord (UE UV: on the body texture for Turkey
        # (0.712, 0.299), the centre of a dedicated eye texture for Archelon (0.5, 0.5)),
        # rotated by Rotate Eye (turns) and mirrored by Flip Eye
        pt = vecs.get("Pupil Texcoord")
        if not pt:
            raise SystemExit(f"eye {m['name']} ({master}): no Pupil Texcoord vector and no UV1 iris point")
        iris_r = sc.get("Iris UV Radius", 0.2)
        r = sc.get("DinoIrisUVRadius", iris_r)
        ratio = r / iris_r  # as the baked eye (DinoIrisUVRadius alone shows only the pupil)
        d = vec("SUBTRACT", uvmap(0), (0.5, 0.5))
        rot = nt.nodes.new("ShaderNodeVectorRotate")
        rot.rotation_type = "Z_AXIS"
        rot.inputs["Angle"].default_value = 6.283185307179586 * sc.get("Rotate Eye", 0.0)
        nt.links.new(d, rot.inputs["Vector"])
        flip_u = -1.0 if sc.get("Flip Eye", 0) >= 0.5 else 1.0
        d = vec("MULTIPLY", rot.outputs[0], (flip_u * ratio, ratio))
        colour = image_node(iris["name"], vec("ADD", d, (pt[0], 1.0 - pt[1])), repeat=not own_texture)
        edge = nt.nodes.new("ShaderNodeMapRange")
        nt.links.new(vec("LENGTH", vec("SUBTRACT", uvmap(0), (0.5, 0.5))), edge.inputs[0])
        edge.inputs[1].default_value, edge.inputs[2].default_value = iris_r * 0.92, iris_r * 1.04
        mix = nt.nodes.new("ShaderNodeMix")
        mix.data_type = "RGBA"
        nt.links.new(edge.outputs[0], mix.inputs[0])
        nt.links.new(colour, mix.inputs[6])
        mix.inputs[7].default_value = sclera(sc, vecs)
        nt.links.new(mix.outputs[2], bsdf.inputs["Base Color"])
        return f"eye simple: {iris['name']} at Pupil Texcoord {tuple(round(x, 3) for x in pt[:2])}, scale {ratio:.3g}"
    scale = sc.get("IrisScale", 0.4)
    flip = (-1.0 if sc.get("Flip Iris Texture X", 0) >= 0.5 else 1.0, -1.0 if sc.get("Flip Iris Texture Y", 0) >= 0.5 else 1.0)
    d = vec("SUBTRACT", uvmap(0), (0.5, 0.5))
    d = vec("MULTIPLY", d, (flip[0] / (2 * scale), flip[1] / (2 * scale)))
    colour = image_node(iris["name"], vec("ADD", d, (0.5, 0.5)))
    nt.links.new(colour, bsdf.inputs["Base Color"])
    if "IrisScale" not in sc:
        print(f"WARNING material {m['name']}: {master} has no IrisScale override; master default assumed 0.4")
    return f"eye texture: {iris['name']} on UV0, IrisScale {scale}, flip {flip}"



# every base colour texture of the creature's body and feather materials: an eye whose
# IrisColor is one of these has its iris painted into the body texture
BODY_BASES = {t["name"] for mm in manifest["materials"] if mm["blendMode"] != "eye"
              for t in mm["textures"] if t["role"] == "base"}
body_base = None
for m in manifest["materials"]:
    if m["blendMode"] == "opaque":
        body_base = pick(m["textures"], "base") or body_base

built = []
for m in manifest["materials"]:
    # package and mesh-slot names can differ in case (Argentavis_new_feather_MIC vs
    # Argentavis_new_Feather_MIC); a material that cannot be matched stops the build
    mat = bpy.data.materials.get(m["name"]) or next(
        (x for x in bpy.data.materials if x.name.lower() == m["name"].lower()), None)
    if mat is None:
        # unnamed GLB slots (MaterialSlot_N: CUE4Parse could not resolve the mesh's slots)
        # take their material from the slot array the extractor read from the mesh bytes
        slots = [s.lower() for s in manifest.get("materialSlots") or []]
        if len(set(slots)) != len(slots):
            slots = []  # a material on two slots: which GLB slot index is which is unverified
        for x in dino.data.materials:
            slot = re.fullmatch(r"MaterialSlot_(\d+)(?:\.\d+)?", x.name) if x else None
            if slot and int(slot.group(1)) < len(slots) and slots[int(slot.group(1))] == m["name"].lower():
                x.name = m["name"]
                mat = x
                break
    if mat is None:
        if m["name"].lower() in [s.lower() for s in manifest.get("materialSlots") or []]:
            # in the slot array but drawn by no section of the exported LOD (Spider-Small fur)
            print(f"WARNING material {m['name']}: a slot of the mesh but used by no face; skipped")
            continue
        raise SystemExit(f"material {m['name']} from the manifest is not on the mesh "
                         f"(mesh has {[x.name for x in dino.data.materials]}; slot order from the mesh bytes: "
                         f"{manifest.get('materialSlots') or 'unavailable'})")
    CURRENT_MATERIAL = mat
    mat.use_nodes = True
    nt = mat.node_tree
    nt.nodes.clear()
    out = nt.nodes.new("ShaderNodeOutputMaterial")
    bsdf = nt.nodes.new("ShaderNodeBsdfPrincipled")
    bsdf.inputs["Roughness"].default_value = 0.7
    nt.links.new(bsdf.outputs[0], out.inputs["Surface"])
    texs = m["textures"]
    mode = m["blendMode"]

    if mode == "eye":
        kind = build_eye(nt, bsdf, m, mat)
        built.append((m["name"], kind))
        continue

    opacity = pick(texs, "opacity")
    mask = pick(texs, "regionMask")
    # masked: the base paired with the opacity atlas; opaque: the (greyscale, tintable) base
    # paired with the region mask (Megalodon has both megalodon_D and megalodon_colorize_d)
    base = pick(texs, "base", near=opacity) if mode == "masked" else pick(texs, "base", near=mask)
    if base is None:
        # no texture the master's parameters identify as a base colour (glass, fire cards,
        # unreadable masters): a flat placeholder, reported so it is never mistaken for done
        # effect cards and glass (fire overlays, beams) are not the creature's surface: the
        # placeholder is see-through, so it does not hide or masquerade as skin (Lumina's fire
        # cards read as grey webbing on the legs). Material tagged; set alpha to show it.
        bsdf.inputs["Base Color"].default_value = (0.5, 0.5, 0.5, 1.0)
        bsdf.inputs["Alpha"].default_value = 0.0
        mat.surface_render_method = "DITHERED"
        params = sorted({t.get("parameter") or t["name"] for t in texs if t["role"] != "unused"})
        print(f"WARNING material {m['name']}: no base texture (master {(m.get('master') or '?').rsplit('/', 1)[-1]}, "
              f"textures {params or 'none'}); see-through placeholder")
        mat["ark_placeholder"] = "no base texture (effect/glass); see-through, set Alpha to show"
        built.append((m["name"], "placeholder: no base texture"))
        continue
    normal = pick(texs, "normal", near=base)
    # feathers: atlas cards on UV0; UV2 maps each card back onto the body texture,
    # which is where its colour region is painted
    scalars = m.get("scalars", {})
    # fur/feather masters project the body's region mask through UV2 whether or not the
    # cards have an opacity texture (Andrewsarchus fur reads as opaque; on UV0, its card
    # layout, the mask scattered region colours as noise)
    furry = mode == "masked" or re.search(r"fur|feather", m.get("master") or "", re.I) is not None
    mask_uv = 2 if furry and uv_varies(2, mat) else 0
    # the instance's own ColorizationUVIndex overrides the master's default channel
    # (Jackalope fur: 1; its mesh has no UV2, and UV0 is the fur atlas, which scattered
    # region colours as noise)
    if "ColorizationUVIndex" in scalars:
        want = int(round(scalars["ColorizationUVIndex"]))
        if uv_varies(want, mat):
            mask_uv = want
        else:
            print(f"WARNING material {m['name']}: ColorizationUVIndex {want} names a UV set the mesh does not "
                  f"have or leaves constant; mask on UV{mask_uv}")
    tiling = scalars.get("Tiling", 1.0) if mode == "masked" else 1.0
    # Feather instances name the regions they use as ColorN parameters. When that is
    # exactly a "...tip..." region plus one other (Raptor: feathers + feather tips),
    # the feathers are coloured root -> tip instead of by the projected body mask
    # (inferred: the projected mask does not reproduce the wiki's feather regions there).
    used = sorted(int(k[5:]) for k in scalars if len(k) == 6 and k.startswith("Color") and k[5].isdigit())
    tips = [i for i in used if "tip" in regions.get(i, {}).get("name", "").lower()]
    root_tip = None
    if mode == "masked" and len(used) == 2 and len(tips) == 1:
        root_tip = (next(i for i in used if i != tips[0]), tips[0])

    colorize = nt.nodes.new("ShaderNodeGroup")
    colorize.node_tree = COLORIZE
    colorize.inputs["Pow"].default_value = scalars.get("Base Color Pow", 1.0)
    if "Brightness Factor" in scalars:
        gain, gain_src = scalars["Brightness Factor"], "game Brightness Factor"
    else:
        gain, gain_src = normalized_gain(base, mask if mode == "opaque" else None,
                                         opacity if mode == "masked" else None, colorize.inputs["Pow"].default_value)
    colorize.inputs["Gain"].default_value = gain
    gains[m["name"]] = (round(gain, 3), gain_src)
    nt.links.new(tex_node(nt, base, 0, tiling=tiling).outputs["Color"], colorize.inputs["Base"])
    if root_tip:
        nt.links.new(root_tip_mask(nt, *root_tip), colorize.inputs["Mask"])
    elif mask:
        nt.links.new(tex_node(nt, mask, mask_uv, non_color=True).outputs["Color"], colorize.inputs["Mask"])
    else:
        colorize.inputs["Mask"].default_value = (0, 0, 0, 1)
    nt.links.new(colorize.outputs["Color"], bsdf.inputs["Base Color"])
    if normal:
        nt.links.new(normal_chain(nt, normal, 0, tiling), bsdf.inputs["Normal"])
    if mode == "masked" and opacity:
        op = tex_node(nt, opacity, 0, non_color=True, tiling=tiling)
        nt.links.new(math(nt, "GREATER_THAN", op.outputs["Color"], 0.5), bsdf.inputs["Alpha"])
        mat.surface_render_method = "DITHERED"
    region_src = f"root/tip regions {root_tip}" if root_tip else f"mask {mask} (UV{mask_uv})"
    built.append((m["name"], f"{mode}: base {base}, {region_src}, tiling {tiling}, normal {normal}, opacity {opacity}"))

# ------------------------------------------------------------------ actions

# Make every action self-contained: Blender leaves channels an action does not key at
# whatever the previously played action set, so a clip that keys scale would leak
# into every clip played after it. Each action gets constant rest-pose keys
# (identity in pose space) for every bone channel it does not animate.
REST = {"location": (0.0, 0.0, 0.0), "rotation_quaternion": (1.0, 0.0, 0.0, 0.0), "scale": (1.0, 1.0, 1.0)}
filled = 0
for a in bpy.data.actions:
    bag = a.layers[0].strips[0].channelbags[0]
    have = {(fc.data_path, fc.array_index) for fc in bag.fcurves}
    lo, hi = a.frame_range
    for pb in arm.pose.bones:
        for prop, values in REST.items():
            path = f'pose.bones["{pb.name}"].{prop}'
            for idx, v in enumerate(values):
                if (path, idx) in have:
                    continue
                fc = bag.fcurves.new(path, index=idx, group_name=pb.name)
                fc.keyframe_points.add(2)
                fc.keyframe_points.foreach_set("co", [lo, v, hi, v])
                for kp in fc.keyframe_points:
                    kp.interpolation = "CONSTANT"
                filled += 1
print(f"FILLED {filled} rest channels across {len(bpy.data.actions)} actions")

clips = {c["name"]: c for c in report["clips"]}
# chaining metadata on every action (Object/Action custom properties, readable in the
# Action editor's sidebar and by scripts): what kind of clip it is and how it is meant
# to be combined with others
for a in bpy.data.actions:
    a.use_fake_user = True
    a.use_frame_range = True
    lo, hi = a.frame_range
    a.frame_start, a.frame_end = lo, hi
    is_layer = a.name.endswith(" [layer]")
    c = clips.get(a.name[:-len(" [layer]")] if is_layer else a.name)
    if c is None:
        continue
    base = c.get("additiveBase") or {}
    single_pose = c.get("assetFrames", 0) <= 2
    if is_layer:
        kind = "layer"
        note = (f"NLA layer: put on a track above a full clip with blend mode Combine. Exact over its authored "
                f"base ({base.get('sequence')}), approximate over other poses (Blender applies it in bone space).")
    elif single_pose:
        kind = "pose"
        note = ("Single pose: the game file holds 2 identical frames. The game blends it at runtime rather than "
                "playing it (aim offsets: a 3x3 grid mixed by look direction; blink: faded in and out)."
                + (f" Shown on its authored base ({base.get('sequence')})." if c.get("additive") else ""))
    elif c.get("additive"):
        kind = "additive (pre-combined)"
        note = f"Additive clip shown on its authored base ({base.get('sequence')}); for other bases use the [layer] action" + (
            "" if c.get("layer") else " (mesh-space additives have no layer form: Blender cannot compose them)")
    else:
        kind = "full"
        note = "Complete pose every frame; chain directly (crossfade strips for transitions)"
    a["ark_kind"] = kind
    a["ark_note"] = note
    if c.get("additive"):
        a["ark_additive_space"] = "mesh-space" if base.get("kind") == "AAT_RotationOffsetMeshSpace" else "local-space"
        a["ark_additive_base"] = f"{base.get('sequence')} ({base.get('type')}, frame {base.get('frame')})"
    a["ark_seamless_loop"] = bool(c.get("seamlessLoop") or c.get("loops"))  # repeats without a pop; whether the game loops it is AnimBP logic, not in the clip
    a["ark_root_travel_m"] = c.get("rootTravel", 0.0)
    a["ark_root_motion"] = c.get("rootTravel", 0.0) > 0.25
    a["ark_game_speed"] = c.get("rateScale", 1.0)
    a["ark_game_frames"] = c.get("assetFrames", 0)
    a["ark_codec"] = c.get("codec", "")
    a.use_cyclic = a["ark_seamless_loop"] and kind != "layer"

# the plain standing idle: <X>-Idle, <X>_Idle, <X>_Idle_01 (not Swim-Idle, Torpid-Idle, layers)
_idle = re.compile(r"[-_]idle(?:[-_]?0*1)?$", re.IGNORECASE)
_not_idle = re.compile(r"swim|torpid|fly|sleep|death|water|\[", re.IGNORECASE)
idle = next((a for a in sorted(bpy.data.actions, key=lambda a: len(a.name))
             if _idle.search(a.name) and not _not_idle.search(a.name)), None)
if idle is None:
    idle = next((a for a in sorted(bpy.data.actions, key=lambda a: len(a.name))
                 if "idle" in a.name.lower() and not _not_idle.search(a.name)), bpy.data.actions[0])
    print(f"WARNING no plain Idle clip; opening on {idle.name}")
arm.animation_data.action = idle
if idle.slots:
    arm.animation_data.action_slot = idle.slots[0]
scene = bpy.context.scene
scene.frame_start, scene.frame_end = int(idle.frame_start), int(idle.frame_end)
scene.render.engine = "BLENDER_EEVEE"
scene.view_settings.view_transform = "Standard"

# default light rig: sun 1.5 + grey world 0.12 is the exposure at which the game's
# own Dodo feather Brightness Factor reproduces the wiki reference renders
from mathutils import Vector  # noqa: E402

sun = bpy.data.objects.new("ARK Sun", bpy.data.lights.new("ARK Sun", "SUN"))
sun.data.energy = 1.5
sun.rotation_euler = (0.9, 0.0, 0.8)
scene.collection.objects.link(sun)
world = bpy.data.worlds.new("ARK World")
world.use_nodes = True
world.node_tree.nodes["Background"].inputs[0].default_value = (0.12, 0.12, 0.12, 1)
scene.world = world
# frame the posed (Idle) dino from the front three-quarter, facing its head
scene.frame_set(scene.frame_start)
ev = dino.evaluated_get(bpy.context.evaluated_depsgraph_get())
pts = [ev.matrix_world @ v.co for v in ev.to_mesh().vertices]
ev.to_mesh_clear()
lo = Vector((min(p.x for p in pts), min(p.y for p in pts), min(p.z for p in pts)))
hi = Vector((max(p.x for p in pts), max(p.y for p in pts), max(p.z for p in pts)))
center, size = (lo + hi) / 2, (hi - lo).length
head = find_head(arm)
fwd = (arm.matrix_world @ head.head - arm.matrix_world @ arm.pose.bones[0].head) if head else Vector((1, 0, 0))
fwd.z = 0
fwd.normalize()
view = (fwd * 0.77 + Vector((-fwd.y, fwd.x, 0)) * 0.64).normalized()
cam = bpy.data.objects.new("ARK Camera", bpy.data.cameras.new("ARK Camera"))
cam.data.lens = 50
cam.location = center + view * size * 1.8 + Vector((0, 0, size * 0.25))
cam.rotation_euler = (center - cam.location).to_track_quat("-Z", "Y").to_euler()
scene.render.resolution_x, scene.render.resolution_y = 1920, 1080
scene.collection.objects.link(cam)
scene.camera = cam

out_blend = os.path.join(root, f"{name}.blend")
bpy.ops.wm.save_as_mainfile(filepath=out_blend, relative_remap=True)
for n, desc in built:
    print(f"MATERIAL {n}: {desc}; gain {gains.get(n)}")
print(f"BLEND {out_blend}: {len(bpy.data.actions)} actions, active {idle.name} ({scene.frame_start}-{scene.frame_end}), "
      f"regions on {[i for i in range(6) if dino[f'ark_region_{i}_on']]}")
