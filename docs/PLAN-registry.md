# Plan: creature discovery and material checks from the asset registry

Status: phases 1–3 implemented (2026-11-09); phases 4–5 (material checks, dependency graph) not started. Rules as built: HANDOFF §6.

## 1. Why

Discovery finds creatures by **path and name**: `ShooterGame/Content/<area>/Dinos/<folder>/<X>_Character_BP*`.
Both assumptions have failed:

- **Folder:** Dragontopia keeps its creatures under `Dragontopia/Dragons/`, so Eclipsar, Umbra,
  Lumina and Gargantar are missing from `docs/creatures.json`.
- **File name:** creatures whose BP is not named `*_Character_BP*` are missed too:
  `Pteroteuthis_Char_BP`, `Lamprey_Character`, `Lightbug_Character_BaseBP`, `EndBoss_Character`.

Every UE game ships an **asset registry** (`ShooterGame/AssetRegistry.bin`, 229,336 assets,
2.6 s to load with the vendored CUE4Parse). It records each blueprint's native C++ parent, and
in ARK a creature *is* a blueprint whose native parent is `PrimalDinoCharacter`. That is the
game's own definition, independent of folders, file names and expansions:

```
/Game/Dragontopia/Dragons/Eclipsar/Eclipsar_Character_BP [Blueprint]
   NativeParentClass = /Script/ShooterGame.PrimalDinoCharacter
   ParentClass       = /Game/Dragontopia/Dragons/Base/Draco_Character_BP
```

Measured: **1,272** blueprints with native parent `PrimalDinoCharacter`, against 898 found
by the current scan (base creatures and variants). The 419 found only by the registry:
Genesis2 178, Mods 79, LostColony 64, PrimalEarth 34, Genesis 19, Aberration 15,
Dragontopia 9, ASA 6, EndGame 5, ScorchedEarth 4, others 8.

## 2. What the registry holds (verified on Raptor)

| holds | use |
|---|---|
| Blueprint `NativeParentClass`, `ParentClass` | creature set, class hierarchy |
| Material instance `Parent` | cross-check the inheritance chain read from bytes |
| Texture `SRGB`, `CompressionSettings`, `AddressX/Y`, `Dimensions`, `HasAlphaChannel` | colour space, role and wrap-mode checks |
| Package dependency graph (`PreallocatedDependsNodeDataBuffers`) | which packages reference which (mesh → materials → textures) |

**Not held:** which texture feeds which material parameter, scalar/vector parameter values
(Brightness Factor, `Color0..5`, `ColorizationUVIndex`), and the master material graph (it
is compiled into shaders and not in any cooked file). The raw-byte material readers and the
approximated shader stay as they are.

## 3. Phases

Each phase ends with a full batch (`scripts/batch_build.py --force`) and the six verified
dinos (Raptor, Dodo, Megalodon, Rex, Argentavis, RockDrake) still passing and looking right.

### Phase 1: registry reader

- `tools/ArkExtractor/Registry.cs`: load `AssetRegistry.bin` once per process. Index by
  package path: asset class, tags, parent class, native parent class.
- **Fail loudly:** an unreadable registry, or one with no `PrimalDinoCharacter`
  blueprints, stops discovery with an error. No silent fallback to the folder scan.
- Keep the `registry <needle> [all]` debug verb (it exists, uncommitted).

### Phase 2: discovery from the registry

- **Creature set** = every `Blueprint` whose `NativeParentClass` is `PrimalDinoCharacter`.
  This replaces the folder regex and the `_Character_BP` name rule in `ListCreatures`.
- **Hierarchy** from `ParentClass`: build the parent → children graph. It replaces the
  "subclass of" file-name regex and gives each BP its full ancestor chain.
- **Name lookup** (`build_dino.sh <Name>`, `ResolveCharacterBp`): resolve against the registry
  creature set: exact BP stem, then stem without `_Character_BP`. Several matches is an
  error listing them (as now), never a guess.
- **Abstract bases** (existing structural rules, now on the registry graph): a BP that
  other creature BPs extend and that has no mesh, or a mesh with no material and no colour
  set, is a base; its children are the creatures (Axolotl, ShoulderDragon, likely `Draco`).
- **Variant labels**: keep the name rules (Ghost, Alpha, Tek, Aberrant, Brute, Boss,
  mission, difficulty `_Easy/_Medium/_Hard`, …) and add a structural one: a BP whose parent
  is itself a buildable creature is a variant of it unless it brings its own mesh *and*
  colour set (ShoulderDragon seasons did; difficulty and mission copies do not).
- `creatures.json` rows gain: `parent`, `nativeParent`, `classification` (base / variant /
  abstract), and the **reason** for the classification, so every decision is auditable.

### Phase 3: triage of the newly found creatures

- `list --details` reports, per area, how many registry creatures became base / variant /
  abstract and why.
- `batch_build.py` prints creatures **new since the previous list** (diff against the
  committed `docs/creatures.json`), so a new expansion is a visible line in every run.
- Apply the §5 decisions (Mods out of scope; bosses once; taming, mission and escort copies
  are variants), then build.
- Build Dragontopia first (Eclipsar, Umbra, Lumina, Gargantar), then the rest of the new
  base creatures as one incremental batch; fix failures by class, as before.

### Phase 4: material cross-checks from texture and material tags

Each starts as a **check** (warning in the build, counted by the batch); it only drives
behaviour after the batch shows it agrees with what we do now, or explains a known defect.

- **Colour space:** texture `SRGB` vs the colour space we choose from its role (base sRGB;
  masks, normals and packed maps non-colour). A disagreement is a warning; then use the flag.
- **Role:** `CompressionSettings` vs role: `TC_Normalmap` must be a normal; `TC_Masks` /
  `TC_Grayscale` must not be the base colour.
- **Wrap mode:** `AddressX/Y`. We assume wrap (fur UVs span 0–2); `TA_Clamp` or
  `TA_Mirror` on a mask would change the sampling. Check, then honour it in `tex_node`.
- **Inheritance:** material instance `Parent` vs the chain read from bytes; must agree.

### Phase 5 (optional): dependency graph cross-check

- Mesh package → material instances → textures from the registry's dependency graph, compared
  with what discovery reads from imports. A material the registry links that discovery
  misses, or the reverse, is reported. Useful for creatures whose materials are assigned
  outside the mesh (ShoulderDragon's base mesh has none).

## 4. Verification

- Registry creature count and the classification summary are printed by `list --details`
  and recorded in `docs/batch_summary.md`.
- Every creature the old folder scan found must also be in the registry set (one-off check
  when switching over; a missing one is a bug in the new reader).
- Gates are unchanged; a new creature passes only through the same gates as the 240.
- New creatures are not "verified" by passing: region sheets against the wiki and the clip
  contact sheet are still reviewed (HANDOFF, Verification discipline).

## 5. Decisions (user, 2026-11-09)

1. **`/Game/Mods/` (79 creatures): out of scope.** Excluded from the creature set
   (classification `out of scope: Mods`), so they never count as failures.
2. **Bosses: built once.** One build per boss (Rockwell, EndBoss, Dragon boss, …); the
   difficulty copies (`_Easy/_Medium/_Hard`) are variants of it.
3. **Taming-event copies** (`Argent_Character_BP_UmbraTaming`, `LighBacon_…_LuminaTaming`):
   **variants** of their creature.
4. **Mission and escort copies** (Genesis `_Escort`, `_Hunt`, `Ocean_*`): **variants**.

## 6. Out of scope

- Reading material parameter values or the master graph from the registry (not there).
- Variants as separate builds: still "base creatures first"; the classification only
  labels them.
- Replacing the raw-byte readers for mesh, skeleton, colour sets or animation.

## 7. Size

- Phases 1–2: small and mechanical (a registry class, about 80 lines changed in discovery,
  `creatures.json` fields).
- Phase 3: the open-ended part. Classifying 419 newly found BPs and building the new base
  creatures will surface new failure classes, as every batch so far has.
- Phases 4–5: small checks each; their value is confirming what is inferred today.
