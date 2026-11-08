# bind full-res textures to the raptor materials, save, re-export GLB, render a preview
# blender -b --python bind_textures.py -- <blend> <textures_dir> <preview_png|->
import os
import sys

import bpy

args = sys.argv[sys.argv.index("--") + 1:]
blend, texdir, preview = args[0], args[1], args[2] if len(args) > 2 else "-"

bpy.ops.wm.open_mainfile(filepath=blend)

# material slot (from the mesh's recovered materials) -> (base-color texture, blend method)
# the feather texture carries the _OP opacity mask composited into alpha (see add_alpha.py);
# CLIP is the game's masked blending and maps to glTF alphaMode MASK
BIND = {
    "Raptor_colorized_new_MIC": ("Raptor_colorized_D.png", "OPAQUE"),      # body
    "Raptor_new_Feather_MIC": ("Raptor_Fur_Atlas_D_masked.png", "CLIP"),   # feather crest/tail
    # MI_Raptor_Eye_Refractive: procedural refractive eye, no diffuse map
}


def load_image(path):
    """Reuse an already-loaded datablock for the same file across re-runs."""
    abs_path = os.path.abspath(path)
    for img in bpy.data.images:
        if img.filepath and bpy.path.abspath(img.filepath) == abs_path:
            return img
    return bpy.data.images.load(abs_path)


for mat_name, (png, blend_method) in BIND.items():
    mat = bpy.data.materials.get(mat_name)
    if mat is None:
        print(f"MISSING MATERIAL {mat_name}")
        continue
    img = load_image(os.path.join(texdir, png))
    mat.use_nodes = True
    nt = mat.node_tree
    nt.nodes.clear()
    out = nt.nodes.new("ShaderNodeOutputMaterial")
    bsdf = nt.nodes.new("ShaderNodeBsdfPrincipled")
    tex = nt.nodes.new("ShaderNodeTexImage")
    tex.image = img
    tex.image.colorspace_settings.name = "sRGB"
    nt.links.new(tex.outputs["Color"], bsdf.inputs["Base Color"])
    if blend_method != "OPAQUE":
        # explicit threshold node: the 5.x glTF exporter detects MASK from the node
        # graph (X > cutoff), and Blender 5 remaps material blend_method off CLIP
        clip = nt.nodes.new("ShaderNodeMath")
        clip.operation = "GREATER_THAN"
        clip.inputs[1].default_value = 0.5
        nt.links.new(tex.outputs["Alpha"], clip.inputs[0])
        nt.links.new(clip.outputs[0], bsdf.inputs["Alpha"])
    nt.links.new(bsdf.outputs["BSDF"], out.inputs["Surface"])
    mat.blend_method = blend_method
    print(f"BOUND {mat_name} <- {png} ({img.size[0]}x{img.size[1]}) blend={blend_method}")

if preview != "-":
    scene = bpy.context.scene
    scene.render.engine = "BLENDER_WORKBENCH"
    scene.display.shading.light = "FLAT"
    scene.display.shading.color_type = "TEXTURE"
    scene.display.shading.show_shadows = False
    # frame the raptor from the side
    import math

    import mathutils
    cam_data = bpy.data.cameras.new("Cam")
    cam_data.lens = 32
    cam = bpy.data.objects.new("Cam", cam_data)
    scene.collection.objects.link(cam)
    scene.camera = cam
    cam.location = mathutils.Vector((3.0, 0.0, 0.85))
    cam.rotation_euler = (math.radians(90), 0, math.radians(90))
    scene.render.resolution_x = 900
    scene.render.resolution_y = 900
    scene.render.filepath = preview
    bpy.ops.render.render(write_still=True)
    print(f"preview -> {preview}")

# keep image paths relative to the .blend (//textures/...) so the pair is portable
bpy.ops.outliner.orphans_purge(do_local_ids=True, do_linked_ids=True, do_recursive=True)
bpy.ops.file.make_paths_relative()
bpy.ops.wm.save_as_mainfile(filepath=blend)
print(f"saved {blend}")

# self-contained textured GLB alongside the .blend
glb = os.path.splitext(blend)[0] + ".glb"
bpy.ops.export_scene.gltf(filepath=glb, export_format="GLB", export_image_format="AUTO")
print(f"textured glb -> {glb}")
