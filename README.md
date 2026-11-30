# arkModels

Extracts creatures from **ARK: Survival Ascended** (the installed Steam game, read-only)
into an evidence folder and a ready-to-use Blender file: mesh, skeleton, textures,
every animation as its own action, and editable colour regions.

```
scripts/build_dino.sh Raptor
# -> output/raptor/raptor.blend  (+ everything it was built from)
```

Verified end to end on Raptor, Dodo, Megalodon, Rex, Argentavis and RockDrake, then in a
parallel batch across every base creature: 254/254 pass all gates (`docs/batch_summary.md`).
Documentation:
- [docs/HANDOFF.md](docs/HANDOFF.md): how it works technically (start here if you're continuing the work)
- [docs/ROADMAP.md](docs/ROADMAP.md): what's next
- [docs/PLAN-generic-extractor.md](docs/PLAN-generic-extractor.md): the dated history: decisions, every defect found, how it was verified, and what's approximated

## Setup (once)

Requirements: Linux, ARK: Survival Ascended installed through Steam, Blender 4.2+
(built and tested with 5.2), the .NET 10 SDK (`~/.dotnet`), CMake and a C++ compiler,
Python 3 with Pillow (`python3-pil`).

```bash
scripts/setup_natives.sh          # fetch the ACL sources (git submodule + pinned rtm)
```

That is all the natives need: the first `dotnet build` (step 1 of `build_dino.sh`)
compiles them via cmake and copies the library into the extractor output. The manual
equivalent is `cmake -S third_party/CUE4Parse/CUE4Parse-Natives -B build/natives`,
`cmake --build build/natives -j8`, `cmake --install build/natives --config Release`.
Without the submodule fetched, the build continues *without* the natives and animation
clips fail per clip (`nAllocate`) — if you see that, run `scripts/setup_natives.sh`.

The ARK install is found automatically: the default Steam path, then a remembered
choice in `config/game_dir`, then every Steam library in `libraryfolders.vdf`; an
interactive shell is asked once (the answer is remembered). `ARK_GAME_DIR` wins over
all of it and is what non-interactive runs (batch scripts, CI) should set.

`config/Mappings.usmap` (type mappings for ASA's unversioned packages) must be present.
Oodle is fetched automatically on first run.

The bundled `.usmap`'s provenance is unrecorded (community dump or local dump; unknown).
It predates ASA's engine-fork changes (HANDOFF.md §5), which is why the pipeline verifies
property reads with self-verifying raw markers instead of trusting the mappings.

Environment (all optional):

| variable | default |
|---|---|
| `ARK_GAME_DIR` | `~/.local/share/Steam/steamapps/common/ARK Survival Ascended` |
| `BLENDER` | `~/Apps/blender-5.2.3-linux-x64/blender` |
| `ARK_USMAP` | `config/Mappings.usmap` |

The `BLENDER` default is the author's install path — point it at your own Blender (4.2+).

## Build a dino

```bash
scripts/build_dino.sh <Dino> [--wiki <WikiName>] [--keep]
```

- `<Dino>` is the name in `<Dino>_Character_BP` (`Raptor`, `Dodo`, `Rex`, `Argent`, `RockDrake`, …)
  or a full Character BP package path. Find names with
  `dotnet run -c Release --project tools/ArkExtractor -- search _Character_BP 2000 | grep /Dinos/`.
- `--wiki` gives the ark.wiki.gg name when it differs (`Argent --wiki Argentavis`,
  `RockDrake --wiki Rock_Drake`); it is only used to fetch reference images.
- `--keep` keeps the previous output instead of starting from an empty folder
  (`reference/` is always kept).

The script stops at the first failure. Each step:

1. builds the extractor (a compile error stops it; a stale binary never runs)
2. discovers the dino's assets from the game's package imports and extracts them
3. stops if any clip looks wrong (a bone scaled, many bone lengths off at once, jumps)
4. validates every clip file (frame counts, timing, skin data)
5. merges all clips into `<name>_animated.glb`
6. fetches ark.wiki.gg **Ascended** region images once into `reference/` (Evolved images are never used; missing images are fine)
7. assembles `<name>.blend`
8. checks the blend: textures load, clips move, switching clips leaks nothing, no clip blows the mesh up, aim clips point the named way, each colour region recolours only its own area
9. renders review images into `preview/`

After a run, look at `preview/clips.png` (every clip at mid-frame, names in `clips.txt`)
against the clip names, and `preview/regions_vs_wiki.png` (each colour region in red
next to the wiki's image of the same region).

## The output folder

`output/` is not in git: it is regenerated from the game and kept for checking how
faithful the result is. Nothing exported is modified afterwards.

```
output/<name>/
  <name>.blend           the result (open this)
  <name>.glb             mesh + skin as exported
  <name>_animated.glb    mesh + every clip (for other tools)
  anims/<clip>.glb       one file per clip; anims/layers/ = NLA layer forms
  textures/*.png         every texture the materials reference
  source/                untouched exporter output: material/colour-set JSON, colour table
  reference/             ark.wiki.gg ASA region images (if the wiki has them)
  preview/               review renders, gate renders
  extract.log            full extractor log
  json/
    <name>_manifest.json   what was found: mesh, skeleton, materials (texture roles, parameters), clips; game build + sha256 of every source package
    <name>_colors.json     colour regions, allowed colours (IDs, linear RGB, sRGB hex), game defaults
    <name>_report.json     per clip: frames, speed, codec, additive kind/base, root lock, root travel, loops; warnings and review notes
    <name>_skeleton.json, <name>_rest.json   bones, bind pose, skeleton ref pose
```

## Using the blend in Blender

**Install the add-on once:** Edit → Preferences → Get Extensions → ▾ → *Install from Disk* →
`dist/ark_colors-<version>.zip` (build it with
`blender --command extension build --source-dir tools/blender_addon/ark_colors --output-dir dist`).
Select the dino and open the 3D view sidebar (N) → **ARK**.

**Colours.** Switch the viewport to *Material Preview* or *Rendered* (Solid mode does not
show them). Every dye region has its name, an on/off toggle, a strength, a colour picker
and a dropdown of the colours the game allows for that region (with colour IDs, the same
IDs `cheat SetTargetDinoColor <region> <id>` uses). The blend opens with the game's own
undyed colours ("Game default"). *Randomize* picks allowed colours like a wild spawn;
*Reset* restores the defaults. Without the add-on the same values are custom properties
on the mesh object (`ark_region_<i>_color` / `_on` / `_strength`, `ark_tint_mode`,
`ark_base_brightness`).

**Animations.** Each clip is an action; pick it in the Dope Sheet → Action Editor. With the
add-on the timeline follows the selected clip (toggle *Timeline follows clip*). The scene
runs at 30 fps, ARK's rate, so frame numbers match the game. Each action carries
`ark_*` custom properties, also shown in the ARK panel:

| `ark_kind` | meaning |
|---|---|
| `full` | a complete animation; chain these, crossfading NLA strips for transitions |
| `additive (pre-combined)` | a layer the game plays on top of other clips, shown on the pose it was made for |
| `layer` | `<clip> [layer]`: the same layer for the NLA editor; put it on a track above a full clip with blend mode **Combine** (exact over its original base, approximate over others) |
| `pose` | a single pose the game blends at runtime (aim offsets, blink); it does not move by itself |

Other properties: additive space and base, seamless loop, root motion and how far the
creature travels, game playback speed, codec. Aim and Call clips (mesh-space additives)
have no layer form: Blender cannot combine them faithfully.

## Known limitations

- The game's master materials cannot be read, so the colour tint, brightness of materials
  the game gives no factor for, and the eyes (placeholder) are approximations. The
  packed material maps (roughness/AO), detail layers and Aberration glow/iridescence are
  not used yet.
- Base creatures only; variants and skins (Aberrant, Zombie, …) are not selectable yet.
- Hurt-Big clips are composed on the rest pose (their original base is not shipped).
- Per-dino notes and the reasons behind every fix are in the plan document.

## Layout

| path | what |
|---|---|
| `tools/ArkExtractor/` | C# extractor (discovery, colours, mesh/texture export, animation decode) |
| `third_party/CUE4Parse/` | vendored CUE4Parse with ASA fixes (mesh/texture recovery, additive scale) |
| `scripts/build_dino.sh` | the one command (resolves the game dir via `game_dir.sh`) |
| `scripts/setup_natives.sh`, `game_dir.sh` | natives sources; ARK install detection |
| `scripts/build_blend.py`, `check_blend.py`, `check_eye_wrap.py`, `render_*.py` | Blender assembly, gates, previews |
| `scripts/validate_anims.py`, `merge_anims.py`, `fetch_reference.py`, `wiki_candidates.py` | clip validation, merge, wiki references and name candidates |
| `scripts/ark_rig.py` | rig helpers shared by the Blender scripts |
| `scripts/batch_build.py` | builds every base creature; writes `docs/batch_summary.*` |
| `tools/blender_addon/ark_colors/` | the ARK Blender add-on |
| `config/` | `Mappings.usmap`; `raptor.json` is an example of an optional hand-written profile |
