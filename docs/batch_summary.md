# Batch build summary

Generated 2026-11-09 09:56 by `scripts/batch_build.py`; 233 of 233 listed creatures run.

- **pass** (all gates): 132
- **fail**: 101
- **timeout**: 0

Passing is not the same as correct: the gates check structure, motion and that each
region recolours its own area. Region placement still needs the wiki sheet, and
animation the contact sheet (HANDOFF.md, Verification discipline).

## Failures by cause

### 13 × blend gates :: GATE FAIL: region N: recolouring changed no pixels although the masks paint N% of their area with it

Angler, Ant, Boaratos, DeinotheriumASA, FlyingAnt, Gorilla, Mammoth, Pachy, Pela, Phoenix, Ptero, Tapejara, Turtle

### 9 × suspect clips (see above) :: SUSPECT <name>: N bones jump in length: bone neckN_exp length jumps xN -> xN between frames N and N; bone jaw_exp length jumps xN -> xN between frames N and N; 

CrystalWyvern_Blood, CrystalWyvern_Ember, CrystalWyvern_WS, DodoWyvern, Wyvern_Ash, Wyvern_Fire, Wyvern_Ice, Wyvern_Lightning, Wyvern_Poison

### 7 × blend gates :: GATE FAIL: region N: recolouring changed no pixels although the masks paint N% of their area with it; region N: recolouring changed no pixels although the masks

Andrewsarchus, BrainSlug, Dinopithecus, Eel, Jackalope, Pegomastax, SpaceDolphin

### 5 × suspect clips (see above) :: SUSPECT <name>: N bones scaled: bone <name> scaled to (N, N, N); bone <name> scaled to (N, N, N); bone <name> scaled to (N, N, N)

Acrocanthosaurus, Cryolophosaurus, IceKaiju, Jugbug_Oil, Jugbug_Water

### 4 × suspect clips (see above) :: SUSPECT <name>: N bones scaled: bone transformN scaled to (N, N, N); bone l_upperEye scaled to (N, N, N); bone transformN scaled to (N, N, N)

Daeodon, Equus, Stag, VRDaeodon

### 3 × build_blend :: 

Bison, Helicoprion, SpiderS

### 3 × blend gates :: GATE FAIL: aim semantics: Up above Center violated; aim semantics: Dwn below Center violated; aim semantics: Lft and Rit on opposite sides violated

Direbear_LL, KingKaiju, Scout

### 3 × extract :: ERROR: InvalidDataException: <path> colour set definitions not found in the raw bytes

Arthro, GasBags, Sinomacrops

### 2 × blend gates :: GATE FAIL: aim semantics: Up above Center violated; aim semantics: Dwn below Center violated; aim semantics: Lft and Rit on opposite sides violated; region N: r

Enforcer, Microraptor

### 1 × suspect clips (see above) :: SUSPECT <name>: N of N bones off their usual length: l_Leg_Hip xN (usually xN), l_Leg_KneeN xN (usually xN), l_Leg_KneeN xN (usually xN), l_Leg_Ball xN (usually

LanternBird

### 1 × suspect clips (see above) :: SUSPECT <name>: N bones far from their rest length: bone c_Tongue_N_N length xN of rest; bone c_Tongue_N_N length xN of rest; bone c_Tongue_N_N length xN of res

LanternLizard

### 1 × suspect clips (see above) :: SUSPECT <name>: N bones jump in length: bone Head length jumps xN -> xN between frames N and N; bone <name> length jumps xN -> xN between frames N and N; bone <

LanternPug

### 1 × suspect clips (see above) :: SUSPECT <name>: N bones far from their rest length: bone <name> length xN of rest; bone <name> length xN of rest; bone <name> length xN of rest

Xenomorph

### 1 × suspect clips (see above) :: SUSPECT <name>: N bones jump in length: bone <name> length jumps xN -> xN between frames N and N; bone <name> length jumps xN -> xN between frames N and N; bone

Archelon_ASA

### 1 × suspect clips (see above) :: SUSPECT <name>: N bones jump in length: bone c_Neck_N length jumps xN -> xN between frames N and N; bone c_Neck_N length jumps xN -> xN between frames N and N; 

Cat

### 1 × extract :: ERROR: InvalidDataException: <path> raw colour set read disagrees with the property parse

Ceratosaurus_ASA

### 1 × suspect clips (see above) :: SUSPECT <name>: N bones far from their rest length: bone c_throatinflate length xN of rest; bone c_tongue_N length xN of rest; bone c_tongue_N length xN of rest

Chameleon

### 1 × suspect clips (see above) :: SUSPECT <name>: N bones scaled: bone l_ankle_helper_N scaled to (N, N, N); bone l_wrist_helper_N scaled to (N, N, N); bone r_wrist_helper_N scaled to (N, N, N)

DarkPegasus

### 1 × suspect clips (see above) :: SUSPECT <name>: N bones scaled: bone l_forearm_muscle_inner scaled to (N, N, N); bone l_forearm_muscle_outer scaled to (N, N, N); bone l_clavicle_muscle scaled 

Dreadnoughtus

### 1 × suspect clips (see above) :: SUSPECT <name>: N bones jump in length: bone c_spine_N length jumps xN -> xN between frames N and N; bone c_tail_N length jumps xN -> xN between frames N and N;

Fasola

### 1 × suspect clips (see above) :: SUSPECT <name>: N of N bones off their usual length: c_backN xN (usually xN), c_backN xN (usually xN), c_backN xN (usually xN), c_neckN xN (usually xN), c_neckN

FireLion

### 1 × suspect clips (see above) :: SUSPECT <name>: N bones jump in length: bone c_spine_N length jumps xN -> xN between frames N and N; bone c_neck_N length jumps xN -> xN between frames N and N;

Gigantoraptor

### 1 × suspect clips (see above) :: SUSPECT <name>: N bones scaled: bone r_shell_panel_N scaled to (N, N, N); bone r_shell_panel_NA scaled to (N, N, N); bone r_shell_panel_NB scaled to (N, N, N)

GrandTortugar

### 1 × suspect clips (see above) :: SUSPECT <name>: N bones scaled: bone l_handSpur scaled to (N, N, N); bone r_handSpur scaled to (N, N, N); bone l_footSpur scaled to (N, N, N)

Maelizard

### 1 × suspect clips (see above) :: SUSPECT <name>: N bones scaled: bone root scaled to (N, N, N); bone l_nostril_N scaled to (N, N, N); bone r_nostril_N scaled to (N, N, N)

ShoulderDragon

### 1 × suspect clips (see above) :: SUSPECT <name>: N bones scaled: bone l_finger_index_N scaled to (N, N, N); bone l_finger_middle_N scaled to (N, N, N); bone l_finger_little_N scaled to (N, N, N

ValMegaraptor

### 1 × suspect clips (see above) :: SUSPECT <name>: N bones jump in length: bone l_shoulder length jumps xN -> xN between frames N and N; bone r_clavicle length jumps xN -> xN between frames N and

YiLing

### 1 × suspect clips (see above) :: SUSPECT <name>: N bones jump in length: bone lf_frontStrapB_Jnt length jumps xN -> xN between frames N and N; bone lf_frontStrapC_Jnt length jumps xN -> xN betw

Gacha

### 1 × suspect clips (see above) :: SUSPECT <name>: N bones jump in length: bone li_upperShockTarget_JNT length jumps xN -> xN between frames N and N; bone lo_upperShockTarget_JNT length jumps xN 

IceJumper

### 1 × blend gates :: GATE FAIL: aim semantics: Up above Center violated; region N: recolouring changed no pixels although the masks paint N% of their area with it

Owl

### 1 × suspect clips (see above) :: SUSPECT <name>: N bones jump in length: bone l_Front_Elbow_Jnt length jumps xN -> xN between frames N and N; bone l_Fingers_N_N_Jnt length jumps xN -> xN betwee

Spindles

### 1 × suspect clips (see above) :: SUSPECT <name>: N bones scaled: bone l_membrane_outer_f_N scaled to (N, N, N); bone l_membrane_outer_g_N scaled to (N, N, N); bone l_membrane_outer_g_N scaled t

Desmodus

### 1 × suspect clips (see above) :: SUSPECT <name>: N bones scaled: bone r_claw_fore scaled to (N, N, N); bone r_claw_mid scaled to (N, N, N); bone r_claw_back scaled to (N, N, N)

BogSpider

### 1 × suspect clips (see above) :: SUSPECT <name>: N bones scaled: bone stomach_bulge_N scaled to (N, N, N); bone thoat_pouch_N scaled to (N, N, N); bone thoat_pouch_N scaled to (N, N, N)

Cherufe

### 1 × suspect clips (see above) :: SUSPECT <name>: N bones scaled: bone throat_pouch scaled to (N, N, N); bone r_jowel_N scaled to (N, N, N); bone r_jowel_N scaled to (N, N, N)

GiantTurtle

### 1 × suspect clips (see above) :: SUSPECT <name>: N bones jump in length: bone c_Tail_N_N length jumps xN -> xN between frames N and N; bone c_Tail_N_N length jumps xN -> xN between frames N and

Shapeshifter_Small

### 1 × suspect clips (see above) :: SUSPECT <name>: N bones scaled: bone root scaled to (N, N, N); bone pelvis scaled to (N, N, N); bone spine_N scaled to (N, N, N)

SpaceWhale

### 1 × suspect clips (see above) :: SUSPECT <name>: N bones far from their rest length: bone l_footToeCN length xN of rest; bone r_footToeCN length xN of rest; bone r_footToeBN length xN of rest

LionfishLion

### 1 × suspect clips (see above) :: SUSPECT <name>: N bones scaled: bone l_handSpur scaled to (N, N, N); bone l_handSpur_Membrane scaled to (N, N, N); bone r_handSpur scaled to (N, N, N)

MilkGlider

### 1 × suspect clips (see above) :: SUSPECT <name>: N bones far from their rest length: bone eyeF_bottomLid length xN of rest; bone eyeA_bottomLid length xN of rest; bone eyeB_bottomLid length xN 

Summoner

### 1 × suspect clips (see above) :: SUSPECT <name>: N bones jump in length: bone c_head_energydreads_N length jumps xN -> xN between frames N and N; bone l_haed_energydreads_a_N length jumps xN ->

AngelFox

### 1 × suspect clips (see above) :: SUSPECT <name>: N bones jump in length: bone l_membrane_outer_b_N length jumps xN -> xN between frames N and N; bone l_calf_muscle_N length jumps xN -> xN betwe

Neophyte

### 1 × suspect clips (see above) :: SUSPECT <name>: N bones jump in length: bone c_neck_N length jumps xN -> xN between frames N and N; bone c_neck_N length jumps xN -> xN between frames N and N; 

YoungIceFox_DinoCompanion

### 1 × suspect clips (see above) :: SUSPECT <name>: N of N bones off their usual length: l_front_retract xN (usually xN), l_back_retract xN (usually xN), r_back_retract xN (usually xN), r_front_re

Oasisaur

### 1 × suspect clips (see above) :: SUSPECT <name>: N bones far from their rest length: bone l_antenna_N length xN of rest; bone l_antenna_N length xN of rest; bone l_chimney_N length xN of rest

HelperBot

### 1 × suspect clips (see above) :: SUSPECT <name>: N bones jump in length: bone c_abdomen_N length jumps xN -> xN between frames N and N; bone c_abdomen_N length jumps xN -> xN between frames N a

JumpingSpider

### 1 × suspect clips (see above) :: SUSPECT <name>: N bones scaled: bone l_arm_a_base scaled to (N, N, N); bone c_siphon_N scaled to (N, N, N); bone c_siphon_N scaled to (N, N, N)

Palaeoctopus

### 1 × suspect clips (see above) :: SUSPECT <name>: N bones jump in length: bone l_Wing_ElbowN_Jnt length jumps xN -> xN between frames N and N; bone l_feathersB_N_N_Jnt length jumps xN -> xN betw

Parrot

### 1 × suspect clips (see above) :: SUSPECT <name>: N bones jump in length: bone c_neck_N length jumps xN -> xN between frames N and N; bone l_thigh_muscle_N length jumps xN -> xN between frames N

Doggo

### 1 × suspect clips (see above) :: SUSPECT <name>: N of N bones off their usual length: c_neckN xN (usually xN), c_neckN xN (usually xN), l_eyeN xN (usually xN), l_eyeN xN (usually xN), l_eyeN xN

Achatina

### 1 × suspect clips (see above) :: SUSPECT <name>: N bones scaled: bone r_upperEye scaled to (-N, -N, -N); bone r_eye scaled to (-N, -N, -N); bone r_lowerEye scaled to (-N, -N, -N)

Allo

### 1 × suspect clips (see above) :: SUSPECT <name>: N bones jump in length: bone l_Wing_Clavicle length jumps xN -> xN between frames N and N; bone l_Wing_Shoulder length jumps xN -> xN between fr

Archa

### 1 × suspect clips (see above) :: SUSPECT <name>: N bones jump in length: bone l_bigFingerN length jumps xN -> xN between frames N and N; bone l_miniFingerAN length jumps xN -> xN between frames

Dimorph

### 1 × suspect clips (see above) :: SUSPECT <name>: N bones jump in length: bone c_backN length jumps xN -> xN between frames N and N; bone c_neckN length jumps xN -> xN between frames N and N; bo

Diplocaulus

### 1 × blend gates :: GATE FAIL: aim semantics: Up above Center violated; aim semantics: Dwn below Center violated

Dragonfly

### 1 × suspect clips (see above) :: SUSPECT <name>: N bones jump in length: bone l_wingFeatherBN length jumps xN -> xN between frames N and N; bone r_clavicle length jumps xN -> xN between frames 

Ichthyornis

### 1 × blend gates :: GATE FAIL: aim semantics: Up above Center violated

Piranha

### 1 × suspect clips (see above) :: SUSPECT <name>: N bones jump in length: bone r_frontArmWing length jumps xN -> xN between frames N and N; bone l_frontArmWingN length jumps xN -> xN between fra

Quetz

### 1 × suspect clips (see above) :: SUSPECT <name>: N bones jump in length: bone c_tailN length jumps xN -> xN between frames N and N; bone c_tailN length jumps xN -> xN between frames N and N; bo

Rhynio

### 1 × suspect clips (see above) :: SUSPECT <name>: N bones far from their rest length: bone c_tongueN length xN of rest; bone c_tongueN length xN of rest; bone c_tongueN length xN of rest

Toad

### 1 × suspect clips (see above) :: SUSPECT <name>: N bones scaled: bone c_bodyN scaled to (N, N, N); bone c_bodyN scaled to (N, N, N); bone c_bodyN scaled to (N, N, N)

Tusoteuthis

## Passing builds with checks that could not run

- aim check skipped (no aim set or no head found): 40: Amargasaurus, Axolotl_Small, Basilisk, BoaFrill, Cerberus, Cnidaria, Concavenator, Crab, Deathworm, Defender, Deinonychus, DeinosuchusASA, DesertKaiju, DevilFox, EndDrone, EndDrone_Lunar, EndTank, EndTank_Lunar, Exosuit, Gigant, Griffin, Iceworm_Queen, Jerboa, Kaprosuchus, Mek, Moth, Sarco, Shastasaurus, SnowDragon, SnowMonster, SpineyLizard, SpiritBear, Stego, Therizino, VREndDrone, VRGigant, Vulture, Xiphactinus_ASA, Zeppelin, camelsaurus
- no wiki reference (regions not compared): 89: Amargasaurus, Ankylo, Axolotl_Small, Bat, Beaver, Bee, Bee_Queen, Bigfoot, BoaFrill, Bot, BunnyOviraptor, Carcha, Carno, CaveWolf, Cerberus, Chalico, ChalkGolem, ChupaCabra, Cnidaria, Coel, Crab, Defender, DeinosuchusASA, DesertKaiju, DevilFox, Dilo, Dimetro, DinoCompanion, Direbear, Direwolf_LL, DodoRex, Dolphin, DungBeetle, Dunkle, EndDrone, EndDrone_Lunar, EndTank, EndTank_Lunar, Exosuit, ForestKaiju, Galli, Gigant, Griffin, IceGolem, Iceworm_Queen, Kentro, LanternGoat, LavaGolem, Lunar_Salmon, Lystro, Manticore, MoleRat, Monkey, Mosa, Moth, Pachyrhino, Para, Paracer, RaceDolphin, RaceSnow_Saber, Rare_Lunar_Salmon, Rhino, RockGolem, RubbleGolem, Saber, Salmon, Sauropod, Scorpion, Sheep, SnowDragon, SnowMonster, SpiderL, SpiderL_VAL, SpineyLizard, SpiritBear, TerrorBird, Trike, Tropeognathus, Turkey, VREndDrone, VRGigant, VRRaptor, VRRex, VRTrike, VRYutyrannus, Xiphactinus_ASA, Yeti, Zeppelin, camelsaurus
- review notes (one or two bones scaled, stretched or jumping): 132: Amargasaurus, Ankylo, Argent, Axolotl_Small, Baryonyx, Basilisk, Basilosaurus, Bat, Beaver, Bee, Bee_Queen, Bigfoot, BoaFrill, Bot, BunnyOviraptor, Carcha, Carno, CaveWolf, Cerberus, Chalico, ChalkGolem, ChupaCabra, Cnidaria, Coel, Compy, Concavenator, Crab, Deathworm, Defender, Deinonychus, DeinosuchusASA, DesertKaiju, DevilFox, Dilo, Dimetro, DinoCompanion, Diplodocus, Direbear, Direwolf, Direwolf_LL, Dodo, DodoRex, Doed, Dolphin, DungBeetle, Dunkle, EndDrone, EndDrone_Lunar, EndTank, EndTank_Lunar, Exosuit, ForestKaiju, Galli, Gigant, Griffin, Hesperornis, Hyaenodon, IceGolem, Iceworm_Queen, Iguanodon, Jerboa, Kairuku, Kaprosuchus, Kentro, LanternGoat, LavaGolem, Leedsichthys, Liopleurodon, Lunar_Salmon, Lystro, Manta, Manticore, Mantis, Mek, MoleRat, Monkey, Mosa, Moschops, Moth, Otter, Oviraptor, Pachyrhino, Para, Paracer, Phiomia, Plesiosaur, Procoptodon, Purlovia, RaceDolphin, RaceSnow_Saber, Raptor, Rare_Lunar_Salmon, Rex, Rhino, RockDrake, RockGolem, RubbleGolem, Saber, Salmon, Sarco, Sauropod, Scorpion, Shastasaurus, Sheep, SnowDragon, SnowMonster, SpiderL, SpiderL_VAL, SpineyLizard, Spino, SpiritBear, Stego, TerrorBird, Therizino, Thylacoleo, Titanosaur, Trike, Troodon, Tropeognathus, Turkey, VREndDrone, VRGigant, VRRaptor, VRRex, VRTrike, VRYutyrannus, Vulture, Xiphactinus_ASA, Yeti, Yutyrannus, Zeppelin, camelsaurus
- warnings (e.g. material without a base texture, flat placeholder): 12: Deathworm, DeinosuchusASA, DesertKaiju, Exosuit, Iceworm_Queen, VREndDrone, VRGigant, VRRaptor, VRRex, VRTrike, Xiphactinus_ASA, Zeppelin
- regions defined but painted in no mask: 41: Beaver, Bigfoot, Carno, Cerberus, ChalkGolem, Deathworm, Deinonychus, DeinosuchusASA, DesertKaiju, DevilFox, Direbear, Direwolf, Direwolf_LL, IceGolem, Iceworm_Queen, LanternGoat, LavaGolem, Lunar_Salmon, Manta, Mantis, Moschops, Pachyrhino, Paracer, Procoptodon, RaceSnow_Saber, Rare_Lunar_Salmon, Rhino, RockGolem, RubbleGolem, Salmon, Sarco, Sheep, TerrorBird, Titanosaur, Tropeognathus, VRGigant, VRRaptor, VRRex, Vulture, Xiphactinus_ASA, Yeti

## Per creature

| creature | status | step | error | s |
|---|---|---|---|---|
| Achatina | fail | suspect clips (see above) | SUSPECT Achatina-Hide-Idle: 19 of 45 bones off their usual length: c_neck3 x0.23 (usually x1.25), c_neck4 x0.75 (usually | 7 |
| Acrocanthosaurus | fail | suspect clips (see above) | SUSPECT Acro_AdrenalineSwelling_Additive: 10 bones scaled: bone HeadAdrenaline_M scaled to (1.5, 1.5, 1.5); bone Neck4Ad | 8 |
| Allo | fail | suspect clips (see above) | SUSPECT Allosaurus-Attack-Gore: 4 bones scaled: bone r_upperEye scaled to (-1, -1, -1); bone r_eye scaled to (-1, -1, -1 | 13 |
| Amargasaurus | pass |  |  | 27 |
| Andrewsarchus | fail | blend gates | GATE FAIL: region 2: recolouring changed no pixels although the masks paint 6.1% of their area with it; region 3: recolo | 22 |
| AngelFox | fail | suspect clips (see above) | SUSPECT AngelFox_Move_Fwd_Death_Lft: 4 bones jump in length: bone c_head_energydreads_06 length jumps x1.15 -> x1.59 bet | 9 |
| Angler | fail | blend gates | GATE FAIL: region 4: recolouring changed no pixels although the masks paint 0.1% of their area with it | 13 |
| Ankylo | pass |  |  | 28 |
| Ant | fail | blend gates | GATE FAIL: region 1: recolouring changed no pixels although the masks paint 0.0% of their area with it | 12 |
| Archa | fail | suspect clips (see above) | SUSPECT Archaeopteryx-Idle_Death_Lft: 6 bones jump in length: bone l_Wing_Clavicle length jumps x1.83 -> x1.15 between f | 8 |
| Archelon_ASA | fail | suspect clips (see above) | SUSPECT Archelon_Idle_Death_Rit_ASA: 3 bones jump in length: bone Tail1_M length jumps x1.49 -> x1.07 between frames 0 a | 8 |
| Argent | pass |  |  | 31 |
| Arthro | fail | extract | ERROR: InvalidDataException: ShooterGame/Content/PrimalEarth/CoreBlueprints/DinoColorSet_Arthro: colour set definitions  | 3 |
| Axolotl_Small | pass |  |  | 24 |
| Baryonyx | pass |  |  | 22 |
| Basilisk | pass |  |  | 28 |
| Basilosaurus | pass |  |  | 20 |
| Bat | pass |  |  | 31 |
| Beaver | pass |  |  | 24 |
| Bee | pass |  |  | 16 |
| Bee_Queen | pass |  |  | 17 |
| Bigfoot | pass |  |  | 37 |
| Bison | fail | build_blend |  | 23 |
| BoaFrill | pass |  |  | 21 |
| Boaratos | fail | blend gates | GATE FAIL: region 1: recolouring changed no pixels although the masks paint 3.3% of their area with it | 35 |
| BogSpider | fail | suspect clips (see above) | SUSPECT BogSpider_Airbreak: 6 bones scaled: bone r_claw_fore scaled to (0.13, 1, 1); bone r_claw_mid scaled to (0.03, 1, | 14 |
| Bot | pass |  |  | 76 |
| BrainSlug | fail | blend gates | GATE FAIL: region 0: recolouring changed no pixels although the masks paint 22.5% of their area with it; region 2: recol | 24 |
| BunnyOviraptor | pass |  |  | 27 |
| Carcha | pass |  |  | 33 |
| Carno | pass |  |  | 22 |
| Cat | fail | suspect clips (see above) | SUSPECT Cat_Attack_Claw: 3 bones jump in length: bone c_Neck_01 length jumps x1.44 -> x0.98 between frames 20 and 21; bo | 8 |
| CaveWolf | pass |  |  | 30 |
| Ceratosaurus_ASA | fail | extract | ERROR: InvalidDataException: ShooterGame/Content/ASA/Dinos/Ceratosaurus/Dinos/DinoColorSet_Cerato_ASA: raw colour set re | 3 |
| Cerberus | pass |  |  | 51 |
| Chalico | pass |  |  | 29 |
| ChalkGolem | pass |  |  | 26 |
| Chameleon | fail | suspect clips (see above) | SUSPECT Chameleon_Charge_Fwd: 5 bones far from their rest length: bone c_throatinflate length x0 of rest; bone c_tongue_ | 10 |
| Cherufe | fail | suspect clips (see above) | SUSPECT Cherufe_Fireball_AOE: 5 bones scaled: bone stomach_bulge_1 scaled to (1.14, 1.33, 1); bone thoat_pouch_1 scaled  | 9 |
| ChupaCabra | pass |  |  | 26 |
| Cnidaria | pass |  |  | 14 |
| Coel | pass |  |  | 17 |
| Compy | pass |  |  | 18 |
| Concavenator | pass |  |  | 37 |
| Crab | pass |  |  | 23 |
| Cryolophosaurus | fail | suspect clips (see above) | SUSPECT Cryo_Buffed-In1: 3 bones scaled: bone Neck0_M scaled to (1.26, 1.26, 1.26); bone ShoulderIKControl_R scaled to ( | 9 |
| CrystalWyvern_Blood | fail | suspect clips (see above) | SUSPECT Wyvern-Torpid-Idle_Death_Bak: 3 bones jump in length: bone neck0_exp length jumps x6.02 -> x5.22 between frames  | 8 |
| CrystalWyvern_Ember | fail | suspect clips (see above) | SUSPECT Wyvern-Torpid-Idle_Death_Bak: 3 bones jump in length: bone neck0_exp length jumps x6.02 -> x5.22 between frames  | 8 |
| CrystalWyvern_WS | fail | suspect clips (see above) | SUSPECT Wyvern-Torpid-Idle_Death_Bak: 3 bones jump in length: bone neck0_exp length jumps x6.02 -> x5.22 between frames  | 8 |
| Daeodon | fail | suspect clips (see above) | SUSPECT Daeodon-Charge-Fwd: 8 bones scaled: bone transform1 scaled to (0.39, 0.39, 0.39); bone l_upperEye scaled to (2.5 | 8 |
| DarkPegasus | fail | suspect clips (see above) | SUSPECT DarkPegasus_Fly_Attack_DarkWind: 4 bones scaled: bone l_ankle_helper_02 scaled to (0.5, 1, 1); bone l_wrist_help | 8 |
| Deathworm | pass |  |  | 20 |
| Defender | pass |  |  | 19 |
| Deinonychus | pass |  |  | 35 |
| DeinosuchusASA | pass |  |  | 26 |
| DeinotheriumASA | fail | blend gates | GATE FAIL: region 1: recolouring changed no pixels although the masks paint 3.7% of their area with it | 39 |
| DesertKaiju | pass |  |  | 17 |
| Desmodus | fail | suspect clips (see above) | SUSPECT Desmodus_Cuddle: 14 bones scaled: bone l_membrane_outer_f_3 scaled to (1, 1, 0.31); bone l_membrane_outer_g_1 sc | 8 |
| DevilFox | pass |  |  | 29 |
| Dilo | pass |  |  | 22 |
| Dimetro | pass |  |  | 20 |
| Dimorph | fail | suspect clips (see above) | SUSPECT Dimorphodon-Cuddle: 4 bones jump in length: bone l_bigFinger1 length jumps x1.07 -> x1.74 between frames 155 and | 7 |
| DinoCompanion | pass |  |  | 60 |
| Dinopithecus | fail | blend gates | GATE FAIL: region 2: recolouring changed no pixels although the masks paint 0.4% of their area with it; region 5: recolo | 34 |
| Diplocaulus | fail | suspect clips (see above) | SUSPECT Diplocaulus-Swim-Startled: 4 bones jump in length: bone c_back4 length jumps x2.3 -> x1.12 between frames 0 and  | 7 |
| Diplodocus | pass |  |  | 23 |
| Direbear | pass |  |  | 30 |
| Direbear_LL | fail | blend gates | GATE FAIL: aim semantics: Up above Center violated; aim semantics: Dwn below Center violated; aim semantics: Lft and Rit | 15 |
| Direwolf | pass |  |  | 37 |
| Direwolf_LL | pass |  |  | 37 |
| Dodo | pass |  |  | 18 |
| DodoRex | pass |  |  | 18 |
| DodoWyvern | fail | suspect clips (see above) | SUSPECT Wyvern-Torpid-Idle_Death_Bak: 3 bones jump in length: bone neck0_exp length jumps x6.02 -> x5.22 between frames  | 7 |
| Doed | pass |  |  | 23 |
| Doggo | fail | suspect clips (see above) | SUSPECT WasteDog_Dig_Dive_In: 3 bones jump in length: bone c_neck_01 length jumps x0.9 -> x1.52 between frames 1 and 2;  | 12 |
| Dolphin | pass |  |  | 21 |
| Dragonfly | fail | blend gates | GATE FAIL: aim semantics: Up above Center violated; aim semantics: Dwn below Center violated | 12 |
| Dreadnoughtus | fail | suspect clips (see above) | SUSPECT Dreadnoughtus_Idle_Death_Bak: 10 bones scaled: bone l_forearm_muscle_inner scaled to (1.35, 1.35, 1.35); bone l_ | 11 |
| DungBeetle | pass |  |  | 23 |
| Dunkle | pass |  |  | 17 |
| Eel | fail | blend gates | GATE FAIL: region 0: recolouring changed no pixels although the masks paint 35.9% of their area with it; region 4: recol | 16 |
| EndDrone | pass |  |  | 17 |
| EndDrone_Lunar | pass |  |  | 16 |
| EndTank | pass |  |  | 20 |
| EndTank_Lunar | pass |  |  | 20 |
| Enforcer | fail | blend gates | GATE FAIL: aim semantics: Up above Center violated; aim semantics: Dwn below Center violated; aim semantics: Lft and Rit | 26 |
| Equus | fail | suspect clips (see above) | SUSPECT Equus-Attack-Buck: 8 bones scaled: bone transform1 scaled to (0.39, 0.39, 0.39); bone l_upperEye scaled to (2.54 | 7 |
| Exosuit | pass |  |  | 32 |
| Fasola | fail | suspect clips (see above) | SUSPECT Fasolasuchus_Move_Fwd_Death_Fwd: 3 bones jump in length: bone c_spine_02 length jumps x1.72 -> x1.32 between fra | 8 |
| FireLion | fail | suspect clips (see above) | SUSPECT FireLion_Roar: 73 of 73 bones off their usual length: c_back2 x2 (usually x1), c_back3 x2 (usually x1), c_back4  | 8 |
| FlyingAnt | fail | blend gates | GATE FAIL: region 1: recolouring changed no pixels although the masks paint 0.0% of their area with it | 14 |
| ForestKaiju | pass |  |  | 62 |
| Gacha | fail | suspect clips (see above) | SUSPECT Gacha_Attack_Claw_Lft: 4 bones jump in length: bone lf_frontStrapB_Jnt length jumps x1.71 -> x1.08 between frame | 8 |
| Galli | pass |  |  | 20 |
| GasBags | fail | extract | ERROR: InvalidDataException: ShooterGame/Content/Extinction/CoreBlueprints/DinoColorSet_GasBags: colour set definitions  | 3 |
| GiantTurtle | fail | suspect clips (see above) | SUSPECT GiantTurtle_Attack_Bubble_Idle: 5 bones scaled: bone throat_pouch scaled to (0.69, 0.69, 0.69); bone r_jowel_1 s | 10 |
| Gigant | pass |  |  | 34 |
| Gigantoraptor | fail | suspect clips (see above) | SUSPECT Gigantoraptor_Torpid_Idle_Death_Bak: 3 bones jump in length: bone c_spine_05 length jumps x1.7 -> x1.22 between  | 8 |
| Gorilla | fail | blend gates | GATE FAIL: region 1: recolouring changed no pixels although the masks paint 2.9% of their area with it | 19 |
| GrandTortugar | fail | suspect clips (see above) | SUSPECT CarrierTurtle_Attack_Tailswipe: 4 bones scaled: bone r_shell_panel_4 scaled to (1.25, 1, 1); bone r_shell_panel_ | 8 |
| Griffin | pass |  |  | 36 |
| Helicoprion | fail | build_blend |  | 11 |
| HelperBot | fail | suspect clips (see above) | SUSPECT HelperBot_Charge_Fwd: 6 bones far from their rest length: bone l_antenna_02 length x0.01 of rest; bone l_antenna | 8 |
| Hesperornis | pass |  |  | 18 |
| Hyaenodon | pass |  |  | 27 |
| IceGolem | pass |  |  | 28 |
| IceJumper | fail | suspect clips (see above) | SUSPECT IceJumper_Charge_Fwd: 4 bones jump in length: bone li_upperShockTarget_JNT length jumps x1.89 -> x1.37 between f | 8 |
| IceKaiju | fail | suspect clips (see above) | SUSPECT IceKaiju_Attack_Angry2: 7 bones scaled: bone L_quad_pJnt scaled to (0.8, 1.26, 1.26); bone L_hamstring_pJnt scal | 31 |
| Iceworm_Queen | pass |  |  | 21 |
| Ichthyornis | fail | suspect clips (see above) | SUSPECT Ichthyornis-Ground-Idle_Death_Lft: 5 bones jump in length: bone l_wingFeatherB1 length jumps x1.62 -> x1.14 betw | 7 |
| Iguanodon | pass |  |  | 23 |
| Jackalope | fail | blend gates | GATE FAIL: region 1: recolouring changed no pixels although the masks paint 0.0% of their area with it; region 2: recolo | 30 |
| Jerboa | pass |  |  | 29 |
| Jugbug_Oil | fail | suspect clips (see above) | SUSPECT JugBug_Fly_Move_Fwd: 3 bones scaled: bone JugBug_Balloon_01 scaled to (1, 0.45, 0.45); bone JugBug_Balloon_02 sc | 7 |
| Jugbug_Water | fail | suspect clips (see above) | SUSPECT JugBug_Fly_Move_Fwd: 3 bones scaled: bone JugBug_Balloon_01 scaled to (1, 0.45, 0.45); bone JugBug_Balloon_02 sc | 7 |
| JumpingSpider | fail | suspect clips (see above) | SUSPECT JumpingSpider_Mount_Fire: 3 bones jump in length: bone c_abdomen_1 length jumps x1 -> x1.54 between frames 7 and | 12 |
| Kairuku | pass |  |  | 18 |
| Kaprosuchus | pass |  |  | 21 |
| Kentro | pass |  |  | 21 |
| KingKaiju | fail | blend gates | GATE FAIL: aim semantics: Up above Center violated; aim semantics: Dwn below Center violated; aim semantics: Lft and Rit | 36 |
| LanternBird | fail | suspect clips (see above) | SUSPECT LanternBird-Torpid-Eat: 125 of 125 bones off their usual length: l_Leg_Hip x2 (usually x1), l_Leg_Knee1 x2 (usua | 8 |
| LanternGoat | pass |  |  | 22 |
| LanternLizard | fail | suspect clips (see above) | SUSPECT LanternLizard-Eat: 3 bones far from their rest length: bone c_Tongue_01_02 length x4.47 of rest; bone c_Tongue_0 | 7 |
| LanternPug | fail | suspect clips (see above) | SUSPECT LanternPug-Eat: 3 bones jump in length: bone Head length jumps x1.5 -> x1.96 between frames 18 and 19; bone Tong | 7 |
| LavaGolem | pass |  |  | 29 |
| Leedsichthys | pass |  |  | 18 |
| LionfishLion | fail | suspect clips (see above) | SUSPECT LionfishLion_Dash_Up_End: 5 bones far from their rest length: bone l_footToeC1 length x0.11 of rest; bone r_foot | 16 |
| Liopleurodon | pass |  |  | 21 |
| Lunar_Salmon | pass |  |  | 15 |
| Lystro | pass |  |  | 18 |
| Maelizard | fail | suspect clips (see above) | SUSPECT Maelizard_Charge_Fwd: 4 bones scaled: bone l_handSpur scaled to (0.39, 1, 1); bone r_handSpur scaled to (0.53, 1 | 8 |
| Mammoth | fail | blend gates | GATE FAIL: region 1: recolouring changed no pixels although the masks paint 1.0% of their area with it | 30 |
| Manta | pass |  |  | 18 |
| Manticore | pass |  |  | 35 |
| Mantis | pass |  |  | 28 |
| Mek | pass |  |  | 175 |
| Microraptor | fail | blend gates | GATE FAIL: aim semantics: Up above Center violated; aim semantics: Dwn below Center violated; aim semantics: Lft and Rit | 20 |
| MilkGlider | fail | suspect clips (see above) | SUSPECT MilkGlider_Attack_Bellyflop: 7 bones scaled: bone l_handSpur scaled to (0.39, 1, 1); bone l_handSpur_Membrane sc | 7 |
| MoleRat | pass |  |  | 26 |
| Monkey | pass |  |  | 20 |
| Mosa | pass |  |  | 23 |
| Moschops | pass |  |  | 20 |
| Moth | pass |  |  | 27 |
| Neophyte | fail | suspect clips (see above) | SUSPECT Neophyte_Idle_Death_Fwd: 3 bones jump in length: bone l_membrane_outer_b_01 length jumps x2.88 -> x1.92 between  | 13 |
| Oasisaur | fail | suspect clips (see above) | SUSPECT Oasisaur_Fly_Death_Idle: 4 of 13 bones off their usual length: l_front_retract x0.48 (usually x1), l_back_retrac | 11 |
| Otter | pass |  |  | 27 |
| Oviraptor | pass |  |  | 26 |
| Owl | fail | blend gates | GATE FAIL: aim semantics: Up above Center violated; region 2: recolouring changed no pixels although the masks paint 3.3 | 32 |
| Pachy | fail | blend gates | GATE FAIL: region 1: recolouring changed no pixels although the masks paint 0.0% of their area with it | 20 |
| Pachyrhino | pass |  |  | 22 |
| Palaeoctopus | fail | suspect clips (see above) | SUSPECT Palaeoctopus_Attack_AOE: 6 bones scaled: bone l_arm_a_base scaled to (1, 1.25, 1.25); bone c_siphon_01 scaled to | 13 |
| Para | pass |  |  | 22 |
| Paracer | pass |  |  | 27 |
| Parrot | fail | suspect clips (see above) | SUSPECT Parrot_Ground_Idle_Death_Ctr: 11 bones jump in length: bone l_Wing_Elbow2_Jnt length jumps x1 -> x0.51 between f | 8 |
| Pegomastax | fail | blend gates | GATE FAIL: region 1: recolouring changed no pixels although the masks paint 1.1% of their area with it; region 2: recolo | 17 |
| Pela | fail | blend gates | GATE FAIL: region 3: recolouring changed no pixels although the masks paint 0.0% of their area with it | 25 |
| Phiomia | pass |  |  | 22 |
| Phoenix | fail | blend gates | GATE FAIL: region 1: recolouring changed no pixels although the masks paint 11.6% of their area with it | 24 |
| Piranha | fail | blend gates | GATE FAIL: aim semantics: Up above Center violated | 13 |
| Plesiosaur | pass |  |  | 24 |
| Procoptodon | pass |  |  | 31 |
| Ptero | fail | blend gates | GATE FAIL: region 1: recolouring changed no pixels although the masks paint 0.1% of their area with it | 24 |
| Purlovia | pass |  |  | 21 |
| Quetz | fail | suspect clips (see above) | SUSPECT Quetzalcoatlus-Torpid-Out-Tamed: 3 bones jump in length: bone r_frontArmWing length jumps x1.03 -> x0.59 between | 8 |
| RaceDolphin | pass |  |  | 26 |
| RaceSnow_Saber | pass |  |  | 29 |
| Raptor | pass |  |  | 28 |
| Rare_Lunar_Salmon | pass |  |  | 17 |
| Rex | pass |  |  | 31 |
| Rhino | pass |  |  | 30 |
| Rhynio | fail | suspect clips (see above) | SUSPECT Rhyniognatha_Fly_Impregnate: 7 bones jump in length: bone c_tail2 length jumps x1.33 -> x1.97 between frames 40  | 13 |
| RockDrake | pass |  |  | 39 |
| RockGolem | pass |  |  | 27 |
| RubbleGolem | pass |  |  | 29 |
| Saber | pass |  |  | 28 |
| Salmon | pass |  |  | 16 |
| Sarco | pass |  |  | 28 |
| Sauropod | pass |  |  | 22 |
| Scorpion | pass |  |  | 20 |
| Scout | fail | blend gates | GATE FAIL: aim semantics: Up above Center violated; aim semantics: Dwn below Center violated; aim semantics: Lft and Rit | 18 |
| Shapeshifter_Small | fail | suspect clips (see above) | SUSPECT Shapeshifter_Small_Move_Fwd_Death_Fwd: 3 bones jump in length: bone c_Tail_01_03 length jumps x1.35 -> x2.38 bet | 12 |
| Shastasaurus | pass |  |  | 38 |
| Sheep | pass |  |  | 35 |
| ShoulderDragon | fail | suspect clips (see above) | SUSPECT ShoulderDragon_Idle3: 3 bones scaled: bone root scaled to (0.6, 0.6, 0.6); bone l_nostril_01 scaled to (1.29, 1. | 6 |
| Sinomacrops | fail | extract | ERROR: InvalidDataException: ShooterGame/Content/LostIsland/Dinos/Sinomacrops/DinoColorSet_Sinomacrops: colour set defin | 3 |
| SnowDragon | pass |  |  | 49 |
| SnowMonster | pass |  |  | 42 |
| SpaceDolphin | fail | blend gates | GATE FAIL: region 1: recolouring changed no pixels although the masks paint 8.2% of their area with it; region 4: recolo | 19 |
| SpaceWhale | fail | suspect clips (see above) | SUSPECT SpaceWhale_Teleport_Out: 74 bones scaled: bone root scaled to (1.53, 1, 1); bone pelvis scaled to (1, 0.28, 0.41 | 10 |
| SpiderL | pass |  |  | 34 |
| SpiderL_VAL | pass |  |  | 34 |
| SpiderS | fail | build_blend |  | 21 |
| Spindles | fail | suspect clips (see above) | SUSPECT Spindles_Move_Fwd_Death_Fwd: 4 bones jump in length: bone l_Front_Elbow_Jnt length jumps x0.84 -> x1.28 between  | 8 |
| SpineyLizard | pass |  |  | 22 |
| Spino | pass |  |  | 28 |
| SpiritBear | pass |  |  | 60 |
| Stag | fail | suspect clips (see above) | SUSPECT Stag-Charge-Fwd: 8 bones scaled: bone transform1 scaled to (0.39, 0.39, 0.39); bone l_upperEye scaled to (2.54,  | 8 |
| Stego | pass |  |  | 29 |
| Summoner | fail | suspect clips (see above) | SUSPECT CSummoner-Fly-Bwd: 6 bones far from their rest length: bone eyeF_bottomLid length x0 of rest; bone eyeA_bottomLi | 7 |
| Tapejara | fail | blend gates | GATE FAIL: region 2: recolouring changed no pixels although the masks paint 0.0% of their area with it | 29 |
| TerrorBird | pass |  |  | 25 |
| Therizino | pass |  |  | 33 |
| Thylacoleo | pass |  |  | 30 |
| Titanosaur | pass |  |  | 26 |
| Toad | fail | suspect clips (see above) | SUSPECT Toad-Attack-Stab: 3 bones far from their rest length: bone c_tongue3 length x9.43 of rest; bone c_tongue4 length | 7 |
| Trike | pass |  |  | 31 |
| Troodon | pass |  |  | 20 |
| Tropeognathus | pass |  |  | 37 |
| Turkey | pass |  |  | 31 |
| Turtle | fail | blend gates | GATE FAIL: region 2: recolouring changed no pixels although the masks paint 0.0% of their area with it | 18 |
| Tusoteuthis | fail | suspect clips (see above) | SUSPECT Tusoteuthis-Torpid-Out-Tamed: 5 bones scaled: bone c_body1 scaled to (1.02, 1.26, 1.26); bone c_body2 scaled to  | 8 |
| VRDaeodon | fail | suspect clips (see above) | SUSPECT Daeodon-Charge-Fwd: 8 bones scaled: bone transform1 scaled to (0.39, 0.39, 0.39); bone l_upperEye scaled to (2.5 | 8 |
| VREndDrone | pass |  |  | 16 |
| VRGigant | pass |  |  | 22 |
| VRRaptor | pass |  |  | 23 |
| VRRex | pass |  |  | 18 |
| VRTrike | pass |  |  | 23 |
| VRYutyrannus | pass |  |  | 23 |
| ValMegaraptor | fail | suspect clips (see above) | SUSPECT Megaraptor_Attack_Claws_02_Add: 6 bones scaled: bone l_finger_index_03 scaled to (1.56, 1.37, 1.37); bone l_fing | 9 |
| Vulture | pass |  |  | 23 |
| Wyvern_Ash | fail | suspect clips (see above) | SUSPECT Wyvern-Torpid-Idle_Death_Bak: 3 bones jump in length: bone neck0_exp length jumps x6.02 -> x5.22 between frames  | 9 |
| Wyvern_Fire | fail | suspect clips (see above) | SUSPECT Wyvern-Torpid-Idle_Death_Bak: 3 bones jump in length: bone neck0_exp length jumps x6.02 -> x5.22 between frames  | 9 |
| Wyvern_Ice | fail | suspect clips (see above) | SUSPECT Wyvern-Torpid-Idle_Death_Bak: 3 bones jump in length: bone neck0_exp length jumps x6.02 -> x5.22 between frames  | 9 |
| Wyvern_Lightning | fail | suspect clips (see above) | SUSPECT Wyvern-Torpid-Idle_Death_Bak: 3 bones jump in length: bone neck0_exp length jumps x6.02 -> x5.22 between frames  | 9 |
| Wyvern_Poison | fail | suspect clips (see above) | SUSPECT Wyvern-Torpid-Idle_Death_Bak: 3 bones jump in length: bone neck0_exp length jumps x6.02 -> x5.22 between frames  | 9 |
| Xenomorph | fail | suspect clips (see above) | SUSPECT Nameless-Attack-Tendril: 5 bones far from their rest length: bone Tendril_01_02 length x6.57 of rest; bone Tendr | 13 |
| Xiphactinus_ASA | pass |  |  | 28 |
| Yeti | pass |  |  | 40 |
| YiLing | fail | suspect clips (see above) | SUSPECT YiLing_Idle_Death_Bak: 3 bones jump in length: bone l_shoulder length jumps x2.26 -> x1.82 between frames 0 and  | 9 |
| YoungIceFox_DinoCompanion | fail | suspect clips (see above) | SUSPECT IceFox_Portal_Attack: 3 bones jump in length: bone c_neck_02 length jumps x1.05 -> x1.54 between frames 15 and 1 | 13 |
| Yutyrannus | pass |  |  | 23 |
| Zeppelin | pass |  |  | 22 |
| camelsaurus | pass |  |  | 23 |
