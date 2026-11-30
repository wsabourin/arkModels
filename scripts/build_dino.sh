#!/usr/bin/env bash
# One command: ARK: Survival Ascended dino -> output/<name>/ (evidence) + <name>.blend
#
#   scripts/build_dino.sh <Dino> [--wiki <WikiName>] [--keep]
#
#   <Dino>      name as in <Dino>_Character_BP ("Raptor", "Dodo"), or a Character BP path
#   --wiki      ark.wiki.gg page/file name when it differs from <Dino> (reference images)
#   --keep      do not wipe output/<name>/ first (default: fresh extraction; reference/ is always kept)
#
# Steps (stops at the first failure):
#   1 build the extractor      5 fetch wiki references (ASA only; missing is not an error)
#   2 extract                  6 assemble <name>.blend
#   3 validate clip GLBs       7 blend gates (textures, motion, leaks, extent, aim, colours)
#   4 merge clips              8 previews: region renders vs wiki, colours, clip contact sheet
#
# env: BLENDER (default ~/Apps/blender-5.2.3-linux-x64/blender), ARK_GAME_DIR, DOTNET_ROOT
set -euo pipefail

ROOT="$(cd "$(dirname "$0")/.." && pwd)"
BLENDER="${BLENDER:-$HOME/Apps/blender-5.2.3-linux-x64/blender}"
export PATH="$HOME/.dotnet:$PATH"

source "$ROOT/scripts/game_dir.sh"
ark_resolve_game_dir || exit 2
echo "game dir: $ARK_GAME_DIR"

DINO=""; WIKI=""; WIKI_GIVEN=""; KEEP=0
while [[ $# -gt 0 ]]; do
  case "$1" in
    --wiki) WIKI="$2"; WIKI_GIVEN=1; shift 2 ;;
    --keep) KEEP=1; shift ;;
    -h|--help) sed -n '2,20p' "$0"; exit 0 ;;
    *) DINO="$1"; shift ;;
  esac
done
[[ -n "$DINO" ]] || { sed -n '2,12p' "$0"; exit 2; }
[[ -x "$BLENDER" ]] || { echo "Blender not found at $BLENDER (set BLENDER=...)"; exit 2; }
WIKI="${WIKI:-$(basename "$DINO" | sed 's/_Character_BP.*$//')}"

step() { printf '\n== %s\n' "$*"; }
fail() { printf '\nFAILED: %s\n' "$*"; exit 1; }
blender() { "$BLENDER" -b "$@" 2>&1; }

step "1/8 build extractor"
# ARK_SKIP_BUILD=1: the caller (batch_build.py) built it once and checked for errors;
# parallel builds must not rebuild the same project concurrently
if [[ "${ARK_SKIP_BUILD:-}" == 1 ]]; then echo "skipped (built by the caller)"; else
out=$(cd "$ROOT/tools/ArkExtractor" && dotnet build -c Release 2>&1) || { echo "$out" | tail -20; fail "dotnet build"; }
if grep -q "error CS" <<<"$out"; then grep "error CS" <<<"$out" | sort -u; fail "compile errors (a stale binary must never run)"; fi
echo "ok"
fi
# the built DLL directly: no per-call project check, safe to run concurrently
EXTRACTOR=$(ls "$ROOT"/tools/ArkExtractor/bin/Release/net*/ArkExtractor.dll | head -1)
ark() { (cd "$ROOT/tools/ArkExtractor" && dotnet "$EXTRACTOR" "$@"); }

step "2/8 discover + extract $DINO"
disc=$(ark discover "$DINO" 2>&1) || { echo "$disc" | tail -5; fail "discovery"; }
NAME=$(python3 -c 'import json,sys; t=sys.stdin.read(); print(json.loads(t[t.index("{"):])["name"])' <<<"$disc") || fail "could not read the discovered name"
OUT="$ROOT/output/$NAME"
if [[ $KEEP -eq 0 && -d "$OUT" ]]; then
  find "$OUT" -mindepth 1 -maxdepth 1 ! -name reference -exec rm -rf {} +
fi
log=$(ARK_OUT_DIR="$ROOT/output" ark extract "$DINO" 2>&1 | tr '\r' '\n') || {
  echo "$OUT/extract.log (full log)"; mkdir -p "$OUT"; echo "$log" > "$OUT/extract.log"
  grep -oE "ERROR: .*|export failed.*|Could not read (SkeletalMesh|Texture2D|AnimSequence).*" <<<"$log" | head -8
  fail "extract"; }
mkdir -p "$OUT"; echo "$log" > "$OUT/extract.log"
grep -E "^discovered|^colors|^mesh ->|^textures ->|^animations ->|^  discover:|^  colors:" <<<"$log" || true
[[ -f "$OUT/$NAME.glb" ]] || fail "no mesh GLB produced"
python3 -c 'import json,sys; sys.exit(0 if json.load(open(sys.argv[1]))["clips"] else 1)' "$OUT/json/${NAME}_report.json" \
  || fail "no animation clips extracted (discovery found none for this skeleton; see extract.log)"
python3 - "$OUT/json/${NAME}_report.json" <<'EOF' || fail "suspect clips (see above)"
import json, sys
r = json.load(open(sys.argv[1]))
bad = {c["name"]: c["suspect"] for c in r["clips"] if c.get("suspect")}
bad.update(r.get("crossClipSuspects") or {})
for n, why in (r.get("reviewNotes") or {}).items():
    print(f"  review {n}: {why}")
for n, why in bad.items():
    print(f"  SUSPECT {n}: {why}")
sys.exit(1 if bad else 0)
EOF

step "3/8 validate clip GLBs"
python3 "$ROOT/scripts/validate_anims.py" "$OUT" || fail "validate_anims"

step "4/8 merge clips"
python3 "$ROOT/scripts/merge_anims.py" "$OUT" || fail "merge_anims"

step "5/8 wiki references (ASA only)"
# candidates: --wiki if given; else the BP name, the creature's folder name (usually the full
# name: Therizino -> Therizinosaurus), and both with CamelCase split by "_" (Rock_Drake)
if [[ -n "$WIKI_GIVEN" ]]; then CANDS=("$WIKI"); else
  mapfile -t CANDS < <(python3 "$ROOT/scripts/wiki_candidates.py" "$OUT/json/${NAME}_manifest.json" "$WIKI")
fi
python3 "$ROOT/scripts/fetch_reference.py" "$OUT" "${CANDS[@]}" || echo "  (reference fetch failed; continuing without wiki comparison)"
if [[ -f "$OUT/reference/wiki_name.txt" ]]; then WIKI=$(head -1 "$OUT/reference/wiki_name.txt"); fi

step "6/8 assemble $NAME.blend"
# "|| true": a Blender crash must reach the error report below, not end the script silently
b=$(blender --python "$ROOT/scripts/build_blend.py" -- "$OUT") || true
grep -E "^MATERIAL|^FILLED|^BLEND|^WARNING" <<<"$b" || true
# "|| true" inside: under pipefail a grep that matches nothing would end the script here,
# silently, before the FAILED line (six eye failures showed only "== 6/8")
grep -qE "^BLEND" <<<"$b" || { grep -E "Error|Traceback|line [0-9]|Segmentation|SystemExit|^material |^eye " <<<"$b" | tail -10 || true; echo "$b" | tail -5; fail "build_blend"; }

step "7/8 blend gates"
g=$(blender "$OUT/$NAME.blend" --python "$ROOT/scripts/check_blend.py" -- "$OUT/preview/gate" 2>&1) || true
grep -E "^TEXTURES|^ACTIONS|^SWITCH|^EXTENT|^AIM|^COLOURS|^NOTE|^GATE" <<<"$g" | sed 's/static (single-pose or subtle clips): .*/(+ static single-pose clips)/'
grep -q "^GATE PASS" <<<"$g" || { grep -E "^GATE|Traceback|Error|^  File" <<<"$g"; fail "blend gates"; }

step "8/8 previews"
blender "$OUT/$NAME.blend" --python "$ROOT/scripts/render_regions.py" -- "$OUT/preview" 0 --colors | grep -c "^RENDER" | sed 's/^/  region renders: /'
blender "$OUT/$NAME.blend" --python "$ROOT/scripts/render_clips.py" -- "$OUT/preview/clips.png" | grep "^CLIPS" || fail "render_clips"
blender "$OUT/$NAME.blend" --python "$ROOT/scripts/render_eyes.py" -- "$OUT/preview/eye.png" | grep "^EYES" | sed 's/^/  /' || true
python3 - "$OUT" "$WIKI" <<'EOF' || echo "  (comparison sheet skipped)"
# side by side: our region render | wiki ASA region image, one row per defined region
import os, sys
from PIL import Image, ImageDraw
out, wiki = sys.argv[1], sys.argv[2]
rows = [i for i in range(6) if os.path.exists(f"{out}/preview/region{i}.png")]
W, H = 480, 270
sheet = Image.new("RGB", (2 * W, max(1, len(rows)) * H), "black")
d = ImageDraw.Draw(sheet)
for r, i in enumerate(rows):
    sheet.paste(Image.open(f"{out}/preview/region{i}.png").convert("RGB").resize((W, H)), (0, r * H))
    d.text((4, r * H + 4), f"ours R{i}", fill="yellow")
    ref = f"{out}/reference/{wiki}_PaintRegion{i}_ASA.png"
    if os.path.exists(ref):
        sheet.paste(Image.open(ref).convert("RGB").resize((W, H)), (W, r * H))
        d.text((W + 4, r * H + 4), f"wiki R{i}", fill="yellow")
    else:
        d.text((W + 4, r * H + 4), "no wiki reference", fill="gray")
sheet.save(f"{out}/preview/regions_vs_wiki.png")
print(f"  regions vs wiki -> {out}/preview/regions_vs_wiki.png")
EOF

step "done: $NAME"
python3 - "$OUT" "$NAME" <<'EOF'
import json, sys
out, name = sys.argv[1], sys.argv[2]
r = json.load(open(f"{out}/json/{name}_report.json"))
c = json.load(open(f"{out}/json/{name}_colors.json"))
clips = r["clips"]
print(f"  blend      {out}/{name}.blend")
print(f"  clips      {len(clips)} ({sum(1 for x in clips if x.get('additive'))} additive, {sum(1 for x in clips if x.get('layer'))} with NLA layers)")
print(f"  regions    " + ", ".join(f"{x['Index']} {x['Name']}" for x in c["Regions"]) + f"; unused {c['UnusedRegions']}")
print(f"  warnings   {len(r['warnings'])}" + "".join(f"\n             {w}" for w in r["warnings"]))
print(f"  review     {out}/preview/clips.png (clip by clip against the names), {out}/preview/regions_vs_wiki.png, {out}/preview/eye.png")
EOF
