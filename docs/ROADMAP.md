# Roadmap

State as of 2026-11-30: `scripts/build_dino.sh <Dino>` builds any base creature into a
colourable, animated `.blend` with all evidence kept; a batch run passed every gate on
254/254 creatures (`docs/batch_summary.md`). Hand-verified: Raptor, Dodo, Megalodon,
Rex, Argentavis, RockDrake. How it works: [HANDOFF.md](HANDOFF.md). History and
verification record: [PLAN-generic-extractor.md](PLAN-generic-extractor.md).

Each item lists what "done" means, because "looks done" has been wrong before in this
project. Done always includes a visual review (see HANDOFF.md, *Verification
discipline*), not just passing gates.

## 1. Batch run across every base dino (done 2026-11-09)

`scripts/batch_build.py` builds every base creature in parallel (12.6 min for all 233
at the time; 254/254 pass on the current list) and writes `docs/batch_summary.md/.json`;
failures were triaged by root cause and fixed as causes, not per dino (see the plan doc
and commit history for the format variants it exposed). Remaining from this item: the
visual review the summary calls for — region placement against the wiki sheet and clip
contact sheets for a sample of passing creatures (HANDOFF, *Verification discipline*).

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

## 4. Eyes (built from the game's maps, 2026-11-09/30)

Eyes are reconstructed from each master's parameters (user decision 2026-11-09): baked
eyes sample the body texture at the UV1 iris point (unwrap patches or the hemisphere
wrap when UV0 reaches past the window), simple eyes take the `Pupil Texcoord` vector,
texture eyes lay their dedicated texture over UV0; sclera uses the real
`DinoScleraColorInner`. `check_eye_wrap.py` gates the wrap (grey fraction of the
visible eyeball). Approximations left: a flat iris (no refraction or depth), and
see-through masters stay placeholders (HANDOFF §eyes).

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

- Git history was rewritten 2026-11-30: early raptor outputs and the Oodle binary are
  gone from all revisions (`.git` 226 MB -> 4.5 MB); no rewrite is pending.
- `config/raptor.json` is a legacy hand-written profile kept as an override example.
- The ACL submodule shows as modified because `rtm` is pinned newer than ACL's pin
  (intentional; `scripts/setup_natives.sh`).

## Open review notes (need user / in-game judgement)

- Rex-Sleeping: pelvis at standing height with legs folded, as in the clip data.
- Hurt-Big (all dinos): additive base is its own unshipped source → ref-pose base.
- Argentavis: idle pose is in flight, so region 3 (legs) cannot be compared to the wiki.
- RockDrake: region 2 ("back highlights") barely visible in renders; feathers grey
  instead of iridescent (see 3).
