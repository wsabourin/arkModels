# bind full-res base-color textures to the raptor materials, save, render a preview
# blender -b --python bind_textures.py -- <blend> <textures_dir> <preview_png|->
import os
import sys

import bpy

args = sys.argv[sys.argv.index("--") + 1:]
blend, texdir, preview = args[0], args[1], args[2] if len(args) > 2 else "-"

bpy.ops.wm.open_mainfile(filepath=blend)

# material slot (from the mesh's recovered materials) -> base-color texture
BIND = {
    "Raptor_colorized_new_MIC": "Raptor_colorized_D.png",  # body
    "Raptor_new_Feather_MIC": "Raptor_Fur_Atlas_D.png",    # feather crest
    # MI_Raptor_Eye_Refractive: procedural refractive eye, no diffuse map
}

for mat_name, png in BIND.items():
    mat = bpy.data.materials.get(mat_name)
    if mat is None:
        print(f"MISSING MATERIAL {mat_name}")
        continue
    # absolute at load time; make_paths_relative below rewrites to //textures/... so the
    # .blend finds its textures no matter which directory it is opened from
    path = os.path.abspath(os.path.join(texdir, png))
    img = bpy.data.images.load(path)
    mat.use_nodes = True
    nt = mat.node_tree
    nt.nodes.clear()
    out = nt.nodes.new("ShaderNodeOutputMaterial")
    bsdf = nt.nodes.new("ShaderNodeBsdfPrincipled")
    tex = nt.nodes.new("ShaderNodeTexImage")
    tex.image = img
    tex.image.colorspace_settings.name = "sRGB"
    nt.links.new(tex.outputs["Color"], bsdf.inputs["Base Color"])
    nt.links.new(bsdf.outputs["BSDF"], out.inputs["Surface"])
    print(f"BOUND {mat_name} <- {png} ({img.size[0]}x{img.size[1]})")

if preview != "-":
    scene = bpy.context.scene
    scene.render.engine = "BLENDER_WORKBENCH"
    scene.display.shading.light = "FLAT"
    scene.display.shading.color_type = "TEXTURE"
    scene.display.shading.show_shadows = False
    # frame the raptor from the side
    cam_data = bpy.data.cameras.new("Cam")
    cam_data.lens = 32
    cam = bpy.data.objects.new("Cam", cam_data)
    scene.collection.objects.link(cam)
    scene.camera = cam
    import math
    import mathutils
    cam.location = mathutils.Vector((3.0, 0.0, 0.85))
    cam.rotation_euler = (math.radians(90), 0, math.radians(90))
    scene.render.resolution_x = 900
    scene.render.resolution_y = 900
    scene.render.filepath = preview
    bpy.ops.render.render(write_still=True)
    print(f"preview -> {preview}")

# keep image paths relative to the .blend (//textures/...) so the pair is portable
bpy.ops.file.make_paths_relative()
bpy.ops.wm.save_as_mainfile(filepath=blend)
print(f"saved {blend}")

# self-contained textured GLB alongside the .blend
glb = os.path.splitext(blend)[0] + ".glb"
bpy.ops.export_scene.gltf(filepath=glb, export_format="GLB", export_image_format="AUTO")
print(f"textured glb -> {glb}")
