# Derive masked textures by compositing a mask into the color texture's alpha channel.
#
# ASA's fur atlas ships fully-opaque RGBA; the feather silhouette lives in the
# _OP texture's red channel (verified: 97.4% agreement with the atlas' black
# background). glTF carries alpha inside the baseColorTexture, so compositing it
# here is what makes alphaMode MASK work in every viewer, not just in Blender.
#
# usage: python3 add_alpha.py <textures_dir> <color.png> <mask.png> <out.png>
import sys

from PIL import Image


def main() -> int:
    texdir, color_png, mask_png, out_png = sys.argv[1:5]
    base = f"{texdir}/{color_png}"
    out = f"{texdir}/{out_png}"

    color = Image.open(base).convert("RGBA")
    mask = Image.open(f"{texdir}/{mask_png}").split()[0]  # red channel = opacity
    if mask.size != color.size:
        mask = mask.resize(color.size)
    color.putalpha(mask)
    color.save(out)
    print(f"alpha-composited {out_png} ({color.size[0]}x{color.size[1]})")
    return 0


if __name__ == "__main__":
    sys.exit(main())
