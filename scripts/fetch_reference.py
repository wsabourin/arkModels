# Fetch ark.wiki.gg ASA reference images for a dino into output/<name>/reference/.
# python3 fetch_reference.py <output/<name>> <WikiName> [<OtherCandidate> ...]
#
# Blueprint names are often abbreviations of the wiki name (Therizino -> Therizinosaurus,
# Doed -> Doedicurus, RockDrake -> Rock_Drake): every candidate is tried in order and the
# first that has any ASA image is used. Its name is recorded in reference/wiki_name.txt.
#
# Only ARK: Survival Ascended files are used (<WikiName>_PaintRegion<N>_ASA.png);
# the un-suffixed images are ARK: Survival Evolved and are deliberately ignored.
# New dinos often have no wiki images yet: a missing file is reported, not an error.
# Downloads are cached: an existing file is never re-fetched.
import os
import sys
import urllib.error
import urllib.request

root, candidates = sys.argv[1].rstrip("/"), list(dict.fromkeys(sys.argv[2:]))
ref = os.path.join(root, "reference")
os.makedirs(ref, exist_ok=True)
UA = {"User-Agent": "arkModels-reference-fetch/0.1"}


def fetch(wiki_name):
    found, missing = [], []
    for i in range(6):
        fname = f"{wiki_name}_PaintRegion{i}_ASA.png"
        dest = os.path.join(ref, fname)
        if os.path.exists(dest):
            found.append(i)
            continue
        url = f"https://ark.wiki.gg/wiki/Special:FilePath/{fname}"
        try:
            with urllib.request.urlopen(urllib.request.Request(url, headers=UA), timeout=60) as r:
                if not r.headers.get("Content-Type", "").startswith("image/"):
                    missing.append(i)
                    continue
                data = r.read()
            with open(dest, "wb") as f:
                f.write(data)
            found.append(i)
        except urllib.error.HTTPError:
            missing.append(i)
    return found, missing


tried = []
for name in candidates:
    found, missing = fetch(name)
    if found:
        with open(os.path.join(ref, "wiki_name.txt"), "w") as f:
            f.write(name + "\n")
        print(f"reference {name}: ASA region images {found}" + (f", missing {missing}" if missing else ""))
        break
    tried.append(name)
else:
    print(f"reference: no ASA region images under {', '.join(tried)}")
