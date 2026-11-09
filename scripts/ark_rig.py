# Rig helpers shared by the Blender scripts (imported after adding scripts/ to sys.path).
# Bone names differ per rig (c_head, Cnt_Head_JNT_SKL, Head; the Doedicurus has no head
# bone at all, its jaw and eyes hang off c_neck3), so the head is found by structure.


def _ancestors(bone):
    out = []
    while bone is not None:
        out.append(bone)
        bone = bone.parent
    return out


def find_head(arm):
    """The armature's head bone (a pose bone), or None.

    The head is what carries the jaw and the eyes: the nearest common ancestor of the
    jaw bone and the eye bones (Therizinosaurus: jaw under c_muzzle, eyes under *_ocular,
    both under c_head). Without a jaw or eyes, a bone named exactly like a head
    ("head", "c_head", "Cnt_Head_JNT_SKL"; not head feathers or fins)."""
    bones = arm.data.bones
    lower = {b.name: b.name.lower() for b in bones}
    jaws = [b for b in bones if "jaw" in lower[b.name]]
    eyes = [b for b in bones if "eye" in lower[b.name] and "lid" not in lower[b.name]
            and not any("eye" in lower[a.name] for a in _ancestors(b.parent))]
    markers = jaws[:1] + eyes
    if markers:
        common = set(_ancestors(markers[0].parent))
        for m in markers[1:]:
            common &= set(_ancestors(m.parent))
        if common:
            # deepest common ancestor
            head = max(common, key=lambda b: len(_ancestors(b)))
            if head.parent is not None:  # never the root
                return arm.pose.bones[head.name]
    for b in bones:
        n = lower[b.name]
        parts = n.replace("_", " ").split()
        if "head" in parts or n == "head":
            return arm.pose.bones[b.name]
    return None
