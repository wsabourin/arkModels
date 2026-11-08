# Fetch ark.wiki.gg ASA reference images for a dino into output/<name>/reference/.
# python3 fetch_reference.py <output/<name>> <WikiName>
#
# Only ARK: Survival Ascended files are used (<WikiName>_PaintRegion<N>_ASA.png);
# the un-suffixed images are ARK: Survival Evolved and are deliberately ignored.
# New dinos often have no wiki images yet: a missing file is reported, not an error.
# Downloads are cached: an existing file is never re-fetched.
import os
import sys
import urllib.error
import urllib.request

root, wiki_name = sys.argv[1].rstrip("/"), sys.argv[2]
ref = os.path.join(root, "reference")
os.makedirs(ref, exist_ok=True)
UA = {"User-Agent": "arkModels-reference-fetch/0.1"}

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
print(f"reference {wiki_name}: ASA region images {found or 'none'}" + (f", missing {missing}" if missing else ""))
