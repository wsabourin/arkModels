# ARK Dino Colors: a sidebar panel (View3D > Sidebar > ARK) for the colour
# regions of a dino blend built by arkModels' scripts/build_blend.py.
#
# The blend stores everything on the dino's mesh object, so this add-on holds
# no data of its own and the blend works without it:
#   ark_colors_json          region names + the game's allowed colours (id, name, linear RGB)
#   ark_region_<i>_color     linear RGB read by the shader (Attribute node, Object)
#   ark_region_<i>_on        0/1, off = base colour only
#   ark_region_<i>_strength  0..1
#   ark_tint_mode            0 multiply, 1 overlay, 2 colour
#   ark_base_brightness      exposure multiplier
import json
import random

import bpy
import bpy.utils.previews
from bpy.app.handlers import persistent

REGIONS = 6
_icons = None


def dino_object(context):
    """The dino mesh for the active object: itself, or the mesh skinned to the active armature."""
    obj = context.active_object
    if obj is None:
        return None
    if "ark_colors_json" in obj:
        return obj
    for child in getattr(obj, "children", []):
        if "ark_colors_json" in child:
            return child
    if obj.parent and "ark_colors_json" in obj.parent:
        return obj.parent
    return None


def color_data(obj):
    try:
        return json.loads(obj["ark_colors_json"])
    except (KeyError, ValueError):
        return {"regions": [], "unused": list(range(REGIONS))}


def region_info(obj, index):
    return next((r for r in color_data(obj)["regions"] if r["index"] == index), None)


def to_srgb(c):
    return c * 12.92 if c <= 0.0031308 else 1.055 * (c ** (1 / 2.4)) - 0.055


def swatch(entry):
    """Preview icon filled with the colour (display-referred)."""
    key = f"ark_{entry['id']}"
    if key not in _icons:
        icon = _icons.new(key)
        icon.icon_size = (16, 16)
        r, g, b = (min(1.0, to_srgb(min(1.0, v))) for v in entry["linear"])
        icon.icon_pixels_float = [r, g, b, 1.0] * 256
    return _icons[key].icon_id


def game_default(info):
    """The game's own undyed colour for a region (material ColorN), as a palette-like entry."""
    lin = info.get("defaultLinear") if info else None
    return {"id": f"default{info['index']}", "name": "Game default", "linear": lin} if lin else None


def current_entry(obj, index):
    info = region_info(obj, index)
    if not info:
        return None
    col = list(obj[f"ark_region_{index}_color"])
    same = lambda e: all(abs(a - b) < 1e-4 for a, b in zip(e["linear"], col))
    gd = game_default(info)
    if gd and same(gd):
        return gd
    return next((e for e in info["palette"] if same(e)), None)


def apply_entry(obj, index, entry):
    obj[f"ark_region_{index}_color"] = list(entry["linear"])
    obj[f"ark_region_{index}_on"] = 1.0
    obj.update_tag()


# ------------------------------------------------------------------ timeline sync
#
# Each clip is its own action with its own frame range. Blender's scene range does
# not follow the active action, so a shorter clip would sit still for the rest of
# the range and a longer one would be cut off. While enabled, switching the dino's
# action resets the scene range to that clip.


def _sync_range(scene):
    if not scene.get("ark_sync_range", 1):
        return
    for obj in scene.objects:
        if "ark_colors_json" not in obj:
            continue
        arm = obj.find_armature()
        act = arm and arm.animation_data and arm.animation_data.action
        if act is None or scene.get("ark_last_action") == act.name:
            continue
        lo, hi = act.frame_range
        scene["ark_last_action"] = act.name
        scene.frame_start, scene.frame_end = int(round(lo)), int(round(hi))
        if not scene.frame_start <= scene.frame_current <= scene.frame_end:
            scene.frame_current = scene.frame_start


@persistent
def _on_depsgraph(scene, depsgraph=None):
    _sync_range(scene)


# ------------------------------------------------------------------ operators


class ARK_OT_set_region_color(bpy.types.Operator):
    """Set this region to one of the game's allowed colours"""
    bl_idname = "ark.set_region_color"
    bl_label = "Set Region Colour"
    bl_options = {"REGISTER", "UNDO"}

    region: bpy.props.IntProperty(min=0, max=REGIONS - 1)
    color_id: bpy.props.IntProperty()  # -1 = the game's default colour for the region

    def execute(self, context):
        obj = dino_object(context)
        info = obj and region_info(obj, self.region)
        entry = (game_default(info) if self.color_id == -1 else
                 info and next((e for e in info["palette"] if e["id"] == self.color_id), None))
        if not entry:
            self.report({"ERROR"}, f"colour {self.color_id} is not allowed for region {self.region}")
            return {"CANCELLED"}
        apply_entry(obj, self.region, entry)
        return {"FINISHED"}


class ARK_OT_reset_colors(bpy.types.Operator):
    """Restore every region to the game's default (undyed) colour"""
    bl_idname = "ark.reset_colors"
    bl_label = "Reset to Defaults"
    bl_options = {"REGISTER", "UNDO"}

    def execute(self, context):
        obj = dino_object(context)
        data = color_data(obj)
        for i in range(REGIONS):
            info = region_info(obj, i)
            entry = game_default(info) or (info and next((e for e in info["palette"] if e["id"] == info.get("default")), None))
            if entry:
                apply_entry(obj, i, entry)
            else:
                obj[f"ark_region_{i}_on"] = 0.0
            obj[f"ark_region_{i}_strength"] = 1.0
        obj["ark_tint_mode"] = 0.0
        obj["ark_base_brightness"] = 1.0
        obj.update_tag()
        return {"FINISHED"}


class ARK_OT_randomize_colors(bpy.types.Operator):
    """Pick a random allowed colour for every defined region, like a wild spawn"""
    bl_idname = "ark.randomize_colors"
    bl_label = "Randomize"
    bl_options = {"REGISTER", "UNDO"}

    def execute(self, context):
        obj = dino_object(context)
        for info in color_data(obj)["regions"]:
            if info["palette"]:
                apply_entry(obj, info["index"], random.choice(info["palette"]))
        return {"FINISHED"}


# ------------------------------------------------------------------ menus + panel


def _make_palette_menu(index):
    def draw(self, context):
        obj = dino_object(context)
        info = obj and region_info(obj, index)
        if not info:
            self.layout.label(text="Region not used by this dino")
            return
        col = self.layout.column()
        gd = game_default(info)
        if gd:
            op = col.operator(ARK_OT_set_region_color.bl_idname, text="Game default", icon_value=swatch(gd))
            op.region, op.color_id = index, -1
            col.separator()
        for e in info["palette"]:
            op = col.operator(ARK_OT_set_region_color.bl_idname, text=f"{e['id']:>3}  {e['name']}", icon_value=swatch(e))
            op.region, op.color_id = index, e["id"]

    return type(f"ARK_MT_region_{index}_palette", (bpy.types.Menu,),
                {"bl_idname": f"ARK_MT_region_{index}_palette", "bl_label": f"Region {index} Colours", "draw": draw})


PALETTE_MENUS = [_make_palette_menu(i) for i in range(REGIONS)]


class ARK_PT_colors(bpy.types.Panel):
    bl_label = "ARK Dino Colors"
    bl_space_type = "VIEW_3D"
    bl_region_type = "UI"
    bl_category = "ARK"

    @classmethod
    def poll(cls, context):
        return dino_object(context) is not None

    def draw(self, context):
        obj = dino_object(context)
        data = color_data(obj)
        layout = self.layout
        layout.label(text=f"{obj.get('ark_dino', obj.name)}  ·  {str(data.get('colorSet') or '').split('/')[-1]}")
        row = layout.row(align=True)
        row.operator(ARK_OT_randomize_colors.bl_idname, icon="FILE_REFRESH")
        row.operator(ARK_OT_reset_colors.bl_idname, icon="LOOP_BACK")

        for i in range(REGIONS):
            info = region_info(obj, i)
            box = layout.box()
            head = box.row()
            if not info:
                head.label(text=f"Region {i}: unused (base colour)", icon="BLANK1")
                continue
            head.prop(obj, f'["ark_region_{i}_on"]', text=f"Region {i}: {info['name']}", slider=True)
            entry = current_entry(obj, i)
            row = box.row(align=True)
            row.prop(obj, f'["ark_region_{i}_color"]', text="")
            row.menu(PALETTE_MENUS[i].bl_idname, text=f"{entry['id']} {entry['name']}" if entry else "Custom",
                     icon_value=swatch(entry) if entry else 0)
            box.prop(obj, f'["ark_region_{i}_strength"]', text="Strength", slider=True)

        box = layout.box()
        box.label(text="Animation")
        arm = obj.find_armature()
        act = arm and arm.animation_data and arm.animation_data.action
        box.label(text=f"Clip: {act.name if act else '-'}  ({int(act.frame_range[0])}-{int(act.frame_range[1])})" if act else "Clip: -")
        if act and "ark_kind" in act:
            col = box.column(align=True)
            col.label(text=f"Kind: {act['ark_kind']}" + (f", {act['ark_additive_space']}" if "ark_additive_space" in act else ""))
            if "ark_additive_base" in act:
                col.label(text=f"Base: {act['ark_additive_base']}")
            col.label(text=f"Seamless loop: {'yes' if act.get('ark_seamless_loop') else 'no'}   Root motion: "
                           f"{'yes' if act.get('ark_root_motion') else 'no'} ({act.get('ark_root_travel_m', 0):.2f} m)   "
                           f"Game speed: x{act.get('ark_game_speed', 1):g}")
        box.prop(context.scene, '["ark_sync_range"]', text="Timeline follows clip")

        box = layout.box()
        box.label(text="Shader")
        box.prop(obj, '["ark_tint_mode"]', text="Mode (0 mul, 1 overlay, 2 colour)")
        box.prop(obj, '["ark_base_brightness"]', text="Base brightness")


CLASSES = [ARK_OT_set_region_color, ARK_OT_reset_colors, ARK_OT_randomize_colors, *PALETTE_MENUS, ARK_PT_colors]


def register():
    global _icons
    _icons = bpy.utils.previews.new()
    for c in CLASSES:
        bpy.utils.register_class(c)
    bpy.app.handlers.depsgraph_update_post.append(_on_depsgraph)


def unregister():
    global _icons
    if _on_depsgraph in bpy.app.handlers.depsgraph_update_post:
        bpy.app.handlers.depsgraph_update_post.remove(_on_depsgraph)
    for c in reversed(CLASSES):
        bpy.utils.unregister_class(c)
    bpy.utils.previews.remove(_icons)
    _icons = None
