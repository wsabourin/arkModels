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

## Phase 3 findings (verified against ark.wiki.gg ASA region images, Dodo + Raptor)

- **Region order confirmed:** `_M` hues are R, G, B, C, Y, M = regions 0–5. Every defined region lands where the wiki's `PaintRegion<N>_ASA` shows it.
- **MIC scalar parameters are readable from raw bytes** (record = FName, `02 FF FF FF FF`, float). Discovery stores them per material: `Base Color Pow`, `Brightness Factor`, `Tiling`, `ColorN` (the regions the instance uses), eye parameters, and more.
- **Tint model:** `pow(base, Base Color Pow) × gain`, multiplied by the region colour, blended by mask weight.
  - gain = the instance's `Brightness Factor` when present (Dodo feathers 5.15).
  - otherwise normalised to the same level (mean 1.6 over the tinted area). This is an approximation.
  - Exposure: sun 1.5 + world 0.12 reproduces the wiki renders at the game-given factor.
- **Feathers:**
  - Atlas sampled at UV0 × `Tiling` (0.5 = one feather per card).
  - Region either projected from the body `_M` through UV2 (Dodo), or root → tip (Raptor: the instance names exactly a "tips" region plus one other). The root/tip mode is inferred from data and verified on the wiki.
- **Actions** get constant rest keys for every channel they don't animate, otherwise channels leak between clips when switching actions.
- **Static clips are single poses, blended at runtime by game logic (AnimBP), not motions:**
  - Blink = one "eyes closed" pose (Raptor eyelids rotate 9–11° and shift ~2 cm; Dodo `l/r_upper/lowerEye` move 0.8–1.4 cm). The game fades it in and out on a timer.
  - Aim-* = 9 directional head poses blended toward a look target.
  - Pupil placement is material-driven (`DinoPupilOffsetU/V`, `Iris UV Radius`, `PupilScale` on the eye instances).
- **Wiki R2 for the Raptor** shows a Tek raptor (region unused); only defined regions are compared.

## Animation defect: broken additive clips (fixed 2026-11-08)

**Symptom:** Raptor-Pounce-Attack, Raptor-Torpid-Eat and Raptor-Blink (and Dodo-Attack-Bite_Additive and Dodo-Torpid-Eat) rendered as giant, exploded meshes.

**Root causes.** The broken clips were exactly those that are both additive and legacy-compressed.
1. **Additive scale default.** CUE4Parse's legacy per-track reader filled a missing scale track with 1.0. Additive scale is a delta (UE: `base × (1 + delta)`), so "no change" is 0, and 1.0 doubled every bone's scale. Fixed in `AnimConverter.cs`: 0 for additive sequences, matching its own ACL path. Our resampler's fallback for channels with no keys likewise uses the additive identity, not the ref pose.
2. **Additive base pose.** Each additive records its base (`RefPoseType` / `RefPoseSeq` / `RefFrameIndex`), e.g. Pounce-Attack → frame 0 of Pounce-Idle, Torpid-Eat → Raptor-Torpid, Attack → Raptor-Idle time-scaled. The extractor now decodes absolute clips first and rebuilds each additive as `base(t) ⊕ delta(t)` on every bone. A clip whose base is unavailable (Hurt-Big names itself) falls back to the ref pose with a warning.

`FQuat` multiplication was verified to equal UE's Hamilton order (`delta × base`).

**Guards** (both proven to fire with the scale fix reverted):
- **Extractor plausibility check:** a bone scaled beyond ±25% or a bone length outside 0.5–2× rest (root and pelvis exempt) marks the clip `suspect` in the report and in a warning.
- **`check_blend.py` extent gate:** fails if any clip poses the mesh beyond 3× its rest size.
- **The report** records each clip's `codec` (acl/legacy) and `additiveBase`, so additive and legacy clips are visible.
- **`render_clips.py`** writes `preview/clips.png`, a mid-frame contact sheet of every clip for visual review. Clips with large root motion (deaths, pounce leaps) leave the fixed frame by design.

## Animation defect: mesh-space additives (fixed 2026-11-08)

**Symptom:** Raptor-Call, all Aim-* poses and Eat-Additive (Raptor and Dodo) had a crumpled head and neck.

**Root cause.** UE has two additive kinds and the code applied one method to both, without reading `AdditiveAnimType`:
- `AAT_LocalSpaceBase` (Attack, Pounce-Attack, Torpid-Eat, Blink, Hurt-Big): the delta applies per bone in parent space. Correct.
- `AAT_RotationOffsetMeshSpace` (Aim-*, Call, Eat-Additive): the delta rotation applies in mesh space. Base rotations are accumulated to mesh space (rotation only), `ms' = delta.R × ms`, then converted back to local; translation and scale still accumulate locally (`FAnimationRuntime::AccumulateMeshSpaceRotationAdditiveToLocalPose`). Applied as local-space, the offsets compound down the neck chain.

Bone lengths and overall size stay intact under this bug, so the scale, length and size checks could not see it.

**Fix and guards:**
- `ComposeAdditive` handles each additive kind and each base-pose type explicitly. An unknown one throws, so metadata that changes how a clip is interpreted is never silently ignored again.
- `ABPT_LocalAnimFrame` and self-referencing bases (Hurt-Big) use the ref pose with a warning, because the pre-additive source isn't shipped.
- `check_blend.py` aim check: Aim-Up / Dwn / Lft / Rit must move the head geometry (centroid of head-weighted vertices, which follows turns as well as shifts) the named way relative to Aim-Center. It fails on the reverted build, but only on Dwn, so it's a narrow net. Explicit type handling is the primary guard.
- **Process:** review `preview/clips.png` clip by clip against the clip names, not just for explosions. The crumple was visible in an earlier sheet and was missed.

## Chaining support (added 2026-11-08)

- **Two kinds of clip:**
  - Full clips are complete poses and chain directly (crossfade strips for transitions).
  - Additive clips are layers authored against a base. In the blend they appear pre-combined on that base.
- **Layer actions** `<clip> [layer]` exist for local-space additives (from `anims/layers/<clip>.glb`; merged into `<name>_animated.glb`), for stacking on any full clip in the NLA with blend mode Combine.
  - Blender's Combine computes `lower × upper` in bone space, while UE applies `delta × base` in parent space. The layer is therefore keyed relative to its authored base: exact over that base (verified: Pounce-Attack layer over Pounce-Idle frame 0 matches the pre-combined clip to 0.07 mm) and approximate over other poses (Attack over Move-Fwd looks right).
  - Mesh-space additives (Aim-*, Call, Eat-Additive) have no layer form; re-baking them onto another base is deferred (item 3).
- **Action metadata** (custom properties, also shown in the ARK panel): `ark_kind` (full / additive (pre-combined) / layer), `ark_additive_space`, `ark_additive_base`, `ark_seamless_loop` (repeats without a pop; whether the game loops a clip is AnimBP logic, not in the clip), `ark_root_motion` + `ark_root_travel_m`, `ark_game_speed` (RateScale), `ark_game_frames`, `ark_codec`, `ark_note`.

## Clip timing (fixed 2026-11-08)

- **Legacy clips' frame grid** was sized from the longest track, so key-reduced clips lost frames (Dodo-Torpid-Idle 17 of 101). The grid is now the asset's `NumFrames`, and `validate_anims.py` fails if keys ≠ asset frames.
- **`RateScale`** (in-game playback speed, e.g. Dodo charge ×1.65) is baked into key times. The report keeps both `duration` (asset) and `playbackDuration`.
- **Blends are built at 30 fps** (ARK's authoring rate), so frame numbers equal game frames.
- **The `ark_colors` add-on (0.2.0)** sets the scene range to the active clip when actions are switched; toggle with "Timeline follows clip".

## Phase 4 findings (2026-11-08): one command, six dinos

`scripts/build_dino.sh <Dino> [--wiki <Name>]` runs: build (compile errors stop it) → extract → suspect check → validate → merge → ASA wiki references → blend → gates → previews (`preview/clips.png`, `preview/regions_vs_wiki.png`). It wipes `output/<name>/` first and keeps `reference/`.

**Passing end to end:**

| Dino | Clips | Notes |
|---|---|---|
| Raptor | 51 | |
| Dodo | 51 | |
| Megalodon | 31 | |
| Rex | 52 | |
| Argentavis | 52 | |
| RockDrake | 86 | Aberration DLC |

**Fixed while widening:**
- **ASA mesh recovery** (CUE4Parse `USkeletalMesh`): the reference-skeleton scan stepped 4 bytes, but unversioned data is byte-packed; it also rejected numbered FNames (`Tail_1`). Now byte steps, any name number, single root (Megalodon).
- **ASA texture recovery** (CUE4Parse `UTexture2D`): a silently desynced property stream left textures empty ("decode mip -1"). The cooked platform data is now located by its pixel-format FName plus end offset (Megalodon textures, 4096²).
- **`bForceRootLock`**: the engine replaces the root transform per `RootMotionRootLock`. Rex death clips key root scale 2.43 that the game never shows. Applied, and recorded per clip (`forceRootLock`, `enableRootMotion`).
- **Translation retargeting modes** read from the USkeleton `BoneTree` raw bytes. All six dinos are Animation on every bone, so clip translations are what the game shows (the Argentavis/RockDrake neck joint spacing differs from the mesh and is kept). Skeleton and AnimationScaled are implemented; other modes throw.
- **Texture roles** come from the instance's texture parameter names (`Albedo Map`, `ColorizationMask`, `Normal Map`, `Material Map`, `Fur Diffuse`, `Fur Opacity`, `_M ProjectedMask`, …), read from raw bytes. Imports that aren't parameters (shared swatches, `base_black_d`) are kept as evidence but marked unused; engine defaults are skipped.
- **Colour regions with an empty palette** ("N/A") are unused (Megalodon 1–3).
- **Material lookup is case-insensitive** (`Argentavis_new_Feather_MIC`), and an unmatched material stops the build.
- **Plausibility checks:**
  - Single-bone length changes are authored squash (Dodo neck while eating, RockDrake head while charging) and are listed as `boneLengthNotes` for review.
  - A clip is suspect when ≥3 bones and >25% of its bones are off the creature's cross-clip consensus (`crossClipSuspects`), or on scale, extreme length or frame jumps.

**Known approximations / review notes:**
- RockDrake feathers: the Aberration iridescent master (`MI_ASA_ABLantern_Dino`) is not modelled, so feathers show grey instead of iridescent.
- Rex-Sleeping: the clip data holds the pelvis at standing height with the legs folded. Faithful to the data; probably layered over a lying pose in game.
- Hurt-Big (all dinos): the additive base is its own unshipped source, so it's composed on the ref pose.
- The Argentavis idle region renders are taken in flight, so the legs region (R3) isn't visible for comparison.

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
