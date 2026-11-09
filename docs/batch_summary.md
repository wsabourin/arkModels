# Batch build summary

Generated 2026-11-09 08:04 by `scripts/batch_build.py`; 234 of 234 listed creatures run.

- **pass** (all gates): 71
- **fail**: 163
- **timeout**: 0

Passing is not the same as correct: the gates check structure, motion and that each
region recolours its own area. Region placement still needs the wiki sheet, and
animation the contact sheet (HANDOFF.md, Verification discipline).

## Failures by cause

### 33 × extract :: ERROR: InvalidDataException: <path> colour set definitions not found in the raw bytes

AngelFox, Arthro, Beaver, Bison, DeinotheriumASA, Desmodus, DevilFox, Direbear, Direbear_LL, Direwolf, Direwolf_LL, Enforcer, FireLion, Gacha, GasBags, LanternLizard, LavaGolem, Mammoth, Microraptor, Paracer, Procoptodon, Rhino, Salmon, Sarco, Scout, Sheep, Sinomacrops, SnowMonster, Stag, TerrorBird, Turkey, Yeti, YoungIceFox_DinoCompanion

### 13 × build_blend :: TypeError: 'float' object cannot be interpreted as an integer (build_blend.py:N)

Cerberus, ChalkGolem, Deathworm, IceGolem, Iceworm_Queen, LanternGoat, Leedsichthys, Manticore, Phoenix, RockGolem, RubbleGolem, Titanosaur, Vulture

### 12 × build_blend :: RuntimeError: Error: Cannot read '<file> No such file or directory (build_blend.py:N)

Andrewsarchus, Deinonychus, DesertKaiju, Dinopithecus, DodoRex, Exosuit, MoleRat, Tropeognathus, VRGigant, VRRaptor, VRRex, VRTrike

### 10 × blend gates :: GATE FAIL: region N: recolouring changed no pixels; region N: recolouring changed no pixels

Carno, Eel, Gorilla, Jackalope, Mantis, Moschops, Pachyrhino, Pela, RaceSnow_Saber, Turtle

### 9 × suspect clips (see above) :: SUSPECT <name>: bone l_nostril_exp scaled to (N, N, N)

CrystalWyvern_Blood, CrystalWyvern_Ember, CrystalWyvern_WS, DodoWyvern, Wyvern_Ash, Wyvern_Fire, Wyvern_Ice, Wyvern_Lightning, Wyvern_Poison

### 6 × suspect clips (see above) :: SUSPECT <name>: bone root scaled to (N, N, N)

Axolotl_Small, Dolphin, Plesiosaur, RaceDolphin, ShoulderDragon, camelsaurus

### 6 × blend gates :: GATE FAIL: region N: recolouring changed no pixels

Angler, Lunar_Salmon, Manta, Pachy, Rare_Lunar_Salmon, Tapejara

### 4 × discovery :: InvalidDataException: <path> imports no skeletal mesh (checked <name>)

Ant, Axolotl, Jugbug_Oil, Jugbug_Water

### 3 × suspect clips (see above) :: SUSPECT <name>: bone <name> scaled to (N, N, N)

Acrocanthosaurus, Cryolophosaurus, Xiphactinus_ASA

### 3 × suspect clips (see above) :: SUSPECT <name>: bone c_Back length xN of rest

EndDrone, EndDrone_Lunar, VREndDrone

### 3 × extract :: 

KingKaiju, Oasisaur, Zeppelin

### 3 × suspect clips (see above) :: SUSPECT <name>: bone transformN scaled to (N, N, N)

Daeodon, Equus, VRDaeodon

### 2 × no FAILED line :: 

Helicoprion, SpiderS

### 2 × suspect clips (see above) :: SUSPECT <name>: bone l_handSpur scaled to (N, N, N)

Maelizard, MilkGlider

### 2 × blend gates :: GATE FAIL: aim semantics: Up above Center violated; region N: recolouring changed no pixels

Owl, Piranha

### 2 × blend gates :: GATE FAIL: region N: recolouring changed no pixels; region N: recolouring changed no pixels; region N: recolouring changed no pixels; region N: recolouring chan

BrainSlug, SpaceDolphin

### 2 × suspect clips (see above) :: SUSPECT <name>: bone c_jaw length xN of rest

Pegomastax, Ptero

### 2 × discovery :: InvalidDataException: <path> imports no skeletal mesh (checked <name> -> <name>)

DinoCompanion, IceKaiju

### 1 × suspect clips (see above) :: SUSPECT <name>: bone c_head length xN of rest

Basilisk

### 1 × suspect clips (see above) :: SUSPECT <name>: N of N bones off their usual length: l_Leg_Hip xN (usually xN), l_Leg_KneeN xN (usually xN), l_Leg_KneeN xN (usually xN), l_Leg_Ball xN (usually

LanternBird

### 1 × suspect clips (see above) :: SUSPECT <name>: N bones jump in length: bone Head length jumps xN -> xN between frames N and N; bone <name> length jumps xN -> xN between frames N and N; bone <

LanternPug

### 1 × suspect clips (see above) :: SUSPECT <name>: bone <name> length xN of rest

Xenomorph

### 1 × suspect clips (see above) :: SUSPECT <name>: N bones jump in length: bone <name> length jumps xN -> xN between frames N and N; bone <name> length jumps xN -> xN between frames N and N; bone

Archelon_ASA

### 1 × suspect clips (see above) :: SUSPECT boaratos_attack_gore: bone r_ear_N scaled to (N, N, N)

Boaratos

### 1 × suspect clips (see above) :: SUSPECT <name>: N bones jump in length: bone c_Neck_N length jumps xN -> xN between frames N and N; bone c_Neck_N length jumps xN -> xN between frames N and N; 

Cat

### 1 × extract :: ERROR: InvalidDataException: <path> raw colour set read disagrees with the property parse

Ceratosaurus_ASA

### 1 × suspect clips (see above) :: SUSPECT <name>: bone c_throatinflate length xN of rest

Chameleon

### 1 × suspect clips (see above) :: SUSPECT <name>: bone l_ankle_helper_N scaled to (N, N, N)

DarkPegasus

### 1 × blend gates :: GATE FAIL: region N: recolouring changed no pixels; region N: recolouring changed no pixels; region N: recolouring changed no pixels

DeinosuchusASA

### 1 × suspect clips (see above) :: SUSPECT <name>: bone l_forearm_muscle_inner scaled to (N, N, N)

Dreadnoughtus

### 1 × suspect clips (see above) :: SUSPECT <name>: N bones jump in length: bone c_spine_N length jumps xN -> xN between frames N and N; bone c_tail_N length jumps xN -> xN between frames N and N;

Fasola

### 1 × suspect clips (see above) :: SUSPECT <name>: N bones jump in length: bone c_spine_N length jumps xN -> xN between frames N and N; bone c_neck_N length jumps xN -> xN between frames N and N;

Gigantoraptor

### 1 × suspect clips (see above) :: SUSPECT <name>: bone r_shell_panel_N scaled to (N, N, N)

GrandTortugar

### 1 × suspect clips (see above) :: SUSPECT <name>: bone c_belly_N scaled to (N, N, N)

Shastasaurus

### 1 × suspect clips (see above) :: SUSPECT <name>: bone l_nostril_N scaled to (N, N, N)

ValMegaraptor

### 1 × suspect clips (see above) :: SUSPECT <name>: N bones jump in length: bone l_shoulder length jumps xN -> xN between frames N and N; bone r_clavicle length jumps xN -> xN between frames N and

YiLing

### 1 × blend gates :: GATE FAIL: aim semantics: Up above Center violated; aim semantics: Dwn below Center violated; aim semantics: Lft and Rit on opposite sides violated

ForestKaiju

### 1 × suspect clips (see above) :: SUSPECT <name>: N bones jump in length: bone li_upperShockTarget_JNT length jumps xN -> xN between frames N and N; bone lo_upperShockTarget_JNT length jumps xN 

IceJumper

### 1 × suspect clips (see above) :: SUSPECT <name>: N bones jump in length: bone l_Front_Elbow_Jnt length jumps xN -> xN between frames N and N; bone l_Fingers_N_N_Jnt length jumps xN -> xN betwee

Spindles

### 1 × suspect clips (see above) :: SUSPECT <name>: bone r_claw_fore scaled to (N, N, N)

BogSpider

### 1 × merge_anims :: KeyError: 'animations' (merge_anims.py:N)

Bot

### 1 × suspect clips (see above) :: SUSPECT <name>: bone stomach_bulge_N scaled to (N, N, N)

Cherufe

### 1 × suspect clips (see above) :: SUSPECT <name>: bone throat_pouch scaled to (N, N, N)

GiantTurtle

### 1 × suspect clips (see above) :: SUSPECT <name>: N bones jump in length: bone c_Tail_N_N length jumps xN -> xN between frames N and N; bone c_Tail_N_N length jumps xN -> xN between frames N and

Shapeshifter_Small

### 1 × extract :: ERROR: NullReferenceException: Object reference not set to an instance of an object.

SpaceWhale

### 1 × suspect clips (see above) :: SUSPECT <name>: bone l_footToeCN length xN of rest

LionfishLion

### 1 × suspect clips (see above) :: SUSPECT <name>: bone tentacleFN length xN of rest

Summoner

### 1 × suspect clips (see above) :: SUSPECT <name>: N bones jump in length: bone l_membrane_outer_b_N length jumps xN -> xN between frames N and N; bone l_calf_muscle_N length jumps xN -> xN betwe

Neophyte

### 1 × suspect clips (see above) :: SUSPECT <name>: bone l_antenna_N length xN of rest

HelperBot

### 1 × suspect clips (see above) :: SUSPECT <name>: N bones jump in length: bone c_abdomen_N length jumps xN -> xN between frames N and N; bone c_abdomen_N length jumps xN -> xN between frames N a

JumpingSpider

### 1 × suspect clips (see above) :: SUSPECT <name>: bone l_arm_a_base scaled to (N, N, N)

Palaeoctopus

### 1 × suspect clips (see above) :: SUSPECT <name>: bone l_shoulderFeather_Jnt scaled to (N, N, N)

Parrot

### 1 × suspect clips (see above) :: SUSPECT <name>: bone c_neck_N length xN of rest

Doggo

### 1 × suspect clips (see above) :: SUSPECT <name>: N of N bones off their usual length: c_neckN xN (usually xN), c_neckN xN (usually xN), l_eyeN xN (usually xN), l_eyeN xN (usually xN), l_eyeN xN

Achatina

### 1 × suspect clips (see above) :: SUSPECT <name>: bone r_upperEye scaled to (-N, -N, -N)

Allo

### 1 × suspect clips (see above) :: SUSPECT <name>: bone r_wing_hand_base length xN of rest

Archa

### 1 × suspect clips (see above) :: SUSPECT <name>: N bones jump in length: bone l_bigFingerN length jumps xN -> xN between frames N and N; bone l_miniFingerAN length jumps xN -> xN between frames

Dimorph

### 1 × suspect clips (see above) :: SUSPECT <name>: bone c_neckN length xN of rest

Diplocaulus

### 1 × blend gates :: GATE FAIL: aim semantics: Up above Center violated; aim semantics: Dwn below Center violated

Dragonfly

### 1 × suspect clips (see above) :: SUSPECT <name>: N bones jump in length: bone l_wingFeatherBN length jumps xN -> xN between frames N and N; bone r_clavicle length jumps xN -> xN between frames 

Ichthyornis

### 1 × suspect clips (see above) :: SUSPECT <name>: N bones jump in length: bone r_frontArmWing length jumps xN -> xN between frames N and N; bone l_frontArmWingN length jumps xN -> xN between fra

Quetz

### 1 × suspect clips (see above) :: SUSPECT <name>: N bones jump in length: bone c_tailN length jumps xN -> xN between frames N and N; bone c_tailN length jumps xN -> xN between frames N and N; bo

Rhynio

### 1 × suspect clips (see above) :: SUSPECT <name>: bone c_tongueN length xN of rest

Toad

### 1 × suspect clips (see above) :: SUSPECT <name>: bone c_bodyN scaled to (N, N, N)

Tusoteuthis

## Passing builds with checks that could not run

- aim check skipped (no aim set or no head found): 19: Amargasaurus, BoaFrill, Cnidaria, Concavenator, Crab, Defender, EndTank, EndTank_Lunar, Gigant, Griffin, Jerboa, Kaprosuchus, Mek, Moth, SnowDragon, SpineyLizard, SpiritBear, Stego, Therizino
- no wiki reference (regions not compared): 42: Amargasaurus, Ankylo, Bat, Bee, Bee_Queen, Bigfoot, BoaFrill, BunnyOviraptor, Carcha, CaveWolf, Chalico, ChupaCabra, Cnidaria, Coel, Crab, Defender, Dilo, Dimetro, DungBeetle, Dunkle, EndTank, EndTank_Lunar, FlyingAnt, Galli, Gigant, Griffin, Kentro, Lystro, Monkey, Mosa, Moth, Para, Saber, Sauropod, Scorpion, SnowDragon, SpiderL, SpiderL_VAL, SpineyLizard, SpiritBear, Trike, VRYutyrannus
- review notes (single-bone length jumps): 71: Amargasaurus, Ankylo, Argent, Baryonyx, Basilosaurus, Bat, Bee, Bee_Queen, Bigfoot, BoaFrill, BunnyOviraptor, Carcha, CaveWolf, Chalico, ChupaCabra, Cnidaria, Coel, Compy, Concavenator, Crab, Defender, Dilo, Dimetro, Diplodocus, Dodo, Doed, DungBeetle, Dunkle, EndTank, EndTank_Lunar, FlyingAnt, Galli, Gigant, Griffin, Hesperornis, Hyaenodon, Iguanodon, Jerboa, Kairuku, Kaprosuchus, Kentro, Liopleurodon, Lystro, Mek, Monkey, Mosa, Moth, Otter, Oviraptor, Para, Phiomia, Purlovia, Raptor, Rex, RockDrake, Saber, Sauropod, Scorpion, SnowDragon, SpiderL, SpiderL_VAL, SpineyLizard, Spino, SpiritBear, Stego, Therizino, Thylacoleo, Trike, Troodon, VRYutyrannus, Yutyrannus

## Per creature

| creature | status | step | error | s |
|---|---|---|---|---|
| Achatina | fail | suspect clips (see above) | SUSPECT Achatina-Hide-Idle: 19 of 45 bones off their usual length: c_neck3 x0.23 (usually x1.25), c_neck4 x0.75 (usually | 6 |
| Acrocanthosaurus | fail | suspect clips (see above) | SUSPECT Acro_Idle: bone ChestJiggle_M scaled to (1.03, 1.17, 1.25) | 8 |
| Allo | fail | suspect clips (see above) | SUSPECT Allosaurus-Attack-Gore: bone r_upperEye scaled to (-1, -1, -1) | 13 |
| Amargasaurus | pass |  |  | 22 |
| Andrewsarchus | fail | build_blend | RuntimeError: Error: Cannot read '~/Code/arkModels/output/andrewsarchus/textures/None.png': No such file or di | 13 |
| AngelFox | fail | extract | ERROR: InvalidDataException: ShooterGame/Content/LostColony/Dinos/YoungIceFox/DinoColorSet_IceFox: colour set definition | 3 |
| Angler | fail | blend gates | GATE FAIL: region 4: recolouring changed no pixels | 16 |
| Ankylo | pass |  |  | 24 |
| Ant | fail | discovery | InvalidDataException: ShooterGame/Content/PrimalEarth/Dinos/Ant/Ant_Character_BP imports no skeletal mesh (checked Ant_C | 0 |
| Archa | fail | suspect clips (see above) | SUSPECT Archaeopteryx-Idle_Death_Lft: bone r_wing_hand_base length x4.63 of rest | 8 |
| Archelon_ASA | fail | suspect clips (see above) | SUSPECT Archelon_Idle_Death_Rit_ASA: 3 bones jump in length: bone Tail1_M length jumps x1.49 -> x1.07 between frames 0 a | 8 |
| Argent | pass |  |  | 24 |
| Arthro | fail | extract | ERROR: InvalidDataException: ShooterGame/Content/PrimalEarth/CoreBlueprints/DinoColorSet_Arthro: colour set definitions  | 3 |
| Axolotl | fail | discovery | InvalidDataException: ShooterGame/Content/Packs/TidesOfFortune/Dinos/Axolotl/Axolotl_Character_BP imports no skeletal me | 0 |
| Axolotl_Small | fail | suspect clips (see above) | SUSPECT Axolotl_Pet_Cocoon_In: bone root scaled to (0.72, 0.72, 0.72) | 6 |
| Baryonyx | pass |  |  | 22 |
| Basilisk | fail | suspect clips (see above) | SUSPECT Basilisk_Aim_Dn: bone c_head length x6.25 of rest | 11 |
| Basilosaurus | pass |  |  | 18 |
| Bat | pass |  |  | 25 |
| Beaver | fail | extract | ERROR: InvalidDataException: ShooterGame/Content/PrimalEarth/CoreBlueprints/DinoColorSet_Bigfoot: colour set definitions | 3 |
| Bee | pass |  |  | 17 |
| Bee_Queen | pass |  |  | 18 |
| Bigfoot | pass |  |  | 27 |
| Bison | fail | extract | ERROR: InvalidDataException: ShooterGame/Content/ASA/Dinos/Bison/DinoColorSet_Bison: colour set definitions not found in | 8 |
| BoaFrill | pass |  |  | 22 |
| Boaratos | fail | suspect clips (see above) | SUSPECT boaratos_attack_gore: bone r_ear_001 scaled to (1.27, 1, 1) | 8 |
| BogSpider | fail | suspect clips (see above) | SUSPECT BogSpider_Airbreak: bone r_claw_fore scaled to (0.13, 1, 1) | 13 |
| Bot | fail | merge_anims | KeyError: 'animations' (merge_anims.py:93) | 7 |
| BrainSlug | fail | blend gates | GATE FAIL: region 0: recolouring changed no pixels; region 2: recolouring changed no pixels; region 3: recolouring chang | 23 |
| BunnyOviraptor | pass |  |  | 26 |
| Carcha | pass |  |  | 29 |
| Carno | fail | blend gates | GATE FAIL: region 2: recolouring changed no pixels; region 3: recolouring changed no pixels | 16 |
| Cat | fail | suspect clips (see above) | SUSPECT Cat_Attack_Claw: 3 bones jump in length: bone c_Neck_01 length jumps x1.44 -> x0.98 between frames 20 and 21; bo | 8 |
| CaveWolf | pass |  |  | 33 |
| Ceratosaurus_ASA | fail | extract | ERROR: InvalidDataException: ShooterGame/Content/ASA/Dinos/Ceratosaurus/Dinos/DinoColorSet_Cerato_ASA: raw colour set re | 3 |
| Cerberus | fail | build_blend | TypeError: 'float' object cannot be interpreted as an integer (build_blend.py:91) | 22 |
| Chalico | pass |  |  | 25 |
| ChalkGolem | fail | build_blend | TypeError: 'float' object cannot be interpreted as an integer (build_blend.py:91) | 15 |
| Chameleon | fail | suspect clips (see above) | SUSPECT Chameleon_Charge_Fwd: bone c_throatinflate length x0 of rest | 9 |
| Cherufe | fail | suspect clips (see above) | SUSPECT Cherufe_Fireball_AOE: bone stomach_bulge_1 scaled to (1.14, 1.33, 1) | 8 |
| ChupaCabra | pass |  |  | 26 |
| Cnidaria | pass |  |  | 15 |
| Coel | pass |  |  | 18 |
| Compy | pass |  |  | 19 |
| Concavenator | pass |  |  | 33 |
| Crab | pass |  |  | 24 |
| Cryolophosaurus | fail | suspect clips (see above) | SUSPECT Cryo_Buffed-In1: bone Neck0_M scaled to (1.26, 1.26, 1.26) | 9 |
| CrystalWyvern_Blood | fail | suspect clips (see above) | SUSPECT Wyvern-Fly-Idle: bone l_nostril_exp scaled to (0.87, 0.87, 0.68) | 7 |
| CrystalWyvern_Ember | fail | suspect clips (see above) | SUSPECT Wyvern-Fly-Idle: bone l_nostril_exp scaled to (0.87, 0.87, 0.68) | 8 |
| CrystalWyvern_WS | fail | suspect clips (see above) | SUSPECT Wyvern-Fly-Idle: bone l_nostril_exp scaled to (0.87, 0.87, 0.68) | 8 |
| Daeodon | fail | suspect clips (see above) | SUSPECT Daeodon-Charge-Fwd: bone transform1 scaled to (0.39, 0.39, 0.39) | 8 |
| DarkPegasus | fail | suspect clips (see above) | SUSPECT DarkPegasus_Fall_Loop: bone l_ankle_helper_02 scaled to (0.5, 1, 1) | 8 |
| Deathworm | fail | build_blend | TypeError: 'float' object cannot be interpreted as an integer (build_blend.py:91) | 11 |
| Defender | pass |  |  | 20 |
| Deinonychus | fail | build_blend | RuntimeError: Error: Cannot read '~/Code/arkModels/output/deinonychus/textures/None.png': No such file or dire | 20 |
| DeinosuchusASA | fail | blend gates | GATE FAIL: region 1: recolouring changed no pixels; region 2: recolouring changed no pixels; region 3: recolouring chang | 21 |
| DeinotheriumASA | fail | extract | ERROR: InvalidDataException: ShooterGame/Content/PrimalEarth/CoreBlueprints/DinoColorSet_Bigfoot: colour set definitions | 8 |
| DesertKaiju | fail | build_blend | RuntimeError: Error: Cannot read '~/Code/arkModels/output/desertkaiju/textures/None.png': No such file or dire | 12 |
| Desmodus | fail | extract | ERROR: InvalidDataException: ShooterGame/Content/Fjordur/Dinos/Desmodus/DinoColorSet_Desmodus: colour set definitions no | 3 |
| DevilFox | fail | extract | ERROR: InvalidDataException: ShooterGame/Content/LostColony/Dinos/YoungIceFox/DinoColorSet_IceFox: colour set definition | 3 |
| Dilo | pass |  |  | 21 |
| Dimetro | pass |  |  | 20 |
| Dimorph | fail | suspect clips (see above) | SUSPECT Dimorphodon-Cuddle: 4 bones jump in length: bone l_bigFinger1 length jumps x1.07 -> x1.74 between frames 155 and | 7 |
| DinoCompanion | fail | discovery | InvalidDataException: ShooterGame/Content/Packs/Wasteland/Dinos/CompanionDino/DinoCompanion_Character_BP imports no skel | 0 |
| Dinopithecus | fail | build_blend | RuntimeError: Error: Cannot read '~/Code/arkModels/output/dinopithecus/textures/None.png': No such file or dir | 22 |
| Diplocaulus | fail | suspect clips (see above) | SUSPECT Diplocaulus-Swim-Startled: bone c_neck1 length x4.48 of rest | 7 |
| Diplodocus | pass |  |  | 24 |
| Direbear | fail | extract | ERROR: InvalidDataException: ShooterGame/Content/PrimalEarth/CoreBlueprints/DinoColorSet_Bigfoot: colour set definitions | 3 |
| Direbear_LL | fail | extract | ERROR: InvalidDataException: ShooterGame/Content/PrimalEarth/CoreBlueprints/DinoColorSet_Bigfoot: colour set definitions | 3 |
| Direwolf | fail | extract | ERROR: InvalidDataException: ShooterGame/Content/PrimalEarth/CoreBlueprints/DinoColorSet_WolfFur: colour set definitions | 8 |
| Direwolf_LL | fail | extract | ERROR: InvalidDataException: ShooterGame/Content/PrimalEarth/CoreBlueprints/DinoColorSet_WolfFur: colour set definitions | 8 |
| Dodo | pass |  |  | 17 |
| DodoRex | fail | build_blend | RuntimeError: Error: Cannot read '~/Code/arkModels/output/dodorex/textures/None.png': No such file or director | 13 |
| DodoWyvern | fail | suspect clips (see above) | SUSPECT Wyvern-Fly-Idle: bone l_nostril_exp scaled to (0.87, 0.87, 0.68) | 7 |
| Doed | pass |  |  | 21 |
| Doggo | fail | suspect clips (see above) | SUSPECT WasteDog_Charge_Fwd: bone c_neck_01 length x6.06 of rest | 12 |
| Dolphin | fail | suspect clips (see above) | SUSPECT Dolphin-Torpid-Eat_Wake: bone root scaled to (2, 2, 2) | 7 |
| Dragonfly | fail | blend gates | GATE FAIL: aim semantics: Up above Center violated; aim semantics: Dwn below Center violated | 11 |
| Dreadnoughtus | fail | suspect clips (see above) | SUSPECT Dreadnoughtus_Idle_Death_Bak: bone l_forearm_muscle_inner scaled to (1.35, 1.35, 1.35) | 11 |
| DungBeetle | pass |  |  | 23 |
| Dunkle | pass |  |  | 18 |
| Eel | fail | blend gates | GATE FAIL: region 0: recolouring changed no pixels; region 4: recolouring changed no pixels | 13 |
| EndDrone | fail | suspect clips (see above) | SUSPECT Drone-Attack2-Blast: bone c_Back length x4.33 of rest | 5 |
| EndDrone_Lunar | fail | suspect clips (see above) | SUSPECT Drone-Attack2-Blast: bone c_Back length x4.33 of rest | 5 |
| EndTank | pass |  |  | 23 |
| EndTank_Lunar | pass |  |  | 21 |
| Enforcer | fail | extract | ERROR: InvalidDataException: ShooterGame/Content/Extinction/CoreBlueprints/DinoColorSet_Enforcer: colour set definitions | 8 |
| Equus | fail | suspect clips (see above) | SUSPECT Equus-Attack-Buck: bone transform1 scaled to (0.39, 0.39, 0.39) | 7 |
| Exosuit | fail | build_blend | RuntimeError: Error: Cannot read '~/Code/arkModels/output/exosuit/textures/None.png': No such file or director | 10 |
| Fasola | fail | suspect clips (see above) | SUSPECT Fasolasuchus_Move_Fwd_Death_Fwd: 3 bones jump in length: bone c_spine_02 length jumps x1.72 -> x1.32 between fra | 8 |
| FireLion | fail | extract | ERROR: InvalidDataException: ShooterGame/Content/ASA/Dinos/FireLion/DinoColorSet_FireLion: colour set definitions not fo | 3 |
| FlyingAnt | pass |  |  | 18 |
| ForestKaiju | fail | blend gates | GATE FAIL: aim semantics: Up above Center violated; aim semantics: Dwn below Center violated; aim semantics: Lft and Rit | 18 |
| Gacha | fail | extract | ERROR: InvalidDataException: ShooterGame/Content/Extinction/CoreBlueprints/DinoColorSet_Gacha: colour set definitions no | 3 |
| Galli | pass |  |  | 20 |
| GasBags | fail | extract | ERROR: InvalidDataException: ShooterGame/Content/Extinction/CoreBlueprints/DinoColorSet_GasBags: colour set definitions  | 3 |
| GiantTurtle | fail | suspect clips (see above) | SUSPECT GiantTurtle_Attack_Bubble_Idle: bone throat_pouch scaled to (0.69, 0.69, 0.69) | 9 |
| Gigant | pass |  |  | 34 |
| Gigantoraptor | fail | suspect clips (see above) | SUSPECT Gigantoraptor_Torpid_Idle_Death_Bak: 3 bones jump in length: bone c_spine_05 length jumps x1.7 -> x1.22 between  | 8 |
| Gorilla | fail | blend gates | GATE FAIL: region 1: recolouring changed no pixels; region 5: recolouring changed no pixels | 19 |
| GrandTortugar | fail | suspect clips (see above) | SUSPECT CarrierTurtle_Attack_Tailswipe: bone r_shell_panel_4 scaled to (1.25, 1, 1) | 8 |
| Griffin | pass |  |  | 30 |
| Helicoprion | fail | no FAILED line |  | 9 |
| HelperBot | fail | suspect clips (see above) | SUSPECT HelperBot_Charge_Fwd: bone l_antenna_02 length x0.01 of rest | 8 |
| Hesperornis | pass |  |  | 19 |
| Hyaenodon | pass |  |  | 28 |
| IceGolem | fail | build_blend | TypeError: 'float' object cannot be interpreted as an integer (build_blend.py:91) | 14 |
| IceJumper | fail | suspect clips (see above) | SUSPECT IceJumper_Charge_Fwd: 4 bones jump in length: bone li_upperShockTarget_JNT length jumps x1.89 -> x1.37 between f | 8 |
| IceKaiju | fail | discovery | InvalidDataException: ShooterGame/Content/Extinction/Dinos/IceKaiju/IceKaiju_Character_BP imports no skeletal mesh (chec | 0 |
| Iceworm_Queen | fail | build_blend | TypeError: 'float' object cannot be interpreted as an integer (build_blend.py:91) | 13 |
| Ichthyornis | fail | suspect clips (see above) | SUSPECT Ichthyornis-Ground-Idle_Death_Lft: 5 bones jump in length: bone l_wingFeatherB1 length jumps x1.62 -> x1.14 betw | 7 |
| Iguanodon | pass |  |  | 24 |
| Jackalope | fail | blend gates | GATE FAIL: region 1: recolouring changed no pixels; region 2: recolouring changed no pixels | 24 |
| Jerboa | pass |  |  | 21 |
| Jugbug_Oil | fail | discovery | InvalidDataException: ShooterGame/Content/ScorchedEarth/Dinos/JugBug/Jugbug_Oil_Character_BP imports no skeletal mesh (c | 0 |
| Jugbug_Water | fail | discovery | InvalidDataException: ShooterGame/Content/ScorchedEarth/Dinos/JugBug/Jugbug_Water_Character_BP imports no skeletal mesh  | 0 |
| JumpingSpider | fail | suspect clips (see above) | SUSPECT JumpingSpider_Mount_Fire: 3 bones jump in length: bone c_abdomen_1 length jumps x1 -> x1.54 between frames 7 and | 12 |
| Kairuku | pass |  |  | 18 |
| Kaprosuchus | pass |  |  | 23 |
| Kentro | pass |  |  | 23 |
| KingKaiju | fail | extract |  | 6 |
| LanternBird | fail | suspect clips (see above) | SUSPECT LanternBird-Torpid-Eat: 125 of 125 bones off their usual length: l_Leg_Hip x2 (usually x1), l_Leg_Knee1 x2 (usua | 6 |
| LanternGoat | fail | build_blend | TypeError: 'float' object cannot be interpreted as an integer (build_blend.py:91) | 13 |
| LanternLizard | fail | extract | ERROR: InvalidDataException: ShooterGame/Content/Aberration/CoreBlueprints/DinoColorSet_LanternLizard: colour set defini | 3 |
| LanternPug | fail | suspect clips (see above) | SUSPECT LanternPug-Eat: 3 bones jump in length: bone Head length jumps x1.5 -> x1.96 between frames 18 and 19; bone Tong | 6 |
| LavaGolem | fail | extract | ERROR: InvalidDataException: ShooterGame/Content/Genesis/Dinos/BiomeVariants/Lava_Golem/DinoColorSet_Volcano_Golem: colo | 3 |
| Leedsichthys | fail | build_blend | TypeError: 'float' object cannot be interpreted as an integer (build_blend.py:91) | 11 |
| LionfishLion | fail | suspect clips (see above) | SUSPECT LionfishLion_Dash_Up_End: bone l_footToeC1 length x0.11 of rest | 12 |
| Liopleurodon | pass |  |  | 19 |
| Lunar_Salmon | fail | blend gates | GATE FAIL: region 3: recolouring changed no pixels | 11 |
| Lystro | pass |  |  | 18 |
| Maelizard | fail | suspect clips (see above) | SUSPECT Maelizard_Charge_Fwd: bone l_handSpur scaled to (0.39, 1, 1) | 7 |
| Mammoth | fail | extract | ERROR: InvalidDataException: ShooterGame/Content/PrimalEarth/CoreBlueprints/DinoColorSet_Mammoth: colour set definitions | 3 |
| Manta | fail | blend gates | GATE FAIL: region 5: recolouring changed no pixels | 15 |
| Manticore | fail | build_blend | TypeError: 'float' object cannot be interpreted as an integer (build_blend.py:91) | 15 |
| Mantis | fail | blend gates | GATE FAIL: region 1: recolouring changed no pixels; region 3: recolouring changed no pixels | 20 |
| Mek | pass |  |  | 24 |
| Microraptor | fail | extract | ERROR: InvalidDataException: ShooterGame/Content/PrimalEarth/CoreBlueprints/DinoColorSet_Bigfoot: colour set definitions | 3 |
| MilkGlider | fail | suspect clips (see above) | SUSPECT MilkGlider_Attack_Bellyflop: bone l_handSpur scaled to (0.39, 1, 1) | 7 |
| MoleRat | fail | build_blend | RuntimeError: Error: Cannot read '~/Code/arkModels/output/molerat/textures/None.png': No such file or director | 15 |
| Monkey | pass |  |  | 20 |
| Mosa | pass |  |  | 21 |
| Moschops | fail | blend gates | GATE FAIL: region 2: recolouring changed no pixels; region 3: recolouring changed no pixels | 16 |
| Moth | pass |  |  | 20 |
| Neophyte | fail | suspect clips (see above) | SUSPECT Neophyte_Idle_Death_Fwd: 3 bones jump in length: bone l_membrane_outer_b_01 length jumps x2.88 -> x1.92 between  | 13 |
| Oasisaur | fail | extract |  | 4 |
| Otter | pass |  |  | 20 |
| Oviraptor | pass |  |  | 25 |
| Owl | fail | blend gates | GATE FAIL: aim semantics: Up above Center violated; region 2: recolouring changed no pixels | 26 |
| Pachy | fail | blend gates | GATE FAIL: region 1: recolouring changed no pixels | 16 |
| Pachyrhino | fail | blend gates | GATE FAIL: region 1: recolouring changed no pixels; region 3: recolouring changed no pixels | 18 |
| Palaeoctopus | fail | suspect clips (see above) | SUSPECT Palaeoctopus_Attack_AOE: bone l_arm_a_base scaled to (1, 1.25, 1.25) | 13 |
| Para | pass |  |  | 21 |
| Paracer | fail | extract | ERROR: InvalidDataException: ShooterGame/Content/PrimalEarth/CoreBlueprints/DinoColorSet_Bigfoot: colour set definitions | 3 |
| Parrot | fail | suspect clips (see above) | SUSPECT Parrot_Attack_Bite: bone l_shoulderFeather_Jnt scaled to (0.66, 1, 1) | 7 |
| Pegomastax | fail | suspect clips (see above) | SUSPECT Pegomastax-Mount-Idle_Death_Rit: bone c_jaw length x4.83 of rest | 6 |
| Pela | fail | blend gates | GATE FAIL: region 1: recolouring changed no pixels; region 3: recolouring changed no pixels | 20 |
| Phiomia | pass |  |  | 20 |
| Phoenix | fail | build_blend | TypeError: 'float' object cannot be interpreted as an integer (build_blend.py:91) | 13 |
| Piranha | fail | blend gates | GATE FAIL: aim semantics: Up above Center violated; region 3: recolouring changed no pixels | 13 |
| Plesiosaur | fail | suspect clips (see above) | SUSPECT Plesiosaur-Attack-Bite: bone root scaled to (2, 2, 2) | 7 |
| Procoptodon | fail | extract | ERROR: InvalidDataException: ShooterGame/Content/PrimalEarth/CoreBlueprints/DinoColorSet_Bigfoot: colour set definitions | 3 |
| Ptero | fail | suspect clips (see above) | SUSPECT Ptero-Ground-Move-Fwd_Death_Lft: bone c_jaw length x5.95 of rest | 7 |
| Purlovia | pass |  |  | 20 |
| Quetz | fail | suspect clips (see above) | SUSPECT Quetzalcoatlus-Torpid-Out-Tamed: 3 bones jump in length: bone r_frontArmWing length jumps x1.03 -> x0.59 between | 7 |
| RaceDolphin | fail | suspect clips (see above) | SUSPECT Dolphin-Torpid-Eat_Wake: bone root scaled to (2, 2, 2) | 6 |
| RaceSnow_Saber | fail | blend gates | GATE FAIL: region 2: recolouring changed no pixels; region 3: recolouring changed no pixels | 19 |
| Raptor | pass |  |  | 24 |
| Rare_Lunar_Salmon | fail | blend gates | GATE FAIL: region 3: recolouring changed no pixels | 12 |
| Rex | pass |  |  | 24 |
| Rhino | fail | extract | ERROR: InvalidDataException: ShooterGame/Content/PrimalEarth/CoreBlueprints/DinoColorSet_Bigfoot: colour set definitions | 3 |
| Rhynio | fail | suspect clips (see above) | SUSPECT Rhyniognatha_Fly_Impregnate: 7 bones jump in length: bone c_tail2 length jumps x1.33 -> x1.97 between frames 40  | 12 |
| RockDrake | pass |  |  | 36 |
| RockGolem | fail | build_blend | TypeError: 'float' object cannot be interpreted as an integer (build_blend.py:91) | 14 |
| RubbleGolem | fail | build_blend | TypeError: 'float' object cannot be interpreted as an integer (build_blend.py:91) | 17 |
| Saber | pass |  |  | 21 |
| Salmon | fail | extract | ERROR: InvalidDataException: ShooterGame/Content/PrimalEarth/CoreBlueprints/DinoColorSet_Bigfoot: colour set definitions | 3 |
| Sarco | fail | extract | ERROR: InvalidDataException: ShooterGame/Content/PrimalEarth/CoreBlueprints/DinoColorSet_Sarco: colour set definitions n | 3 |
| Sauropod | pass |  |  | 23 |
| Scorpion | pass |  |  | 20 |
| Scout | fail | extract | ERROR: InvalidDataException: ShooterGame/Content/Extinction/CoreBlueprints/DinoColorSet_Scout: colour set definitions no | 3 |
| Shapeshifter_Small | fail | suspect clips (see above) | SUSPECT Shapeshifter_Small_Move_Fwd_Death_Fwd: 3 bones jump in length: bone c_Tail_01_03 length jumps x1.35 -> x2.38 bet | 13 |
| Shastasaurus | fail | suspect clips (see above) | SUSPECT Shastasaurus_Attack_Knockback_Pulse: bone c_belly_01 scaled to (1.27, 1.27, 1.09) | 10 |
| Sheep | fail | extract | ERROR: InvalidDataException: ShooterGame/Content/PrimalEarth/CoreBlueprints/DinoColorSet_Bigfoot: colour set definitions | 8 |
| ShoulderDragon | fail | suspect clips (see above) | SUSPECT ShoulderDragon_Attack_Breath: bone root scaled to (0.6, 0.6, 0.6) | 6 |
| Sinomacrops | fail | extract | ERROR: InvalidDataException: ShooterGame/Content/LostIsland/Dinos/Sinomacrops/DinoColorSet_Sinomacrops: colour set defin | 3 |
| SnowDragon | pass |  |  | 34 |
| SnowMonster | fail | extract | ERROR: InvalidDataException: ShooterGame/Content/LostColony/Dinos/SnowMonster/DinoColorSet_SnowMonster: colour set defin | 4 |
| SpaceDolphin | fail | blend gates | GATE FAIL: region 1: recolouring changed no pixels; region 2: recolouring changed no pixels; region 3: recolouring chang | 17 |
| SpaceWhale | fail | extract | ERROR: NullReferenceException: Object reference not set to an instance of an object. | 6 |
| SpiderL | pass |  |  | 26 |
| SpiderL_VAL | pass |  |  | 31 |
| SpiderS | fail | no FAILED line |  | 22 |
| Spindles | fail | suspect clips (see above) | SUSPECT Spindles_Move_Fwd_Death_Fwd: 4 bones jump in length: bone l_Front_Elbow_Jnt length jumps x0.84 -> x1.28 between  | 8 |
| SpineyLizard | pass |  |  | 23 |
| Spino | pass |  |  | 26 |
| SpiritBear | pass |  |  | 39 |
| Stag | fail | extract | ERROR: InvalidDataException: ShooterGame/Content/PrimalEarth/CoreBlueprints/DinoColorSet_Bigfoot: colour set definitions | 3 |
| Stego | pass |  |  | 25 |
| Summoner | fail | suspect clips (see above) | SUSPECT CSummoner-Falling: bone tentacleF1 length x0 of rest | 7 |
| Tapejara | fail | blend gates | GATE FAIL: region 2: recolouring changed no pixels | 21 |
| TerrorBird | fail | extract | ERROR: InvalidDataException: ShooterGame/Content/PrimalEarth/CoreBlueprints/DinoColorSet_Bigfoot: colour set definitions | 3 |
| Therizino | pass |  |  | 28 |
| Thylacoleo | pass |  |  | 29 |
| Titanosaur | fail | build_blend | TypeError: 'float' object cannot be interpreted as an integer (build_blend.py:91) | 14 |
| Toad | fail | suspect clips (see above) | SUSPECT Toad-Attack-Stab: bone c_tongue3 length x9.43 of rest | 7 |
| Trike | pass |  |  | 27 |
| Troodon | pass |  |  | 19 |
| Tropeognathus | fail | build_blend | RuntimeError: Error: Cannot read '~/Code/arkModels/output/tropeognathus/textures/None.png': No such file or di | 15 |
| Turkey | fail | extract | ERROR: InvalidDataException: ShooterGame/Content/PrimalEarth/CoreBlueprints/DinoColorSet_Bigfoot: colour set definitions | 3 |
| Turtle | fail | blend gates | GATE FAIL: region 2: recolouring changed no pixels; region 3: recolouring changed no pixels | 15 |
| Tusoteuthis | fail | suspect clips (see above) | SUSPECT Tusoteuthis-Attack-Grab-Out: bone c_body1 scaled to (1.28, 1.28, 1.28) | 7 |
| VRDaeodon | fail | suspect clips (see above) | SUSPECT Daeodon-Charge-Fwd: bone transform1 scaled to (0.39, 0.39, 0.39) | 8 |
| VREndDrone | fail | suspect clips (see above) | SUSPECT Drone-Attack2-Blast: bone c_Back length x4.33 of rest | 5 |
| VRGigant | fail | build_blend | RuntimeError: Error: Cannot read '~/Code/arkModels/output/vrgigant/textures/None.png': No such file or directo | 16 |
| VRRaptor | fail | build_blend | RuntimeError: Error: Cannot read '~/Code/arkModels/output/vrraptor/textures/None.png': No such file or directo | 16 |
| VRRex | fail | build_blend | RuntimeError: Error: Cannot read '~/Code/arkModels/output/vrrex/textures/None.png': No such file or directory  | 11 |
| VRTrike | fail | build_blend | RuntimeError: Error: Cannot read '~/Code/arkModels/output/vrtrike/textures/None.png': No such file or director | 17 |
| VRYutyrannus | pass |  |  | 23 |
| ValMegaraptor | fail | suspect clips (see above) | SUSPECT Megaraptor_Idle_03: bone l_nostril_01 scaled to (1, 1.5, 1.5) | 10 |
| Vulture | fail | build_blend | TypeError: 'float' object cannot be interpreted as an integer (build_blend.py:91) | 13 |
| Wyvern_Ash | fail | suspect clips (see above) | SUSPECT Wyvern-Fly-Idle: bone l_nostril_exp scaled to (0.87, 0.87, 0.68) | 8 |
| Wyvern_Fire | fail | suspect clips (see above) | SUSPECT Wyvern-Fly-Idle: bone l_nostril_exp scaled to (0.87, 0.87, 0.68) | 8 |
| Wyvern_Ice | fail | suspect clips (see above) | SUSPECT Wyvern-Fly-Idle: bone l_nostril_exp scaled to (0.87, 0.87, 0.68) | 8 |
| Wyvern_Lightning | fail | suspect clips (see above) | SUSPECT Wyvern-Fly-Idle: bone l_nostril_exp scaled to (0.87, 0.87, 0.68) | 8 |
| Wyvern_Poison | fail | suspect clips (see above) | SUSPECT Wyvern-Fly-Idle: bone l_nostril_exp scaled to (0.87, 0.87, 0.68) | 8 |
| Xenomorph | fail | suspect clips (see above) | SUSPECT Nameless-Attack-Tendril: bone Tendril_01_02 length x6.57 of rest | 12 |
| Xiphactinus_ASA | fail | suspect clips (see above) | SUSPECT Xiphactinus_Attack_Grab_ASA: bone Jaw_Upper scaled to (1, 1.39, 1.12) | 12 |
| Yeti | fail | extract | ERROR: InvalidDataException: ShooterGame/Content/PrimalEarth/CoreBlueprints/DinoColorSet_Yeti: colour set definitions no | 3 |
| YiLing | fail | suspect clips (see above) | SUSPECT YiLing_Idle_Death_Bak: 3 bones jump in length: bone l_shoulder length jumps x2.26 -> x1.82 between frames 0 and  | 7 |
| YoungIceFox_DinoCompanion | fail | extract | ERROR: InvalidDataException: ShooterGame/Content/LostColony/Dinos/YoungIceFox/DinoColorSet_IceFox: colour set definition | 8 |
| Yutyrannus | pass |  |  | 22 |
| Zeppelin | fail | extract |  | 4 |
| camelsaurus | fail | suspect clips (see above) | SUSPECT Camelsaurus_Move_Eat_Anim: bone root scaled to (2, 2, 2) | 7 |
