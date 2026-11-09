# Candidate ark.wiki.gg names for a dino, most likely first, one per line.
# python3 wiki_candidates.py <manifest.json> <BP name>
# Blueprint names are often abbreviations; the creature's folder is usually the full name
# (Therizino -> Therizinosaurus, Doed -> Doedicurus), and wiki files use "_" between words
# (RockDrake -> Rock_Drake).
import json
import re
import sys

m = json.load(open(sys.argv[1]))["manifest"]
folder = m["CharacterBp"].rsplit("/", 2)[-2]
seen = []
for n in (sys.argv[2], folder):
    for c in (n, re.sub(r"(?<=[a-z])(?=[A-Z])", "_", n)):
        if c not in seen:
            seen.append(c)
print("\n".join(seen))
