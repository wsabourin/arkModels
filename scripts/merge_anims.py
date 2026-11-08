# Merge a dino's base GLB with all per-clip animation GLBs into one
# <name>_animated.glb: same mesh/skin/textures, plus every clip as a glTF animation.
#
# Pure container surgery: the per-clip files' sampler data is appended to the base
# buffer and its accessors/animations entries spliced into the base JSON, with
# bufferView offsets and channel target nodes remapped (targets resolve by node
# name, which the anim files share with the base skin's joints).
#
# usage: python3 merge_anims.py <output/<name>>
import json
import os
import struct
import sys

GLB_JSON = 0x4E4F534A
GLB_BIN = 0x004E4942


def read_glb(path):
    d = open(path, "rb").read()
    magic, ver, total = struct.unpack_from("<III", d, 0)
    assert (magic, ver) == (0x46546C67, 2), path
    clen, ctype = struct.unpack_from("<II", d, 12)
    assert ctype == GLB_JSON, path
    g = json.loads(d[20:20 + clen].rstrip(b" \x00"))
    blen, btype = struct.unpack_from("<II", d, 20 + clen)
    assert btype == GLB_BIN, path
    return g, d[20 + clen + 8:20 + clen + 8 + blen]


def write_glb(path, g, bin_data):
    json_bytes = json.dumps(g, separators=(",", ":")).encode()
    json_pad = (4 - len(json_bytes) % 4) % 4
    bin_pad = (4 - len(bin_data) % 4) % 4
    json_bytes += b" " * json_pad
    total = 12 + 8 + len(json_bytes) + 8 + len(bin_data) + bin_pad
    with open(path, "wb") as f:
        f.write(struct.pack("<III", 0x46546C67, 2, total))
        f.write(struct.pack("<II", len(json_bytes), GLB_JSON))
        f.write(json_bytes)
        f.write(struct.pack("<II", len(bin_data) + bin_pad, GLB_BIN))
        f.write(bin_data)
        f.write(b"\x00" * bin_pad)


def main() -> int:
    root = sys.argv[1].rstrip("/")
    name = os.path.basename(root)  # output/<name>/ holds <name>.glb
    base_path = os.path.join(root, f"{name}.glb")
    out_path = os.path.join(root, f"{name}_animated.glb")
    anim_dir = os.path.join(root, "anims")

    g, bin_data = read_glb(base_path)
    node_by_name = {}
    for i, n in enumerate(g["nodes"]):
        node_by_name.setdefault(n.get("name"), i)

    files = sorted(f for f in os.listdir(anim_dir) if f.endswith(".glb"))
    # NLA layer forms of local-space additive clips (anims/layers/<clip>.glb, named "<clip> [layer]")
    layer_dir = os.path.join(anim_dir, "layers")
    if os.path.isdir(layer_dir):
        files += sorted(os.path.join("layers", f) for f in os.listdir(layer_dir) if f.endswith(".glb"))
    for f in files:
        ag, abin = read_glb(os.path.join(anim_dir, f))
        view_base = len(g["bufferViews"])
        for bv in ag["bufferViews"]:
            g["bufferViews"].append({"buffer": 0, "byteOffset": len(bin_data) + bv["byteOffset"],
                                     "byteLength": bv["byteLength"]})
        acc_base = len(g["accessors"])
        for acc in ag["accessors"]:
            acc = dict(acc)
            acc["bufferView"] = view_base + acc["bufferView"]
            g["accessors"].append(acc)
        # sampler indices are local to each animation object, so only accessors
        # and node targets need remapping
        an = ag["animations"][0]
        for s in an["samplers"]:
            s["input"] = acc_base + s["input"]
            s["output"] = acc_base + s["output"]
        for ch in an["channels"]:
            bone_node = ag["nodes"][ch["target"]["node"]]
            name = bone_node["name"]
            if name not in node_by_name:
                raise SystemExit(f"{f}: channel target {name!r} not in base nodes")
            ch["target"]["node"] = node_by_name[name]
        g.setdefault("animations", []).append(an)
        bin_data += abin

    g["buffers"][0]["byteLength"] = len(bin_data)
    write_glb(out_path, g, bin_data)
    print(f"merged {len(files)} clips -> {out_path} "
          f"({os.path.getsize(out_path) // 1024 // 1024} MB, "
          f"{len(g['animations'])} animations)")
    return 0


if __name__ == "__main__":
    sys.exit(main())
