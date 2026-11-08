# Plan: generic ASA dino extractor → evidence folder → colourable .blend

Goal: `scripts/build_dino.sh <Dino>` extracts any base dino into `output/<name>/`
(every source asset kept as exported, for fidelity checks), then assembles
`<name>.blend` with the correct mesh, bones, textures, region colours that can
be edited, and every animation as its own playable action.

Scope now: base dinos only. Variants (Aberrant, Zombie, skins) come later and
must slot in through a `--mesh`/`--variant` override without redesign.

## Decisions (2026-11-08)

1. **Colour UI:** a separate installable Blender add-on (`ark_colors`), not a script embedded in the blend. The node-group sockets stay editable without it.
2. **Storage:** dino outputs are NOT in git. `output/` is git-ignored; the application code is the source of truth. Assets live in `output/<name>/` for manual verification only.
3. **Wiki references:** fetched once per dino into `output/<name>/reference/`.
   - Use only ARK: Survival **Ascended** data: `_ASA` region images and the ASA colour set.
   - Never use ARK: Survival **Evolved** (legacy) images or sets.
   - New dinos may have no wiki page or images. Then the wiki gate is skipped with a "no reference" note, not failed.
4. **Default colours:** the BP's natural/default preset if one exists, else the first allowed colour per region.
5. **Blender:** target the latest (5.2+).
6. **Additive clips:** each is its own playable action, layered on the rest pose (the game stores them as offsets).
7. **Eyes:** placeholder for now; custom eyes come later.
8. **ACL:** git submodule. `scripts/setup_natives.sh` restores the rtm pin.

## Verified facts this plan rests on (2026-11-08)

- **Import tables are readable** even where properties are not:
  - `X_Character_BP` imports the mesh
  - the mesh imports `X_Skeleton` and its material instances
  - each MIC imports its textures and its master material (`MI_ASA_Dino` = body, `MI_ASA_Dino_Feather` = feathers)
- **MIC texture parameters parse empty** (unversioned schema gap). Texture roles must come from the imports plus name suffixes.
- **Colour regions:** the `_M` texture packs 6 regions as pure hues. Master-material parameter names are `Detail Value (RED/GREEN/BLUE/CYAN/YELLOW/MAGENTA/DARK MASK)`. Black (DARK) = no tint (base colour only).
  - Raptor: main body (region 4) is the yellow area and belly (5) the magenta, which supports 0 R, 1 G, 2 B, 3 C, 4 Y, 5 M. **To confirm.**
- **`DinoColorSet_<X>` parses fully:**
  - `ColorSetDefinitions[i]` = `{RegionName, ColorEntryNames[]}`
  - a missing index = unused region (Raptor has no region 2)
- **Colour name → RGB** lives in `COREMEDIA_PrimalGameData_BP` as FName + FLinearColor entries, readable by raw scan (e.g. `Dino Light Orange` = 1.0, 0.475, 0.3).
- **Second packed map** (`Raptor_L`, `Dodo_Layered`): role unknown, likely AO/cavity/detail. Export and keep it; don't wire it until its role is known.
- **Already generic and proven on Raptor + Dodo:** skeleton raw-scan + track remap, mesh, anims.

## Phase 1: discovery (C#, `discover` verb)

1. **Resolve the input** `<Dino>` → `*/Dinos/<Dino>/<Dino>_Character_BP`. A full BP/mesh path is also accepted.
2. **BP imports → SkeletalMesh.** If there are several, pick the one whose skeleton the anims use, and list the rest.
3. **Mesh imports → skeleton and material MICs.** Slot order comes from the mesh glTF.
4. **MIC imports → textures and master.**
   - Texture roles by suffix: `_D/_d/_BC` base, `_N` normal, `_M` region mask, `_OP` opacity, `_PDO/_L/_Layered/_emissive` packed (kept).
   - Masked feather base = the `_D` sharing a stem with `_OP`.
   - Blend mode from the master: Feather → masked, Eye → procedural, else opaque.
5. **Colour set:**
   - Find `DinoColorSet_<X>`, preferably from the BP imports, else by name.
   - Read the regions, then resolve every colour name to RGB from the game-data colour table.
6. **Animations** = `AnimSequence` packages under the dino folder that import this skeleton. Filter by class, not name.
7. **Write `json/<name>_manifest.json`** with provenance: game build, pak file, package path and sha256 of every source package. An optional profile JSON can override any field.

## Phase 2: extraction to `output/<name>/` (evidence kept as-is)

```
output/<name>/
  <name>.glb                 mesh + skin (as exported)
  anims/<clip>.glb           one per clip (as decoded)
  <name>_animated.glb        merged convenience file
  textures/*.png             EVERY texture the materials import, untouched
  source/                    raw exporter output: mesh glb, material JSON,
                             colour-set JSON, colour table JSON
  json/  manifest, skeleton, rest, report, colors (regions + palettes + RGB)
  <name>.blend               the assembled result
  preview/                   contact sheets used for review
  reference/                 ark.wiki.gg ASA region images + colour IDs (if available)
```

- No derived files overwrite originals. The current `_masked.png` bake goes away because alpha is done in nodes.
- `_raw/` becomes `source/`. All of `output/` stays out of git.

## Phase 3: assembly (`scripts/build_blend.py`, manifest-driven, no dino names)

8. **Import** `<name>.glb`.
9. **Shared node group "ARK Region Colors":**
   - 6 colour inputs plus 6 enabled toggles.
   - Disabled or undefined regions = base colour only.
   - Defaults = first palette entry per region.
   - Both body and feather materials use it, so one edit recolours the whole dino.
10. **Region tint shader:**
    - Decompose `_M` RGB into six hue weights:
      - red = R − max(G, B), green and blue likewise
      - yellow = min(R, G) − B, cyan and magenta likewise
    - Blend each region colour over the greyscale base in proportion to its weight.
    - The master shader's exact maths isn't recoverable from cooked data, so the blend formula is an approximation, tuned against in-game reference screenshots.
    - Exposed tuning controls in the node group:
      - per region: colour, enabled, strength
      - global: blend mode (multiply / overlay / colour) and base brightness
      
      If the default formula drifts from the game, the user can match it without editing nodes.
11. **Region-colour add-on** (`tools/blender_addon/ark_colors`, installed once, works for every dino blend). It reads region names and palettes stored as custom properties in the blend.
    - For each region: its name (e.g. "main", "belly") and a dropdown of the game's allowed colours for that region, by name.
    - Also a free colour picker and "reset to default".
    - Works without the panel too: the node-group sockets are always editable.
12. **Materials:**
    - base + region tint → Principled BSDF
    - `_N` → Normal Map node (non-colour)
    - masked: `_OP` R → alpha with 0.5 clip
    - eye: placeholder shader (custom eyes later)
    - texture paths relative to the blend
13. **Animations:**
    - Each clip becomes its own action: slot bound to the armature, fake user set, `use_frame_range` set.
    - Picking any action plays exactly that clip.
    - Idle is active and the timeline is fitted.
14. **Save** `<name>.blend` and render `preview/` (default colours + one random palette, idle + 3 clips).

## Phase 4: one command and generic tooling

15. `scripts/build_dino.sh <Dino>`: discover → extract → validate → build_blend → gates. Stops on the first failure.
16. **Remove hardcoded names:** `validate_anims` / `check_motion` / `merge_anims` / `preview_anim` take names from the manifest.
17. **Retire:** `bind_textures.py`, `add_alpha.py` and `make_animated_blend.py` are replaced by `build_blend.py`.

## Phase 5: verification

18. **Gates per dino:**
    - GLB validation
    - motion gate (0 frozen)
    - material gate: every non-eye slot has its base image loaded, masks wired, and each mask's region set matches the colour set
    - colour gate: changing one region's colour changes only that region's pixels in a render
    - wiki region gate: for each region, render red over an albino base and compare with ark.wiki.gg `<Dino>_PaintRegion<N>_ASA.png`. This confirms the hue → region order and region names. The wiki (e.g. https://ark.wiki.gg/wiki/Dodo) lists region names: Dodo 0 Body, 1 Face, 2 Beak, 3 Forehead/Neck/Feet, 4 Head, 5 Wings and Patterning.
    - Wiki checks use `_ASA` data only, never ARK: Survival Evolved data, and are skipped (not failed) when no reference exists.
    - colour gate 2: extracted colour RGB vs the wiki Color IDs page (hex). Palettes are recorded with both colour IDs and names, so `cheat SetTargetDinoColor <region> <id>` screenshots can be reproduced.
    - The wiki shows several colour sets per dino (ASA vs legacy). Use the set the Character BP references and record which one in the manifest.
19. **Fidelity record:** `json/<name>_fidelity.json` lists source hashes against output files, plus anything approximated (tint formula, eye, unwired packed maps).
20. **Test set:**

    | Dino | Reason |
    |---|---|
    | Raptor | regression check |
    | Dodo | second known-good case |
    | Rex | large rig |
    | Argentavis | wings |
    | Megalodon | no legs |
    | one Aberration or Scorched Earth dino | different content folder |

    Contact sheets are reviewed for each one.

## Order of work

1. Phases 1–2 on Raptor + Dodo, with a manifest diff against today's raptor output.
2. Phase 3 materials + region colours: confirm the hue→region order with a one-region-at-a-time render.
3. Phase 3 actions + panel, then Phase 4 tooling.
4. Widen to the Phase 5 test set.

## Open risks

- **Tint fidelity:** the shader formula is approximate. In-game screenshots of a known-colour dino are needed to tune it.
- **Untested rigs:** the ASA mesh workaround and the skeleton scan are proven on only 2 rigs.
- **BP colour overrides:** some BPs disable regions (`PreventColorizationRegions`) or override colour sets. BP CDO properties may not parse, in which case the raw-scan approach is needed.
- **Other DLC folders:** content layouts in other DLC folders and mods may break the naming conventions. Profile overrides are the escape hatch.
