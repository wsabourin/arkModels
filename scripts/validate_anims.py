# structural + byte-level validation for the extracted animation GLBs
# python3 validate_anims.py <output/<name>>   (expects <name>.glb, anims/*.glb, json/<name>_report.json)
#
# Guards the bugs found in development: unset accessor bufferView indices, NUL-padded
# JSON chunks, scale rows not written as VEC3, non-monotonic sampler times, and
# — the one that crumpled every rig — inverse bind matrices that disagree with the
# file's own joint-node rest transforms (Blender derives armature rest from IBMs and
# converts animation keys against node TRS; any mismatch deforms around wrong pivots).
import json
import math
import os
import struct
import sys

import numpy as np

COMP = {5120: ("b", 1), 5121: ("B", 1), 5122: ("h", 2), 5123: ("H", 2), 5125: ("I", 4), 5126: ("f", 4)}
NCOMP = {"SCALAR": 1, "VEC2": 2, "VEC3": 3, "VEC4": 4, "MAT4": 16}


def parse(path):
    d = open(path, "rb").read()
    magic, ver, total = struct.unpack_from("<III", d, 0)
    assert (magic, ver) == (0x46546C67, 2), path
    clen = struct.unpack_from("<I", d, 12)[0]
    g = json.loads(d[20:20 + clen].rstrip(b" \x00"))
    btype = struct.unpack_from("<I", d, 20 + clen + 4)[0]
    blen = struct.unpack_from("<I", d, 20 + clen)[0]
    assert btype == 0x004E4942, path
    assert 20 + clen + 8 + blen == len(d) == total, f"{path}: chunk sizes vs file length"
    return d, g, 20 + clen + 8


def acc(d, g, bin_off, i):
    a = g["accessors"][i]
    bv = g["bufferViews"][a["bufferView"]]
    fmt, size = COMP[a["componentType"]]
    n = NCOMP[a["type"]] * a["count"]
    off = bin_off + bv["byteOffset"] + a.get("byteOffset", 0)
    assert off + n * size <= len(d), "accessor read past end of file"
    return struct.unpack_from(f"<{n}{fmt}", d, off)


def trs_np(T, R, S):
    x, y, z, w = R
    M = np.array([
        [1 - 2 * (y * y + z * z), 2 * (x * y - z * w), 2 * (x * z + y * w), 0.0],
        [2 * (x * y + z * w), 1 - 2 * (x * x + z * z), 2 * (y * z - x * w), 0.0],
        [2 * (x * z - y * w), 2 * (y * z + x * w), 1 - 2 * (x * x + y * y), 0.0],
        [0.0, 0.0, 0.0, 1.0],
    ]) @ np.diag([S[0], S[1], S[2], 1.0])
    M[:3, 3] = T
    return M


def world_fn(g):
    nodes = g["nodes"]
    parent = {i: None for i in range(len(nodes))}

    def walk(nid):
        for c in nodes[nid].get("children", []):
            parent[c] = nid
            walk(c)

    for r in g["scenes"][0]["nodes"]:
        walk(r)

    def world(nid):
        chain = []
        n = nid
        while n is not None:
            chain.append(n)
            n = parent[n]
        M = np.eye(4)
        for n in reversed(chain):
            nd = nodes[n]
            M = M @ trs_np(nd.get("translation", [0, 0, 0]),
                           nd.get("rotation", [0, 0, 0, 1]),
                           nd.get("scale", [1, 1, 1]))
        return M

    return world


def check_ibm_consistent(d, g, bin_off, tag):
    """IBM[j] must be the inverse of joint j's world rest transform."""
    sk = g["skins"][0]
    world = world_fn(g)
    ibm = acc(d, g, bin_off, sk["inverseBindMatrices"])
    for j, ni in enumerate(sk["joints"]):
        want = np.linalg.inv(world(ni)).T.reshape(16)
        got = np.array(ibm[j * 16:(j + 1) * 16])
        err = np.abs(want - got).max()
        assert err < 1e-4, f"{tag}: IBM[{j}] ({g['nodes'][ni].get('name')}) off by {err} from node rest chain"


def main() -> int:
    root = sys.argv[1]
    name = os.path.basename(root.rstrip("/"))
    bd, bg, bb = parse(os.path.join(root, f"{name}.glb"))
    bsk = bg["skins"][0]
    base_names = [bg["nodes"][j]["name"] for j in bsk["joints"]]
    base_trs = {bg["nodes"][j]["name"]: (bg["nodes"][j].get("translation", [0, 0, 0]),
                                         bg["nodes"][j].get("rotation", [0, 0, 0, 1]))
                for j in bsk["joints"]}
    check_ibm_consistent(bd, bg, bb, f"{name}.glb")
    report = {c["name"]: c for c in json.load(open(os.path.join(root, "json", f"{name}_report.json")))["clips"]}

    counts = {"translation": 0, "rotation": 0, "scale": 0}
    nfiles = 0
    for f in sorted(os.listdir(os.path.join(root, "anims"))):
        if not f.endswith(".glb"):
            continue
        d, g, b = parse(os.path.join(root, "anims", f))

        # the degenerate scaffold must be exactly what the writer emits
        prim = g["meshes"][0]["primitives"][0]
        assert acc(d, g, b, prim["indices"]) == (0, 1, 2), f
        assert acc(d, g, b, prim["attributes"]["POSITION"]) == (0.0,) * 9, f
        assert acc(d, g, b, prim["attributes"]["JOINTS_0"]) == (0,) * 12, f

        # skin interchangeable with the base mesh's: same joint order, same rest,
        # and bind matrices consistent with this file's own node transforms
        sk = g["skins"][0]
        assert [g["nodes"][j]["name"] for j in sk["joints"]] == base_names, f"{f}: joint order"
        for j in sk["joints"]:
            nd = g["nodes"][j]
            bt, br = base_trs[nd["name"]]
            # the base GLB round-trips through Blender (textures phase), so compare
            # rotations as angles and translations with float32 round-trip slack;
            # q and -q are the same rotation
            assert max(abs(a - b) for a, b in zip(nd.get("translation", [0, 0, 0]), bt)) < 1e-4, f"{f}: {nd['name']} rest T drift"
            ar = nd.get("rotation", [0, 0, 0, 1])
            dot = abs(sum(x * y for x, y in zip(ar, br)))
            drift = 2 * math.degrees(math.acos(min(1.0, dot)))
            assert drift < 0.1, f"{f}: {nd['name']} rest R drift {drift:.3f} deg"
        check_ibm_consistent(d, g, b, f)

        an = g["animations"][0]
        assert an["name"] == f[:-4], f
        for ch in an["channels"]:
            s = an["samplers"][ch["sampler"]]
            path = ch["target"]["path"]
            assert g["nodes"][ch["target"]["node"]]["name"] in base_names, f"{f}: channel targets unknown bone"
            ti = acc(d, g, b, s["input"])
            typ = g["accessors"][s["output"]]["type"]
            comp = NCOMP[typ]
            out = acc(d, g, b, s["output"])
            assert len(ti) * comp == len(out) and len(ti) >= 1, f"{f}: {path} counts"
            assert all(bt > at for at, bt in zip(ti, ti[1:])), f"{f}: times not strictly increasing"
            assert abs(ti[0]) < 1e-5, f"{f}: times start"
            if len(ti) > 2:
                clip = report[f[:-4]]
                assert abs(ti[-1] - clip.get("playbackDuration", clip["duration"])) < 0.02, f"{f}: times end vs report playback duration"
                if "assetFrames" in clip:
                    # one key per asset frame (looping ACL clips get their dropped wrap frame back)
                    assert len(ti) == clip["assetFrames"], \
                        f"{f}: {len(ti)} keys for an asset of {clip['assetFrames']} frames"
            rows = [out[i * comp:(i + 1) * comp] for i in range(len(ti))]
            if path == "rotation":
                assert typ == "VEC4", f
                assert all(abs(math.sqrt(sum(v * v for v in r)) - 1) < 0.05 for r in rows), f"{f}: not unit quats"
            else:  # translation and scale are VEC3 per the glTF spec
                assert typ == "VEC3", f"{f}: {path} must be VEC3, got {typ}"
            counts[path] += 1
        nfiles += 1

    assert nfiles == len(report), f"{nfiles} files vs {len(report)} report entries"
    print(f"{nfiles} anim GLBs pass: scaffold bytes, joint order + rest match base, "
          f"IBM == inverse rest chain (base and anims), "
          f"times monotonic 0..duration, {counts['translation']} translation / "
          f"{counts['rotation']} rotation / {counts['scale']} scale channels")
    return 0


if __name__ == "__main__":
    sys.exit(main())
