# Roadmap

State as of 2026-11-08: `scripts/build_dino.sh <Dino>` builds any of the six verified
dinos (Raptor, Dodo, Megalodon, Rex, Argentavis, RockDrake) into a colourable, animated
`.blend` with all evidence kept. How it works: [HANDOFF.md](HANDOFF.md). History and
verification record: [PLAN-generic-extractor.md](PLAN-generic-extractor.md).

Each item lists what "done" means, because "looks done" has been wrong before in this
project. Done always includes a visual review (see HANDOFF.md, *Verification
discipline*), not just passing gates.

## 1. Batch run across every base dino (next)

The best way to find the next format variants before relying on the tool. Every new
dino type so far exposed something (Megalodon: mesh + texture recovery; Rex: root lock;
Argentavis: texture parameter roles, material name case; RockDrake: authored
squash/stretch).

- Script a batch over all base `*_Character_BP` (exclude Ghost_, Mega*, Bone_, Bionic,
  Tek, Alpha, Brute, Aberrant, Zombie, Polar, Corrupt, Elemental, `_BP_<suffix>` variants;
  ~150–250 creatures), with a per-dino timeout and a summary table (exit status, failing
  step, first error line, clip count, suspect count, warnings).
- Triage failures by root cause, not by dino; fix causes in the extractor or CUE4Parse
  with an explicit-handling guard, re-run the batch.
- Known likely categories: other master materials (Scorched Earth, Extinction, Genesis,
  mod content under `Content/Mods/`), multi-mesh creatures (saddled/attachment meshes in
  the BP), creatures without a `DinoColorSet`, non-standard texture parameter names
  (fall back to suffix roles today), other `EBoneTranslationRetargetingMode` values
  (throw today), clips whose additive base is missing.
- Done: summary table committed under `docs/`, every failure either fixed or listed with
  its cause; spot-check contact sheets and region sheets of a sample of passing dinos.

## 2. Per-dino fidelity record (Phase 5)

- `json/<name>_fidelity.json`: source package hashes → output files; every approximation
  that applied to this dino (normalised gain instead of a game Brightness Factor,
  unmodelled master features, Hurt-Big ref-pose base, placeholder eye, unused texture
  maps, single-bone length notes) and every wiki comparison result.
- Automated colour check: extracted colour table vs the ark.wiki.gg Color IDs page
  (sRGB hex), cached under `reference/`. Known discrepancy: Dino Albino (ID 36) is
  (0.9, 0.8, 0.6) linear in the game data, 1.75 on the wiki.
- Done: written by `build_dino.sh` for every dino; README links it.

## 3. Shading quality (approximations today)

- **Packed "Material Map"** (`_L` / `_Layered`, also `Fur PDO`): channel meaning unknown;
  determine it (compare channels against the normal map / AO-looking regions, test
  roughness/specular/AO hypotheses against wiki renders) and wire roughness / AO.
- **Detail layers** (`Detail Layer N - CCOT/Normal`, `ColorN Detail Layer Selector`,
  `Detail Layer N Tiling` scalars): per-region detail texture blend.
- **Feather `_BC ProjectedDarken`**: body base projected onto feathers (UV2) to darken.
- **Emissive** textures and the Aberration masters (`MI_ASA_ABLantern_Dino*`:
  glow, `Iridescence Feather Atlas Mask`).
- **Body `+Brightness on Dark Region`, `BC+AO Value`, `Brightness Add`** scalars.
- Done: each feature verified against wiki region images / in-game screenshots and
  removed from the fidelity approximations list.

## 4. Eyes

User will provide custom eyes. Eye instances already carry `DinoIrisUVRadius`,
`DinoPupilOffsetU/V`, `Iris UV Radius`, `PupilScale`, `DinoScleraColorInner/Outer`,
`DepthScale` (manifest scalars) and `IrisColor` (texture parameter). The blend uses a
placeholder (body base through UV2 where mapped).

## 5. Variants and skins

Aberrant, Zombie, Ghost, Chibi/Anime skins, etc. Discovery already records the other
skeletal meshes a BP imports (`OtherMeshes`). Add `--mesh <path>` / `--variant <BP>` so
a variant BP or mesh can be extracted with the base animation set (same skeleton), its
own materials and its own colour set.

## 6. Animation helpers (deferred by choice)

- Playable Blink: open → closed → open over ~0.25 s from the single closed pose
  (timing is ours; label as derived).
- Aim control: one look-direction control blending the 9 aim poses.
- Re-bake mesh-space additives (Aim-*, Call, Eat-Additive) onto a chosen base clip in
  the extractor (Blender cannot compose mesh-space additives).

## 7. Housekeeping (optional)

- Git history still contains ~65 MB of early raptor outputs; a history rewrite would
  remove it (destructive, needs the user's go-ahead).
- `config/raptor.json` is a legacy hand-written profile kept as an override example.
- The ACL submodule shows as modified because `rtm` is pinned newer than ACL's pin
  (intentional; `scripts/setup_natives.sh`).

## Open review notes (need user / in-game judgement)

- Rex-Sleeping: pelvis at standing height with legs folded, as in the clip data.
- Hurt-Big (all dinos): additive base is its own unshipped source → ref-pose base.
- Argentavis: idle pose is in flight, so region 3 (legs) cannot be compared to the wiki.
- RockDrake: region 2 ("back highlights") barely visible in renders; feathers grey
  instead of iridescent (see 3).
