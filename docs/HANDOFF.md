# Technical handoff

For a model or developer continuing this project. Read this first, then
[ROADMAP.md](ROADMAP.md) for what is next. [PLAN-generic-extractor.md](PLAN-generic-extractor.md)
is the dated history: every defect found, its root cause and how it was verified.

## 1. What the project does

It turns an **ARK: Survival Ascended** (ASA, Unreal Engine 5) creature, read from the
installed Steam game, into:

- **`output/<name>/`**: the untouched exports (meshes, textures, per-clip animation GLBs,
  material/colour JSON) plus manifests, kept as evidence of how faithful the result is;
- **`output/<name>/<name>.blend`**: the mesh, bones and textures; every animation as its
  own action; the 6 ARK dye regions editable through custom properties and the
  `ark_colors` add-on.

One command: `scripts/build_dino.sh <Dino>`. Generality is measured, not assumed:
`scripts/batch_build.py` builds every base creature and writes `docs/batch_summary.md`
(failures grouped by cause; fix the cause, not the dino). Hand-verified creatures: Raptor, Dodo, Megalodon,
Rex, Argentavis (`Argent --wiki Argentavis`), RockDrake (`RockDrake --wiki Rock_Drake`).

## 2. Ground rules (user decisions; keep them)

- **Never modify game files.** All writes go to the repo (and scratch dirs).
- **`output/` is not in git.** The code is the source of truth; outputs are regenerated.
- **Evidence is kept untouched.** Never overwrite an exported original with a derived
  file; derived things (alpha, tint, layers) are done in shader nodes or as separate files.
- **Use ASA data only.** Wiki references come only from `_ASA` files; ARK: Survival
  Evolved images and colour sets are never used. A dino without wiki data is skipped,
  not failed.
- **Faithful by default, and approximations are labelled.** Where the game's behaviour
  can't be recovered, the closest documented approximation is used and recorded.
- **Commit only when the user asks.** The user reviews results in Blender; report
  honestly what is verified and what is not.
- **Target:** latest Blender (5.2); base dinos now, variants later; eyes are built from the
  game's eye maps (user decision 2026-11-09, replacing "eyes are the user's")
  to replace.

## 3. Repository map

| path | role |
|---|---|
| `scripts/build_dino.sh` | orchestrates everything (see §4) |
| `scripts/game_dir.sh` | ARK install resolution: `ARK_GAME_DIR`, default Steam path, remembered `config/game_dir`, `libraryfolders.vdf` libraries, TTY prompt (remembered); never blocks non-interactive runs |
| `scripts/setup_natives.sh` | fetches the ACL submodule + pinned rtm the natives build needs |
| `tools/ArkExtractor/Program.cs` | CLI verbs (`discover`, `extract`, `mesh`, `textures`, `anims`, `search`); mesh/texture export; the whole animation pipeline |
| `tools/ArkExtractor/Discovery.cs` | asset discovery from package import tables; raw readers for material parameters; manifest; provenance |
| `tools/ArkExtractor/Colors.cs` | colour set + game colour table + region defaults |
| `tools/ArkExtractor/AnimGlbWriter.cs` | writes per-clip GLBs (scaffold mesh + the base file's skin + animation) |
| `tools/ArkExtractor/GlbReader.cs` | reads the base GLB's skin (joint order, inverse bind matrices) |
| `tools/ArkExtractor/Profile.cs` | legacy hand-written profile JSON (`config/raptor.json`), optional override |
| `third_party/CUE4Parse/` | vendored CUE4Parse (UE asset reader) with ASA fixes (§5.6) |
| `third_party/.../CUE4Parse-Natives/` | C++ natives (ACL animation decompression); ACL is a git submodule |
| `scripts/batch_build.py` | builds every base creature in parallel; writes `docs/batch_summary.md/.json` (§1) |
| `scripts/validate_anims.py` | structural/byte validation of clip GLBs, frame counts, timing |
| `scripts/merge_anims.py` | base GLB + all clip GLBs (+ layers) → `<name>_animated.glb` |
| `scripts/fetch_reference.py`, `wiki_candidates.py` | ark.wiki.gg `<Wiki>_PaintRegion<N>_ASA.png` → `reference/` (cached); candidate wiki names per BP |
| `scripts/build_blend.py`, `ark_rig.py` | Blender: assembles the `.blend` from the folder's own files; rig helpers shared by the scripts (head found by structure) |
| `scripts/check_blend.py` | Blender: gates (§9) |
| `scripts/check_eye_wrap.py` | Blender: gate for hemisphere-wrapped eyes (grey fraction of the visible eyeball) |
| `scripts/render_regions.py`, `render_clips.py`, `render_eyes.py` | Blender: review renders |
| `tools/blender_addon/ark_colors/` | Blender extension: region colour panel, timeline sync, clip info |
| `config/Mappings.usmap` | type mappings for unversioned properties (outdated for ASA, see §5) |

## 4. Pipeline (build_dino.sh)

0. Resolve the ARK install (`game_dir.sh`; see the README for the order). Non-interactive
   runs never prompt: they fail with what was searched.
1. `dotnet build -c Release`. **Any `error CS` stops the run.** A failed build otherwise
   leaves the old binary in place and `--no-build` runs would silently use it; this
   happened earlier in the project.
2. `discover <Dino>` (prints the manifest) → output folder wiped (except `reference/`) →
   `extract <Dino>`: writes the manifest (with Steam build id + sha256 of every source
   package), `colors.json`, mesh GLB, textures, `source/`, then every clip.
3. Fails if any clip is suspect (§8.8).
4. `validate_anims.py` → 5. `merge_anims.py` → 6. `fetch_reference.py` →
7. Blender `build_blend.py` → 8. Blender `check_blend.py` (must print `GATE PASS`) →
9. `render_regions.py`, `render_clips.py`, region-vs-wiki sheet.

Takes about 20 s for a small dino and a few minutes for RockDrake (86 clips).

## 5. The core difficulty: unreadable properties, so read raw bytes

ASA ships **unversioned** UE5 IoStore packages (`.utoc/.ucas`; the `.pak` files are
mostly stubs and the "unsupported version 12" warnings are harmless). Unversioned
property streams need a `.usmap` describing every class layout; the public mappings
predate ASA's engine-fork changes, so property parsing **fails or, worse, silently
desyncs** for skeletons, meshes, material instances, some textures and game-data
blueprints. Native (non-property) data after the properties is then read from the
wrong offset.

**The strategy everywhere:** don't trust the property parse. Locate the data by a
**self-verifying binary marker** and read it directly, accepting a candidate only when
its own structure proves it (counts that match, indices that resolve, values that
parse). Each raw reader:

| what | where | marker / validation |
|---|---|---|
| Package imports (discovery) | `Discovery.Imports`, `IoPackage.ImportedPackageIds` (added accessor) | zen header import tables parse fine; classes from export maps |
| Reference skeleton (bone names, parents, ref pose) | `Program.ReadSkeletonRef` | `int32 N, N×{FName, parent}` with parent<i and a single root, then `int32 N, N×FTransform(10 doubles)`; exactly one hit required |
| Translation retargeting modes | `Program.ReadBoneTreeModes` | USkeleton export's first property `BoneTree`: unversioned header, `int32 N`=bone count, N one-field structs (`80 03 01` = default) |
| Material scalar parameters | `Discovery.ReadScalarParameters` | `FName, 0x02, int32 -1, float` (FMaterialParameterInfo global + value). The master's parameter-name table follows the real overrides with the same prefix every **15 bytes**; its "values" are the next entry's bytes (IceFox `Brightness Factor` 6.6e-39 → black fur). `ParameterRecords` drops any match with another 15 bytes before or after it, and values below 1e-6 are rejected (integers or misaligned bytes read as floats). |
| Mesh material slots | `Discovery.MaterialSlots` | `int32 N`, then N × 44-byte records `{import index, FName slot, …}`; every import must be one of the mesh's materials, the array unique |
| Material texture parameters | `Discovery.ReadTextureParameters` | same record, value = negative import index resolving to a Texture |
| Material region colours `Color0..5` | `Discovery.ReadRegionColors` | same record (same table filter), value = FLinearColor (4 floats) |
| Game colour table | `Colors.ReadColorTable` | `COREMEDIA_PrimalGameData_BP`: records `FName + FLinearColor` at fixed stride, anchored by Red=(1,0,0) then Blue=(0,0,1); ID = index+1 |
| Skeletal mesh render data | CUE4Parse `USkeletalMesh` ASA recovery (`FindArkRenderStream`, `FindArkMaterials`, …) | reference-skeleton shape scan at **byte** steps (data is packed), any FName number, single root |
| Texture platform data | CUE4Parse `UTexture2D.FindArkCookedPlatformData` | pixel-format FName (`PF_*`, must parse as `EPixelFormat`) + int64 end offset inside the file |

What does parse normally: `DinoColorSet_*` blueprints (region names + allowed colour
names), `UAnimSequence` headers (frame counts, `RateScale`, additive metadata,
`bForceRootLock`, track maps) and compressed animation streams.

**Debugging technique that worked:** a throwaway C# probe project referencing the
vendored CUE4Parse (`ProjectReference` to `CUE4Parse.csproj` + `CUE4Parse-Conversion.csproj`),
same provider setup as `Program.BuildProvider` (`GAME_ARKSurvivalAscended`,
`FPackageFileVersion(522, 1015)`, `OrdinalIgnoreCase`, usmap, `OodleHelper.Initialize()`).
Dump name maps, export maps, raw bytes around a known FName index; find the record shape;
then write a validated reader. Note that CUE4Parse catches deserialisation errors and
returns **half-built objects**, so a "loaded" object with null fields means a swallowed
error; ArkExtractor's Serilog output shows them (`Could not read <Class> named …`).

### 5.6 Changes in vendored CUE4Parse

All carry comments; `grep -rn GAME_ARKSurvivalAscended third_party/CUE4Parse` finds most.
- `USkeletalMesh.cs`: ASA render-stream recovery (byte-step scan, numbered FNames, single root).
  Material slots (`FindArkMaterialArray`): the count-prefixed `SkeletalMaterials` array
  (int32 count, 44-byte records), any FName number, imports with a material class or an
  unresolvable one; the per-record scan is only a fallback. The old scan alone required
  FName number 0 and a resolved material class: Bison got no slots (`MaterialSlot_N`) and
  ShoulderDragon_Winter got one, so the whole mesh was exported as a single primitive
  with the wings material, silently.
- `UTexture2D.cs`: ASA cooked-platform-data recovery.
- `Legacy/AnimConverter.cs`: a missing scale track defaults to **0** for additive sequences (was 1, which scaled bones ×2).
- `IoPackage.cs`: public `ImportedPackageIds`.
- Other `GAME_ARKSurvivalAscended` branches (`FStaticLODModel.cs`, `FStaticMeshLODResources.cs`, `EGame.cs`, `FPakInfo.cs`) came with the vendored tree; the vendoring commit (`919d01a`) does not separate upstream ASA support from the POC's own edits.
- `CUE4Parse-Natives/CMakeLists.txt`: Linux `.so` install destination.

## 6. Discovery (Discovery.Discover)

Rule: identify things by **structure**, not by name. Every name rule so far broke on
some creature.

- **Creatures come from the asset registry** (`Registry.cs`, `ShooterGame/AssetRegistry.bin`,
  2.6 s): every blueprint whose `NativeParentClass` is `PrimalDinoCharacter`, in any folder
  (Dragontopia uses `Dragons/`) with any file name (`Pteroteuthis_Char_BP`,
  `Lamprey_Character`). An unreadable registry, or one with no such blueprint, is an error.
  `ParentClass` gives each BP's parent. Plan and decisions: `docs/PLAN-registry.md`.
- **Name:** `CreatureName` drops `_Character_BP` (unchanged for every earlier creature:
  `Wyvern_Character_BP_Fire` → `Wyvern_Fire`), else a `_Char`/`_Character` part and a
  trailing `_BP`. `<Name>` resolves against the registry set; several matches prefer
  non-Mods, then PrimalEarth; still ambiguous is an error listing the paths.
- **Classification** (`ListCreatures`, then `list --details` once discovery has run); a
  variant carries its reason in `creatures.json`:
  - `/Game/Mods/` out of scope; name labels (Ghost, Alpha, Tek, Aberrant, Brute, mission
    and biome copies, boss difficulty copies `_Easy/_Med/_Hard`, taming-event copies
    `…Taming`); `/Test…/` folders; actors under `/Structures/` or `/Skills/`; under
    `/Missions/` with a creature parent outside `CoreBlueprints` (Gauntlet `_STA`, outposts).
    Bosses are built once.
  - **Subclass:** class inheritance alone is not variance (Deinonychus extends Raptor,
    Maelizard MilkGlider, Desmodus Tapejara, each with its own mesh). A subclass is a
    variant only if its parent is a creature with a mesh and the subclass imports neither
    a mesh nor a colour set of its own (VR, Lunar, race and Life Labyrinth copies, Rubble
    Golem, Iceworm Queen). Its own colour set makes a creature (Chalk/Ice/Lava Golem, Yeti).
  - **Template:** a BP whose mesh lives in a descendant's folder, not its own, is abstract
    (`Draco_Character_BP` in `Dragons/Base` uses `Eclipsar/Umbra/Umbra`).
  - **Copy** (after discovery): same mesh, colour set **and** materials as its registry
    parent or as the BP its mesh came from (`EndBoss_Character` → EndBossDragon,
    `ScrapGolem_ClubARK` → RockGolem, `Wyvern_Ash` → `Wyvern_Fire`).
  - The batch prints base creatures new or gone since the previous `creatures.json`.
- **Lineage:** a BP often inherits its mesh / colour set from a parent character BP. A
  parent is any imported blueprint class carrying a `PrimalDinoMeshComponent`
  (`Ant_Character_Base`, `Jugbug_Character_BaseBP`, `Wyvern_Character_BP_Base`), never
  the generic `Dino_Character_BP`; walked up to 4 levels, nearest first.
- **Mesh:** candidates come from the whole lineage (a boss BP that imports only its saddle
  must not hide the parent's body). Order: a mesh with clips before one without (saddles,
  hats), then the nearest BP (Desmodus' own mesh before parent Tapejara's), then the most
  animation sequences within it; ties (meshes sharing a skeleton:
  `IceKaiju`, `IceKaijuSaddle`, `SK_IceKaiju_SpawnIn`) go to the exact name, then the name
  contained, then the BP's folder, then a name that does not extend another candidate's
  (`Hyaenodon_Anime` is a variant of `Hyaenodon`), then the **larger package** (the body
  outweighs gear: Direbear_LL's `SK_BearHarness` vs `Direbear_New`), then the shortest name.
  A BP with no mesh import anywhere (IceKaiju loads it at runtime) gets the mesh in **its own
  lineage folders** (never the skeleton's folder, never `CoreBlueprints`) built on the
  skeleton its imported clips use. Searching the skeleton's folder gave a swarm that imports
  human clips `Human_Male_TPV`, after minutes of loading.
- **Abstract parents:** a BP with no mesh that other creature BPs extend (`Axolotl`,
  `DinoCompanion`) is labelled by `list --details` and skipped by the batch. So is a BP
  whose mesh has no material and which names no colour set while subclasses extend it
  (`ShoulderDragon`: the `_Autumn/_Spring/_Summer/_Winter` subclasses import their own
  mesh and colour set); its subclasses are listed and built instead.
- Mesh imports: Skeleton and material instances → each MIC: textures, master, scalar /
  texture / colour parameters. An instance whose parent is another instance
  (`MoleRat_Colorize_Whiskers_MIC` → `MoleRat_Colorize_MIC` → `MI_ASA_ABLantern_Dino`)
  inherits every parameter it does not override; `Master` is the end of the chain.
- Animations = every `AnimSequence` package under the lineage folders and the skeleton's
  folder (plus any the BPs import) whose `ImportedPackageIds` contain the skeleton's
  package id. Classes, not names, filter montages and blendspaces.

Material **blend mode**: `eye` if the name or master contains "eye"; `masked` if it's a
feather/fur/hair master and has an opacity texture; else `opaque`.

**Texture roles** come from the master's **parameter names**, which are consistent across
dinos:

| master | parameter → role |
|---|---|
| `MI_ASA_Dino` (body) | `Albedo Map`→base, `ColorizationMask`→regionMask, `Normal Map`→normal, `Material Map`→packed, `Detail Layer *`→detail |
| `MI_ASA_Dino_Feather` | `Fur Diffuse`→base, `Fur Normal`→normal, `Fur Opacity`→opacity, `Fur PDO`→packed, `_M ProjectedMask`→regionMask, `_L ProjectedMask`→packed, `_BC ProjectedDarken`→projectedBase |
| older fur masters (`MM_GEN_DinoFur_*`, `MM_DinoFur_Colorized_MIC`, `MIC_DinoFur_SplineThicken`) | `DiffuseMap`→base, `NormalMap`→normal, `OpacityMask`→opacity, `ProjectedMask`→regionMask, `ProjectedDarken`→projectedBase |
| any | `Emissive Map`/`EmissiveMap`/`Extra Emissive Map`→emissive (not wired yet), `DetailNormal Map`→detail |
| eye masters | `IrisColor` |

Imports that aren't parameters (shared swatches, `base_black_d`) are kept as evidence
with role `unused`; engine textures (`/Engine/...`) are skipped. File-suffix roles
(`_D`, `_N`, `_M`, `_OP`, …) are only a fallback when no parameters are readable.

## 7. Colour regions

- Six dye regions 0–5. The region mask (`_M`, `ColorizationMask`) encodes them as pure
  hues: **R, G, B, C, Y, M = regions 0–5**; black = untinted. Verified per region against
  wiki `PaintRegion` images on every test dino.
- `DinoColorSet_<X>` gives region names and allowed colour names. Missing indices and
  empty palettes (Megalodon "N/A") = unused regions.
- **Read from raw bytes** (`Colors.ReadColorSetRaw`): the property parse fails on some
  sets (Therizino_new returns an empty object). Layout: the CDO's unversioned header
  (uint16 fragments: skip 7 bits, has-zeros, last, value count) selects
  `ColorSetDefinitions[0..5]`; each element has its own header over {`RegionName` FString
  (optional: Bigfoot's regions have none), `ColorEntryNames` FName array, an optional
  float array (RockDrake; likely random weights, unused)}. Every offset is tried; the
  parse that covers the most bytes wins, and two different parses ending equally far
  throw. The parse that accounts for the most colour entries wins, then the furthest
  end (a header fragment reads part of the records; four zero bytes after a stray header
  read as an empty region that can end past the real parse). A region needs a non-empty
  name or a serialized entry array. Where the property parse works it must agree (compared after dropping regions
  with no colour entries, which cannot be dyed: Sinomacrops "none", Ceratosaurus ""; names
  trimmed). An empty colour set stops the build.
- Region names are free text: an empty FString is length 0; names may hold newlines
  (GasBags "main body\n") or a pasted colour list (Arthro, 479 characters). A name over
  64 characters is labelled `region N` with a warning; the source JSON keeps it.
- Colour names → linear RGB from the game colour table (100 colours, wiki IDs 1–100).
- **Default colour** = the body material's `Color<i>` vector (the game's undyed colour);
  else the feather material's; else the first allowed colour. The source is recorded in
  `colors.json` (`DefaultSource`).
- Shader (node group `ARK Colorize`): `base' = pow(base, Base Color Pow) × gain ×
  ark_base_brightness`. Per region, mix towards `base' × colour` (multiply; overlay and
  colour modes are exposed) by the hue weight × on × strength. Weights: primaries
  `X − max(others)`, secondaries `min(pair) − third`, clamped at 0.
- **Gain** = the instance's `Brightness Factor` when present (Dodo feathers 5.15), else
  normalised so the tinted area's mean `pow(base)` level is 1.6 (calibrated on the Dodo
  feathers). This is an approximation; the master graph can't be read.
- Region colours live in **object custom properties** (`ark_region_<i>_color/_on/_strength`,
  `ark_tint_mode`, `ark_base_brightness`) read by **Attribute (Object)** nodes, so one
  edit recolours every material. `ark_colors_json` on the object holds names, palettes
  (id, name, linear, hex) and defaults for the add-on.
- **Feathers:** the atlas is sampled at UV0 × `Tiling` (Blender V flip: scale about the
  top edge, `v' = T·v + 1 − T`). The region comes from the body mask through **UV2**
  (projected mode) for any fur/feather master, with or without an opacity texture
  (Andrewsarchus fur reads as opaque), when UV2 is real **on that material's faces**
  (a set can be real on the cards and constant on the body). The instance's own
  `ColorizationUVIndex` overrides the channel when the mesh has it (Jackalope fur: 1;
  on UV0, the card atlas layout, the mask scatters region colours as noise). Or, when the feather instance names exactly a "…tip…" region plus
  one other `ColorN` (Raptor), root → tip along the card (`frac(UV0.v)`, smoothstep
  0.55–0.8). Opacity: `Fur Opacity` R > 0.5, dithered.
- **UDIM strips:** some creatures lay their UVs over several UDIM tiles (Lumina 0–4 in U,
  wings in tile 3) and ship one virtual texture holding the tiles side by side (16384×4096,
  exactly 4:1). When a texture is exactly N:1 and the material's faces run past U = 1 but
  stay within N tiles, `tex_node` samples at U/N (a `Mapping` node labelled `UDIM Nx1`).
  Wrapping instead overlays every tile on the whole image (scrambled patches). Square
  textures under UVs past 1 (fur cards) keep wrapping; several rows of tiles stop the
  build. The image size is read from the PNG header (`image.size` is 0 until loaded).
- **Eyes** (`build_eye`), from the eye master's parameters; refraction, iris depth and
  limbus shading become a flat iris on the eyeball surface (approximation):
  - `MM_Dino_Eye_Refractive_Baked` (145 materials): the iris is painted into the **body
    texture** (`IrisColor` = a body base). UV1 marks the iris centre on that texture: one
    constant point per eyeball (Raptor (0.42, 0.64) lands on the painted pupil) or the
    eyeball unwrapped into a small patch (Acrocanthosaurus, Xiphactinus; under 0.1 across).
    When `IrisColor` is a dedicated eye texture instead (Bison, Ceratosaurus) the centre is
    (0.5, 0.5). UV0 is the eyeball's own layout, centred on 0.5. The lookup is
    centre + (UV0 − 0.5) × `DinoIrisUVRadius` ÷ `Iris UV Radius` + `DinoPupilOffset` ×
    `DinoIrisUVRadius` (fractional part; the offset is in texture space, in iris radii:
    GrandTortugar's UV1 sits in a corner and (3.9, −1.95) × 0.0984 lands on its painted eye;
    Bison's 10 × 0.5 is a whole number of widths). Body textures repeat (`TA_Wrap`), eye
    textures clamp. Outside `Iris UV Radius` is the sclera (`DinoScleraColorInner`). No
    usable centre stops the build. A constant corner is an unused UV set. **Hemisphere
    wrap:** when UV1 is one constant point per eyeball and UV0 reaches past the window
    (Raptor: rim 0.358 against `Iris UV Radius` 0.2), the window would leave body scales
    and sclera over most of the visible eyeball; the painted eye then wraps the eyeball's
    hemisphere instead — sampled at anchor + shift + normalise(UV0 − 0.5) × `DinoIrisUVRadius`
    × arcsine(|UV0 − 0.5| ÷ rim) × 2/π, so the texture's iris radius lands on the UV0 rim
    (the silhouette) and the sclera sits only on the eyeball's hidden back (it shares the
    planar UV0). Unwrap-patch eyes and eyes whose UV0 ends at the window keep the mapping
    above; `check_eye_wrap.py` gates the result (grey fraction of the visible eyeball).
  - `MM_Dino_Eye_Refractive_Simple` (8): the same, with the iris point from the
    `Pupil Texcoord` **vector** (UE UV: Turkey (0.712, 0.299) on its body texture, Archelon
    (0.5, 0.5) on a dedicated eye texture), rotated by `Rotate Eye` (turns), mirrored by
    `Flip Eye`. Scaling by `DinoIrisUVRadius` alone shows only the pupil.
  - `MM_Dino_Eye_Refractive_Texture`, `MM_Umbra_Eye`, … (≈40): a dedicated eye texture
    with the iris centred covers the eyeball, sampled at 0.5 + (UV0 − 0.5) ÷ (2 `IrisScale`),
    flipped by `Flip Iris Texture X/Y`, clamped at its edge.
  - No `IrisColor`: dark placeholder with a `WARNING`.
  - Vector parameters are read by `Discovery.ReadVectorParameters` (records 49 bytes apart;
    the scalar reader returns only a vector's first component).
  - Review: `preview/eye.png` (close-up of one eye) from `render_eyes.py`: the camera looks
    from between the eyes outward through one, with its near clip just in front of the eye
    and fur/feather cards see-through, so horns and fur cannot cover it.
- Normal maps: Unreal DirectX-style, so the green channel is flipped.
- Preview exposure: sun 1.5 + world 0.12 reproduces the wiki renders at the game-given
  feather factor. The blend ships this rig (`ARK Sun`, `ARK World`, `ARK Camera`).

## 8. Animation pipeline (Program.RunAnims)

**8.1 Track mapping.** A clip's track map indexes the **USkeleton** bone tree, whose order
differs from the mesh's (e.g. the Raptor skeleton has 4 extra eye bones and puts the
eyelids last). Map skeleton index → name → mesh bone (`skelToMesh`). Mapping by index
scrambled every bone after the first difference; that was the original "messed up
animations" bug.

**8.2 Decoding.**
- **ACL** clips: `DecodeAclAtoms` via native `nReadACLData`, passing the skeleton ref pose
  (padded to the max track index); default sub-tracks come from it. Wrap-optimised
  (looping) clips drop the last frame, which is re-added.
- **Legacy** (`FUECompressedAnimData`): read every track in order, even unmapped ones
  (skipping desyncs the stream). Key times are frame indices (`ToSeconds`). Resample onto
  a uniform grid of **the asset's `NumFrames`**, not the longest track (key-reduced tracks
  have fewer keys). Missing channels fall back to the ref pose, or to the **additive
  identity** for additive clips.

**8.3 Order.** Absolute clips first (cached as additive bases), then additive clips.

**8.4 Retargeting** (`ApplyRetargeting`, absolute clips): per-bone
`EBoneTranslationRetargetingMode` from `BoneTree`. Animation = clip as is (all six dinos,
every bone); Skeleton = mesh translation; AnimationScaled = scaled by mesh/skeleton length;
anything else **throws**.

**8.5 Additives** (`ComposeAdditive`):
- **Base:** `RefPoseType`/`RefPoseSeq`/`RefFrameIndex`. `ABPT_AnimFrame` = that frame of
  another clip; `ABPT_AnimScaled` = that clip time-scaled; `ABPT_RefPose`. An unavailable
  or self-referencing base (Hurt-Big) or `ABPT_LocalAnimFrame` uses the ref pose, with a
  warning.
- **Scale convention:** most additive clips store scale as a delta (0 = unchanged); some
  store the ratio (1 = unchanged) on every bone (Plesiosaur-Attack-Bite legacy,
  Wyvern-Fly-Attack_Fire ACL). `NormaliseAdditiveScale` converts a clip whose scale values
  are ≥95% at 1 and none near 0, with a warning.
- **Stored absolute:** some clips are flagged additive but hold full local poses (an empty
  `ABPT_AnimFrame` base: LanternBird-Torpid-Eat, FireLion_Roar). Composed, every offset
  is added twice (×2 on every bone). `StoredAbsolute` checks first: when ≥90% of the
  translation samples on bones with a rest offset sit closer to the rest offset than to
  zero, the clip is used as absolute (`storedAbsolute: true`, `additive: false` in the
  report) with a warning.
- **Kind:**
  - `AAT_LocalSpaceBase`: `R = d.R × b.R`, `T = b.T + d.T`, `S = b.S × (1 + d.S)`
    (additive scale is a delta; 0 = unchanged).
  - `AAT_RotationOffsetMeshSpace` (aim offsets, Call, Eat-Additive): base rotations
    accumulated to mesh space (rotation only), `ms' = d.R × ms`, back to local;
    translation and scale as local.
  - Anything else **throws**.
- Every bone gets output (mesh-space changes children too).
- **Layers** (local-space only): keyed as `local = rest × (b⁻¹ × d × b)` for Blender NLA
  *Combine* (which computes `lower × upper` in bone space). Exact over the authored base,
  approximate elsewhere.
- CUE4Parse `FQuat *` equals the Hamilton product in UE order (verified on SSE; the
  scalar fallback is commented "idk why").

**8.6 Root lock** (`ApplyRootLock`): `bForceRootLock` replaces the root bone's whole
transform per `RootMotionRootLock` (RefPose / AnimFirstFrame / Zero; others throw). Rex
death clips key root scale 2.43, which the game never shows. `bEnableRootMotion` moves
the actor instead; visually the same as an animated root, so the motion is kept and
recorded.

**8.7 Timing.** `RateScale` is baked into key times (`playbackDuration`). The asset frame
count is kept; the blend runs at 30 fps.

**8.8 Plausibility.** Per clip (`PlausibilityProblem`), on **deforming bones only** (a
vertex weighted to the bone or a bone below it; IK targets and sockets move freely by
design): bone scale beyond ±25%, lengths outside 0.05–4× rest, frame-to-frame length
jumps > 0.4. Each check **fails only when it trips on at least 90% of the deforming
bones (minimum 3)**: every decode error seen moved every bone (additive scale ×2, offsets
applied twice: LanternBird 125 of 125). Authored motion moves a part, sometimes a large
one, checked frame by frame with the mesh intact (Cat_Attack_Claw neck, Diplocaulus
startle, Daeodon/Equus/Stag eye helpers ×2.5, DarkPegasus and Ichthyornis death snaps,
BogSpider legs folding, Acrocanthosaurus "Adrenaline" bones ×1.5); it goes to
`reviewNotes`, printed as `review` lines. Across clips: per-bone
median length consensus; a clip is suspect when ≥3 bones and at least 90% of its bones
are >30% off the consensus (Achatina hiding moves 19 of 45, HelperBot's death 28 of 88,
Palaeoctopus's camouflage curls 66 of 120). Limit, stated honestly: a decode error that
hit only part of the skeleton would pass these two checks; none has been seen, and the
extent gate and the contact sheet remain. Single-bone deviations are authored squash/stretch (Dodo neck while
pecking, RockDrake head while charging) and go to `boneLengthNotes`. Lengths that differ
from the mesh but agree across clips are the animation rig's own proportions (Argentavis
neck joints) and are kept, because the game uses clip translations.

**8.9 Output.**
- Clip GLBs: `EmitClipSamplers` converts UE → glTF.
- Report fields per clip: `codec`, `additiveBase{kind,type,sequence,frame}`, `assetFrames`,
  `rateScale`, `playbackDuration`, `forceRootLock`, `enableRootMotion`, `rootTravel`,
  `seamlessLoop`, `layer`, `suspect`. Top level: `crossClipSuspects`, `boneLengthNotes`,
  `translationRetargeting`, `warnings`.

**Coordinate conversion** (must match CUE4Parse's glTF writer): `ConvT(v) = (x, z, y) × 0.01`
(cm → m, Y/Z swap), `ConvR(q) = normalised (x, z, y, −w)`, `ConvS(s) = (x, z, y)`.
Consecutive quaternions are kept in one hemisphere.

**Single-pose clips:** 2 identical frames in the asset (aim offsets, blink, climb
adjustments) are poses the game blends at runtime. Tagged `ark_kind: pose`.

## 9. Blender assembly and gates

`build_blend.py`:
- **Import:** the scene is set to 30 fps, then `<name>_animated.glb` is imported.
- **Cleanup:** the importer's icosphere bone-shape placeholder is deleted.
- **Colours:** the custom properties are set (§7).
- **Materials:** built from the manifest, matched to mesh slots **case-insensitively**.
  Unnamed GLB slots (`MaterialSlot_N`, when CUE4Parse leaves `SkeletalMaterials` empty:
  Bison, Helicoprion) take their material from the manifest's `materialSlots`, which
  `Discovery.MaterialSlots` reads from the mesh bytes (int32 count, then 44-byte records
  starting with the material's import index and the slot FName; the count must match,
  every import must be one of the mesh's materials, the result must be unique and agree
  with the property parse where that exists; a parse that stops early counts as
  truncated). A material in the slot array that no face uses (Spider-Small fur) is
  skipped with a `WARNING`. Any other unmatched material stops the build.
- **Texture alpha** is loaded as `CHANNEL_PACKED`: Unreal alpha is a data channel
  (emissive or roughness masks), and straight alpha would premultiply the base colour by
  it, which blackened BrainSlug, Eel and Phoenix (base alpha ≈ 0).
- **Placeholders:** a material with no base texture (effect cards, glass: Lumina's fire
  cards, Boaratos' fire cards) is **see-through** (alpha 0, dithered), printed as a
  `WARNING` and tagged `ark_placeholder`; set its Alpha to show it. Opaque grey cards read
  as part of the creature (Lumina's looked like webbing on the legs).
- **Actions:**
  - Each action is rest-filled: every bone channel it doesn't animate gets constant
    identity keys. Blender otherwise keeps the previous action's values, which leaked
    scale between clips.
  - Fake user, manual frame range, `ark_*` metadata (`ark_kind`, `ark_note`,
    `ark_additive_space/base`, `ark_seamless_loop`, `ark_root_motion`, `ark_root_travel_m`,
    `ark_game_speed`, `ark_game_frames`, `ark_codec`).
  - Idle is the active action, the light rig and camera are added, and the file is saved
    with relative texture paths.

Blender 4.4+/5.x **layered actions**: an action only drives an object through a **slot**.
Assign `obj.animation_data.action` **and** `action_slot = action.slots[0]`. Fcurves live
in `action.layers[0].strips[0].channelbags[0]`. If a slot was created for another object
name, rebind its identifier to `"OB" + <armature name>`, or the assignment is silently
inert.

`check_blend.py` gates, each proven to fire on the bug it targets:
- **Textures:** every image loads.
- **Actions:** each action moves; playing every clip then Idle leaves Idle's pose
  bit-identical (switch leak).
- **Extent:** no clip poses the mesh beyond 3× rest size (caught additive scale ×2).
- **Aim semantics:** the head-weighted vertex centroid moves the named way, Up/Dwn/Lft/Rit
  vs Center (caught the mesh-space bug; proven again by swapping Raptor's Up/Dwn). Head
  vertices are those whose weights on the head bone **and every bone below it** sum past
  0.5 (the structural head, e.g. `Neck_Top_Jnt`, carries few weights itself; with only its
  own group the set was empty and 10 creatures failed). Up/Dwn must move by more than 1%
  of the creature's height (Piranha, 0.36 m, raises its head 7 mm), measured on the head
  centroid **or** the head joint (a manta's head subtree is most of its flat body: pitching
  up raises the joint 8 cm while that centroid swings forward); a wrong clip moves both
  the wrong way. Clip names match with `-` or `_` and either
  spelling (`Aim-Down`, `Aim_Left`). The head is found by structure (`scripts/ark_rig.py`:
  common ancestor of the jaw and eye bones; Doedicurus has no head bone).
- **Colours:** rendered from **six views** (four three-quarter views, top, bottom). One
  render per region with that region set to a vivid colour, against an all-grey baseline,
  plus a **mask render**: every material emits its region mask (its own alpha kept, so
  fur/feather cards hide what they hide), which shows where each region is *visibly*
  painted. It samples exactly like the colour renders (filtering, mipmaps, anti-aliasing):
  nearest texels showed specks the colour renders average away (Palaeoctopus). A region
  that **dominates** pixels (weight > 0.5) which recolouring leaves unchanged **fails** (a
  broken shader: black base, zero gain, wrong UV set). A blend of two hues cannot make a
  third dominate (yellow + cyan = green at exactly 0.5), and transition texels (violet:
  magenta 0.64, blue 0.36) tint a dark base too faintly to measure, so neither counts. A
  region dominating under 0.1% of the creature's rendered pixels is a "too small to
  measure" `NOTE` (Pachy: 1 px at a mask edge); a broken body leaves thousands unchanged
  (proven by zeroing the Raptor body's gain). A region painted only on faces no view sees
  is a `NOTE` with its share of the masked faces (sampled at the faces' UVs, wrapped like
  the game's sampler); one painted on no face is a `NOTE` too (it cannot show in game).
  Two regions strongly changing the same pixels fail. Placeholder materials are
  see-through for these renders (Boaratos fire cards covered its dorsal fur).

The add-on (`ark_colors`, Blender extension format):
- **Colours:** per-region palette menus with swatches/IDs and "Game default";
  randomise/reset.
- **Timeline sync:** a `depsgraph_update_post` handler sets the scene range to the active
  action's range (Blender never does this itself).
- **Clip info:** shows the active clip's metadata.

## 10. Pitfalls already paid for (don't repeat)

- **Stale binaries:** always check the build for `error CS` before `--no-build` runs.
- **Ignoring interpretation-changing metadata.** Every field that changes how data is
  read must be handled explicitly or throw: `AdditiveAnimType`, `RefPoseType`,
  `bForceRootLock`/`RootMotionRootLock`, `RateScale`, `EBoneTranslationRetargetingMode`,
  codec, key format.
- **Structural checks prove structure, not correctness.** The additive bugs passed every
  structural check. Look at the renders, clip by clip, against their names.
- **Suspect thresholds** need care: exactly-at-threshold values (×2.0 vs `> 2`) slipped
  through once; authored squash produced false positives. Prefer signatures of the actual
  failure mode (systemic, constant, discontinuous).
- **JSON from C# is PascalCase** for records. `build_blend.lower_keys` camel-cases field
  names but must keep data-keyed dicts verbatim (`Scalars`, `Vectors`, `PackageSha256`). Lowercasing
  `"Brightness Factor"` once silently disabled the gains.
- **Scene frame range doesn't follow the active action**; the "dead space" reports came
  from that, not from the data.
- **Names differ in case** between packages and mesh slots.
- **Wiki images:** the same file size doesn't mean the same image; hash them. Some regions
  show other creatures (Raptor R2 = Tek raptor), so compare defined regions only.
- **Root motion leaves the frame:** deaths and leaps leave a fixed camera; check them with
  a following camera before calling them broken.

## 11. Verification discipline

The user caught defects that gates missed (crumpled aim offsets, exploded additives). For
any change that touches decoding or shading:

1. Run `scripts/build_dino.sh` on Raptor and Dodo (regression) plus the dino concerned.
2. Open `preview/clips.png` and check **every** clip against its name: aim goes the
   named way, deaths fall, nothing crumples or balloons.
3. Open `preview/regions_vs_wiki.png` for colour or material changes.
4. When adding a guard, revert the fix in a scratch build and prove the guard fires
   (done for scale ×2, explode extent, aim semantics).
5. Report what is verified and what is assumed; record approximations in
   PLAN-generic-extractor.md (and the fidelity record once it exists).

## 12. Commands

```bash
python3 scripts/batch_build.py                                # every base creature -> docs/batch_summary.md
python3 scripts/batch_build.py --only Rex,Dodo --no-list      # a subset, current list
dotnet run -c Release --project tools/ArkExtractor -- list --details --json docs/creatures.json
dotnet run -c Release --project tools/ArkExtractor -- imports <package path>   # exports + imports with classes
dotnet run -c Release --project tools/ArkExtractor -- raw <package path> /tmp/x  # bytes + name map for probing
ARK_DUMP_DELTA=<clip> ...anims <Dino>                         # raw additive deltas of one clip
scripts/build_dino.sh Dodo                                    # full pipeline
dotnet run -c Release --project tools/ArkExtractor -- discover Rex            # manifest only
dotnet run -c Release --project tools/ArkExtractor -- search _Character_BP 2000 | grep /Dinos/
ARK_OUT_DIR=/tmp/x dotnet run -c Release --project tools/ArkExtractor -- anims Raptor   # one step, elsewhere
$BLENDER -b output/rex/rex.blend --python scripts/check_blend.py -- /tmp/gate
$BLENDER -b output/rex/rex.blend --python scripts/render_clips.py -- /tmp/clips.png
blender --command extension build --source-dir tools/blender_addon/ark_colors --output-dir dist
```

Local paths in this environment: game at `~/.local/share/Steam/steamapps/common/ARK Survival Ascended`,
Blender at `~/Apps/blender-5.2.3-linux-x64/blender`, .NET at `~/.dotnet` (add it to `PATH`).
