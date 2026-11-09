# Batch build summary

Generated 2026-11-09 11:12 by `scripts/batch_build.py`; 237 of 237 listed creatures run.

- **pass** (all gates): 192
- **fail**: 45
- **timeout**: 0

Passing is not the same as correct: the gates check structure, motion and that each
region recolours its own area. Region placement still needs the wiki sheet, and
animation the contact sheet (HANDOFF.md, Verification discipline).

## Failures by cause

### 12 × blend gates :: GATE FAIL: region N: recolouring changed no pixels although the masks paint N% of the faces using them with it

Angler, Bison, DeinotheriumASA, Desmodus, Dinopithecus, GrandTortugar, Jackalope, Maelizard, Mammoth, Pegomastax, Ptero, Rhynio

### 6 × blend gates :: GATE FAIL: aim semantics: Up above Center violated; aim semantics: Dwn below Center violated; aim semantics: Lft and Rit on opposite sides violated

Archa, Direbear_LL, Enforcer, Gacha, KingKaiju, Scout

### 4 × suspect clips (see above) :: SUSPECT <name>: N bones scaled: bone transformN scaled to (N, N, N); bone l_upperEye scaled to (N, N, N); bone transformN scaled to (N, N, N)

Daeodon, Equus, Stag, VRDaeodon

### 3 × extract :: ERROR: InvalidDataException: <path> colour set definitions not found in the raw bytes

Arthro, GasBags, Sinomacrops

### 2 × blend gates :: GATE FAIL: region N: recolouring changed no pixels although the masks paint N% of the faces using them with it; region N: recolouring changed no pixels although

Andrewsarchus, YoungIceFox_DinoCompanion

### 2 × blend gates :: GATE FAIL: aim semantics: Up above Center violated; aim semantics: Dwn below Center violated; aim semantics: Lft and Rit on opposite sides violated; region N: r

IceJumper, Microraptor

### 1 × suspect clips (see above) :: SUSPECT <name>: N bones scaled: bone <name> scaled to (N, N, N); bone <name> scaled to (N, N, N); bone <name> scaled to (N, N, N)

Acrocanthosaurus

### 1 × extract :: ERROR: InvalidDataException: <path> raw colour set read disagrees with the property parse

Ceratosaurus_ASA

### 1 × suspect clips (see above) :: SUSPECT <name>: N bones jump in length: bone l_thigh_muscle_N length jumps xN -> xN between frames N and N; bone c_neck_muscle_N length jumps xN -> xN between f

DarkPegasus

### 1 × suspect clips (see above) :: discover: material slot order unavailable (<path> material slot array not found in the raw bytes); only needed if the mesh's slots are unnamed

ShoulderDragon

### 1 × suspect clips (see above) :: SUSPECT <name>: N bones jump in length: bone r_leg_fore_N length jumps xN -> xN between frames N and N; bone r_leg_fore_N length jumps xN -> xN between frames N

BogSpider

### 1 × blend gates :: GATE FAIL: aim semantics: Up above Center violated; region N: recolouring changed no pixels although the masks paint N% of the faces using them with it

Owl

### 1 × suspect clips (see above) :: SUSPECT <name>: N bones scaled: bone root scaled to (N, N, N); bone pelvis scaled to (N, N, N); bone spine_N scaled to (N, N, N)

SpaceWhale

### 1 × suspect clips (see above) :: SUSPECT <name>: N bones jump in length: bone <name> length jumps xN -> xN between frames N and N; bone <name> length jumps xN -> xN between frames N and N; bone

Summoner

### 1 × suspect clips (see above) :: SUSPECT <name>: N of N bones off their usual length: l_hip xN (usually xN), l_ankle xN (usually xN), l_lowerleg_N xN (usually xN), l_lowerleg_N xN (usually xN),

HelperBot

### 1 × suspect clips (see above) :: SUSPECT <name>: N of N bones off their usual length: l_front_retract xN (usually xN), l_back_retract xN (usually xN), r_back_retract xN (usually xN), r_front_re

Oasisaur

### 1 × suspect clips (see above) :: SUSPECT <name>: N bones scaled: bone l_arm_b_base scaled to (N, N, N); bone l_arm_b_N scaled to (N, N, N); bone l_arm_c_base scaled to (N, N, N)

Palaeoctopus

### 1 × suspect clips (see above) :: SUSPECT <name>: N of N bones off their usual length: c_neckN xN (usually xN), c_neckN xN (usually xN), l_eyeN xN (usually xN), l_eyeN xN (usually xN), l_eyeN xN

Achatina

### 1 × blend gates :: GATE FAIL: aim semantics: Up above Center violated; aim semantics: Dwn below Center violated

Dragonfly

### 1 × suspect clips (see above) :: SUSPECT <name>: N bones jump in length: bone l_clavicle length jumps xN -> xN between frames N and N; bone l_shoulder length jumps xN -> xN between frames N and

Ichthyornis

### 1 × blend gates :: GATE FAIL: aim semantics: Up above Center violated

Piranha

### 1 × suspect clips (see above) :: SUSPECT <name>: N of N bones off their usual length: r_tentacleDN xN (usually xN), r_tentacleDN xN (usually xN), r_tentacleDN xN (usually xN), r_tentacleBN xN (

Tusoteuthis

## Passing builds with checks that could not run

- aim check skipped (no aim set or no head found): 62: Amargasaurus, AngelFox, Archelon_ASA, Axolotl_Small, Basilisk, BoaFrill, BrainSlug, Cat, Cerberus, Chameleon, Cherufe, Cnidaria, Concavenator, Crab, Cryolophosaurus, Deathworm, Defender, Deinonychus, DeinosuchusASA, DesertKaiju, DevilFox, Doggo, Dreadnoughtus, EndDrone, EndDrone_Lunar, EndTank, EndTank_Lunar, Exosuit, Fasola, FireLion, Gigant, Gigantoraptor, Griffin, IceKaiju, Iceworm_Queen, Jerboa, Jugbug_Oil, Jugbug_Water, JumpingSpider, Kaprosuchus, LionfishLion, Mek, Moth, Neophyte, Parrot, Sarco, Shapeshifter_Small, Shastasaurus, SnowDragon, SnowMonster, SpineyLizard, SpiritBear, Stego, Therizino, VREndDrone, VRGigant, ValMegaraptor, Vulture, Xiphactinus_ASA, YiLing, Zeppelin, camelsaurus
- no wiki reference (regions not compared): 134: Allo, Amargasaurus, AngelFox, Ankylo, Ant, Archelon_ASA, Axolotl_Small, Bat, Beaver, Bee, Bee_Queen, Bigfoot, BoaFrill, Bot, BrainSlug, BunnyOviraptor, Carcha, Carno, CaveWolf, Cerberus, Chalico, ChalkGolem, Chameleon, Cherufe, ChupaCabra, Cnidaria, Coel, Crab, CrystalWyvern_Blood, CrystalWyvern_Ember, CrystalWyvern_WS, Defender, DeinosuchusASA, DesertKaiju, DevilFox, Dilo, Dimetro, Dimorph, DinoCompanion, Diplocaulus, Direbear, Direwolf_LL, DodoRex, DodoWyvern, Doggo, Dolphin, DungBeetle, Dunkle, Eel, EndDrone, EndDrone_Lunar, EndTank, EndTank_Lunar, Exosuit, Fasola, FireLion, FlyingAnt, ForestKaiju, Galli, GiantTurtle, Gigant, Gorilla, Griffin, Helicoprion, IceGolem, IceKaiju, Iceworm_Queen, Jugbug_Oil, Jugbug_Water, JumpingSpider, Kentro, LanternBird, LanternGoat, LanternLizard, LanternPug, LavaGolem, LionfishLion, Lunar_Salmon, Lystro, Manticore, MilkGlider, MoleRat, Monkey, Mosa, Moth, Neophyte, Pachyrhino, Para, Paracer, Parrot, Pela, Quetz, RaceDolphin, RaceSnow_Saber, Rare_Lunar_Salmon, Rhino, RockGolem, RubbleGolem, Saber, Salmon, Sauropod, Scorpion, Shapeshifter_Small, Sheep, SnowDragon, SnowMonster, SpaceDolphin, SpiderL, SpiderL_VAL, SpiderS, Spindles, SpineyLizard, SpiritBear, TerrorBird, Toad, Trike, Tropeognathus, Turkey, Turtle, VREndDrone, VRGigant, VRRaptor, VRRex, VRTrike, VRYutyrannus, Wyvern_Ash, Wyvern_Fire, Wyvern_Ice, Wyvern_Lightning, Wyvern_Poison, Xiphactinus_ASA, Yeti, Zeppelin, camelsaurus
- review notes (one or two bones scaled, stretched or jumping): 192: Allo, Amargasaurus, AngelFox, Ankylo, Ant, Archelon_ASA, Argent, Axolotl_Small, Baryonyx, Basilisk, Basilosaurus, Bat, Beaver, Bee, Bee_Queen, Bigfoot, BoaFrill, Boaratos, Bot, BrainSlug, BunnyOviraptor, Carcha, Carno, Cat, CaveWolf, Cerberus, Chalico, ChalkGolem, Chameleon, Cherufe, ChupaCabra, Cnidaria, Coel, Compy, Concavenator, Crab, Cryolophosaurus, CrystalWyvern_Blood, CrystalWyvern_Ember, CrystalWyvern_WS, Deathworm, Defender, Deinonychus, DeinosuchusASA, DesertKaiju, DevilFox, Dilo, Dimetro, Dimorph, DinoCompanion, Diplocaulus, Diplodocus, Direbear, Direwolf, Direwolf_LL, Dodo, DodoRex, DodoWyvern, Doed, Doggo, Dolphin, Dreadnoughtus, DungBeetle, Dunkle, Eel, EndDrone, EndDrone_Lunar, EndTank, EndTank_Lunar, Exosuit, Fasola, FireLion, FlyingAnt, ForestKaiju, Galli, GiantTurtle, Gigant, Gigantoraptor, Gorilla, Griffin, Helicoprion, Hesperornis, Hyaenodon, IceGolem, IceKaiju, Iceworm_Queen, Iguanodon, Jerboa, Jugbug_Oil, Jugbug_Water, JumpingSpider, Kairuku, Kaprosuchus, Kentro, LanternBird, LanternGoat, LanternLizard, LanternPug, LavaGolem, Leedsichthys, LionfishLion, Liopleurodon, Lunar_Salmon, Lystro, Manta, Manticore, Mantis, Megalania, Megalodon, Megalosaurus, Megatherium, Mek, MilkGlider, MoleRat, Monkey, Mosa, Moschops, Moth, Neophyte, Otter, Oviraptor, Pachy, Pachyrhino, Para, Paracer, Parrot, Pela, Phiomia, Phoenix, Plesiosaur, Procoptodon, Purlovia, Quetz, RaceDolphin, RaceSnow_Saber, Raptor, Rare_Lunar_Salmon, Rex, Rhino, RockDrake, RockGolem, RubbleGolem, Saber, Salmon, Sarco, Sauropod, Scorpion, Shapeshifter_Small, Shastasaurus, Sheep, SnowDragon, SnowMonster, SpaceDolphin, SpiderL, SpiderL_VAL, SpiderS, Spindles, SpineyLizard, Spino, SpiritBear, Stego, Tapejara, TerrorBird, Therizino, Thylacoleo, Titanosaur, Toad, Trike, Troodon, Tropeognathus, Turkey, Turtle, VREndDrone, VRGigant, VRRaptor, VRRex, VRTrike, VRYutyrannus, ValMegaraptor, Vulture, Wyvern_Ash, Wyvern_Fire, Wyvern_Ice, Wyvern_Lightning, Wyvern_Poison, Xenomorph, Xiphactinus_ASA, Yeti, YiLing, Yutyrannus, Zeppelin, camelsaurus
- warnings (e.g. material without a base texture, flat placeholder): 16: Archelon_ASA, Boaratos, Deathworm, DeinosuchusASA, DesertKaiju, Exosuit, Iceworm_Queen, SpaceDolphin, SpiderS, VREndDrone, VRGigant, VRRaptor, VRRex, VRTrike, Xiphactinus_ASA, Zeppelin
- regions defined but painted in no mask: 75: AngelFox, Ant, Archelon_ASA, Beaver, Bigfoot, Boaratos, BrainSlug, Carno, Cat, Cerberus, ChalkGolem, Chameleon, Cryolophosaurus, Deathworm, Deinonychus, DeinosuchusASA, DesertKaiju, DevilFox, Direbear, Direwolf, Direwolf_LL, DodoWyvern, Doggo, Eel, Fasola, FireLion, FlyingAnt, Gorilla, Helicoprion, IceGolem, Iceworm_Queen, JumpingSpider, LanternGoat, LanternLizard, LanternPug, LavaGolem, Lunar_Salmon, Manta, Mantis, Megalosaurus, Moschops, Pachy, Pachyrhino, Paracer, Parrot, Pela, Phoenix, Procoptodon, RaceSnow_Saber, Rare_Lunar_Salmon, Rhino, RockGolem, RubbleGolem, Salmon, Sarco, Sheep, SpaceDolphin, SpiderS, Tapejara, TerrorBird, Titanosaur, Tropeognathus, Turtle, VRGigant, VRRaptor, VRRex, ValMegaraptor, Vulture, Wyvern_Ash, Wyvern_Fire, Wyvern_Ice, Wyvern_Lightning, Xenomorph, Xiphactinus_ASA, Yeti

## Per creature

| creature | status | step | error | s |
|---|---|---|---|---|
| Achatina | fail | suspect clips (see above) | SUSPECT Achatina-Hide-Idle: 19 of 45 bones off their usual length: c_neck3 x0.23 (usually x1.25), c_neck4 x0.75 (usually | 9 |
| Acrocanthosaurus | fail | suspect clips (see above) | SUSPECT Acro_AdrenalineSwelling_Additive: 10 bones scaled: bone HeadAdrenaline_M scaled to (1.5, 1.5, 1.5); bone Neck4Ad | 13 |
| Allo | pass |  |  | 45 |
| Amargasaurus | pass |  |  | 37 |
| Andrewsarchus | fail | blend gates | GATE FAIL: region 2: recolouring changed no pixels although the masks paint 9.0% of the faces using them with it; region | 29 |
| AngelFox | pass |  |  | 50 |
| Angler | fail | blend gates | GATE FAIL: region 4: recolouring changed no pixels although the masks paint 0.0% of the faces using them with it | 16 |
| Ankylo | pass |  |  | 42 |
| Ant | pass |  |  | 21 |
| Archa | fail | blend gates | GATE FAIL: aim semantics: Up above Center violated; aim semantics: Dwn below Center violated; aim semantics: Lft and Rit | 29 |
| Archelon_ASA | pass |  |  | 36 |
| Argent | pass |  |  | 45 |
| Arthro | fail | extract | ERROR: InvalidDataException: ShooterGame/Content/PrimalEarth/CoreBlueprints/DinoColorSet_Arthro: colour set definitions  | 4 |
| Axolotl_Small | pass |  |  | 33 |
| Baryonyx | pass |  |  | 28 |
| Basilisk | pass |  |  | 51 |
| Basilosaurus | pass |  |  | 28 |
| Bat | pass |  |  | 43 |
| Beaver | pass |  |  | 33 |
| Bee | pass |  |  | 24 |
| Bee_Queen | pass |  |  | 23 |
| Bigfoot | pass |  |  | 53 |
| Bison | fail | blend gates | GATE FAIL: region 1: recolouring changed no pixels although the masks paint 0.8% of the faces using them with it | 39 |
| BoaFrill | pass |  |  | 29 |
| Boaratos | pass |  |  | 60 |
| BogSpider | fail | suspect clips (see above) | SUSPECT BogSpider_Sling_Takeoff_Air: 25 bones jump in length: bone r_leg_fore_1 length jumps x1.04 -> x0.63 between fram | 20 |
| Bot | pass |  |  | 104 |
| BrainSlug | pass |  |  | 40 |
| BunnyOviraptor | pass |  |  | 38 |
| Carcha | pass |  |  | 47 |
| Carno | pass |  |  | 33 |
| Cat | pass |  |  | 34 |
| CaveWolf | pass |  |  | 57 |
| Ceratosaurus_ASA | fail | extract | ERROR: InvalidDataException: ShooterGame/Content/ASA/Dinos/Ceratosaurus/Dinos/DinoColorSet_Cerato_ASA: raw colour set re | 4 |
| Cerberus | pass |  |  | 77 |
| Chalico | pass |  |  | 41 |
| ChalkGolem | pass |  |  | 41 |
| Chameleon | pass |  |  | 55 |
| Cherufe | pass |  |  | 42 |
| ChupaCabra | pass |  |  | 53 |
| Cnidaria | pass |  |  | 19 |
| Coel | pass |  |  | 24 |
| Compy | pass |  |  | 25 |
| Concavenator | pass |  |  | 56 |
| Crab | pass |  |  | 51 |
| Cryolophosaurus | pass |  |  | 55 |
| CrystalWyvern_Blood | pass |  |  | 50 |
| CrystalWyvern_Ember | pass |  |  | 48 |
| CrystalWyvern_WS | pass |  |  | 49 |
| Daeodon | fail | suspect clips (see above) | SUSPECT Daeodon-Charge-Fwd: 8 bones scaled: bone transform1 scaled to (0.39, 0.39, 0.39); bone l_upperEye scaled to (2.5 | 10 |
| DarkPegasus | fail | suspect clips (see above) | SUSPECT DarkPegasus_Torpid_Death_Fwd: 18 bones jump in length: bone l_thigh_muscle_02 length jumps x0.93 -> x1.77 betwee | 13 |
| Deathworm | pass |  |  | 28 |
| Defender | pass |  |  | 27 |
| Deinonychus | pass |  |  | 50 |
| DeinosuchusASA | pass |  |  | 36 |
| DeinotheriumASA | fail | blend gates | GATE FAIL: region 1: recolouring changed no pixels although the masks paint 21.1% of the faces using them with it | 52 |
| DesertKaiju | pass |  |  | 24 |
| Desmodus | fail | blend gates | GATE FAIL: region 1: recolouring changed no pixels although the masks paint 3.7% of the faces using them with it | 38 |
| DevilFox | pass |  |  | 36 |
| Dilo | pass |  |  | 29 |
| Dimetro | pass |  |  | 28 |
| Dimorph | pass |  |  | 32 |
| DinoCompanion | pass |  |  | 79 |
| Dinopithecus | fail | blend gates | GATE FAIL: region 5: recolouring changed no pixels although the masks paint 0.0% of the faces using them with it | 48 |
| Diplocaulus | pass |  |  | 31 |
| Diplodocus | pass |  |  | 31 |
| Direbear | pass |  |  | 43 |
| Direbear_LL | fail | blend gates | GATE FAIL: aim semantics: Up above Center violated; aim semantics: Dwn below Center violated; aim semantics: Lft and Rit | 18 |
| Direwolf | pass |  |  | 50 |
| Direwolf_LL | pass |  |  | 52 |
| Dodo | pass |  |  | 28 |
| DodoRex | pass |  |  | 24 |
| DodoWyvern | pass |  |  | 37 |
| Doed | pass |  |  | 35 |
| Doggo | pass |  |  | 44 |
| Dolphin | pass |  |  | 30 |
| Dragonfly | fail | blend gates | GATE FAIL: aim semantics: Up above Center violated; aim semantics: Dwn below Center violated | 16 |
| Dreadnoughtus | pass |  |  | 53 |
| DungBeetle | pass |  |  | 33 |
| Dunkle | pass |  |  | 27 |
| Eel | pass |  |  | 27 |
| EndDrone | pass |  |  | 19 |
| EndDrone_Lunar | pass |  |  | 18 |
| EndTank | pass |  |  | 27 |
| EndTank_Lunar | pass |  |  | 28 |
| Enforcer | fail | blend gates | GATE FAIL: aim semantics: Up above Center violated; aim semantics: Dwn below Center violated; aim semantics: Lft and Rit | 34 |
| Equus | fail | suspect clips (see above) | SUSPECT Equus-Attack-Buck: 8 bones scaled: bone transform1 scaled to (0.39, 0.39, 0.39); bone l_upperEye scaled to (2.54 | 10 |
| Exosuit | pass |  |  | 44 |
| Fasola | pass |  |  | 43 |
| FireLion | pass |  |  | 38 |
| FlyingAnt | pass |  |  | 26 |
| ForestKaiju | pass |  |  | 95 |
| Gacha | fail | blend gates | GATE FAIL: aim semantics: Up above Center violated; aim semantics: Dwn below Center violated; aim semantics: Lft and Rit | 37 |
| Galli | pass |  |  | 28 |
| GasBags | fail | extract | ERROR: InvalidDataException: ShooterGame/Content/Extinction/CoreBlueprints/DinoColorSet_GasBags: colour set definitions  | 4 |
| GiantTurtle | pass |  |  | 57 |
| Gigant | pass |  |  | 53 |
| Gigantoraptor | pass |  |  | 49 |
| Gorilla | pass |  |  | 37 |
| GrandTortugar | fail | blend gates | GATE FAIL: region 3: recolouring changed no pixels although the masks paint 1.7% of the faces using them with it | 33 |
| Griffin | pass |  |  | 54 |
| Helicoprion | pass |  |  | 26 |
| HelperBot | fail | suspect clips (see above) | SUSPECT HelperBot_Idle_Death_Bak: 28 of 88 bones off their usual length: l_hip x0.2 (usually x1), l_ankle x0.5 (usually  | 10 |
| Hesperornis | pass |  |  | 25 |
| Hyaenodon | pass |  |  | 42 |
| IceGolem | pass |  |  | 41 |
| IceJumper | fail | blend gates | GATE FAIL: aim semantics: Up above Center violated; aim semantics: Dwn below Center violated; aim semantics: Lft and Rit | 41 |
| IceKaiju | pass |  |  | 83 |
| Iceworm_Queen | pass |  |  | 31 |
| Ichthyornis | fail | suspect clips (see above) | SUSPECT Ichthyornis-Ground-Idle_Death_Rit: 7 bones jump in length: bone l_clavicle length jumps x1.66 -> x0.99 between f | 10 |
| Iguanodon | pass |  |  | 36 |
| Jackalope | fail | blend gates | GATE FAIL: region 2: recolouring changed no pixels although the masks paint 0.7% of the faces using them with it | 43 |
| Jerboa | pass |  |  | 43 |
| Jugbug_Oil | pass |  |  | 37 |
| Jugbug_Water | pass |  |  | 35 |
| JumpingSpider | pass |  |  | 38 |
| Kairuku | pass |  |  | 25 |
| Kaprosuchus | pass |  |  | 33 |
| Kentro | pass |  |  | 34 |
| KingKaiju | fail | blend gates | GATE FAIL: aim semantics: Up above Center violated; aim semantics: Dwn below Center violated; aim semantics: Lft and Rit | 49 |
| LanternBird | pass |  |  | 55 |
| LanternGoat | pass |  |  | 46 |
| LanternLizard | pass |  |  | 51 |
| LanternPug | pass |  |  | 46 |
| LavaGolem | pass |  |  | 38 |
| Leedsichthys | pass |  |  | 28 |
| LionfishLion | pass |  |  | 73 |
| Liopleurodon | pass |  |  | 32 |
| Lunar_Salmon | pass |  |  | 23 |
| Lystro | pass |  |  | 26 |
| Maelizard | fail | blend gates | GATE FAIL: region 1: recolouring changed no pixels although the masks paint 0.0% of the faces using them with it | 28 |
| Mammoth | fail | blend gates | GATE FAIL: region 1: recolouring changed no pixels although the masks paint 0.7% of the faces using them with it | 38 |
| Manta | pass |  |  | 25 |
| Manticore | pass |  |  | 51 |
| Mantis | pass |  |  | 40 |
| Megalania | pass |  |  | 35 |
| Megalodon | pass |  |  | 80 |
| Megalosaurus | pass |  |  | 43 |
| Megatherium | pass |  |  | 34 |
| Mek | pass |  |  | 264 |
| Microraptor | fail | blend gates | GATE FAIL: aim semantics: Up above Center violated; aim semantics: Dwn below Center violated; aim semantics: Lft and Rit | 24 |
| MilkGlider | pass |  |  | 34 |
| MoleRat | pass |  |  | 37 |
| Monkey | pass |  |  | 29 |
| Mosa | pass |  |  | 35 |
| Moschops | pass |  |  | 29 |
| Moth | pass |  |  | 39 |
| Neophyte | pass |  |  | 58 |
| Oasisaur | fail | suspect clips (see above) | SUSPECT Oasisaur_Fly_Death_Idle: 4 of 13 bones off their usual length: l_front_retract x0.48 (usually x1), l_back_retrac | 14 |
| Otter | pass |  |  | 41 |
| Oviraptor | pass |  |  | 38 |
| Owl | fail | blend gates | GATE FAIL: aim semantics: Up above Center violated; region 2: recolouring changed no pixels although the masks paint 4.2 | 43 |
| Pachy | pass |  |  | 37 |
| Pachyrhino | pass |  |  | 33 |
| Palaeoctopus | fail | suspect clips (see above) | SUSPECT Palaeoctopus_Swim_Dwn: 14 bones scaled: bone l_arm_b_base scaled to (1, 1.25, 1.25); bone l_arm_b_06 scaled to ( | 18 |
| Para | pass |  |  | 33 |
| Paracer | pass |  |  | 39 |
| Parrot | pass |  |  | 36 |
| Pegomastax | fail | blend gates | GATE FAIL: region 2: recolouring changed no pixels although the masks paint 1.0% of the faces using them with it | 22 |
| Pela | pass |  |  | 45 |
| Phiomia | pass |  |  | 33 |
| Phoenix | pass |  |  | 40 |
| Piranha | fail | blend gates | GATE FAIL: aim semantics: Up above Center violated | 15 |
| Plesiosaur | pass |  |  | 31 |
| Procoptodon | pass |  |  | 43 |
| Ptero | fail | blend gates | GATE FAIL: region 1: recolouring changed no pixels although the masks paint 0.1% of the faces using them with it | 32 |
| Purlovia | pass |  |  | 30 |
| Quetz | pass |  |  | 42 |
| RaceDolphin | pass |  |  | 35 |
| RaceSnow_Saber | pass |  |  | 43 |
| Raptor | pass |  |  | 43 |
| Rare_Lunar_Salmon | pass |  |  | 23 |
| Rex | pass |  |  | 47 |
| Rhino | pass |  |  | 35 |
| Rhynio | fail | blend gates | GATE FAIL: region 3: recolouring changed no pixels although the masks paint 4.1% of the faces using them with it | 56 |
| RockDrake | pass |  |  | 60 |
| RockGolem | pass |  |  | 39 |
| RubbleGolem | pass |  |  | 41 |
| Saber | pass |  |  | 39 |
| Salmon | pass |  |  | 22 |
| Sarco | pass |  |  | 38 |
| Sauropod | pass |  |  | 33 |
| Scorpion | pass |  |  | 29 |
| Scout | fail | blend gates | GATE FAIL: aim semantics: Up above Center violated; aim semantics: Dwn below Center violated; aim semantics: Lft and Rit | 17 |
| Shapeshifter_Small | pass |  |  | 41 |
| Shastasaurus | pass |  |  | 49 |
| Sheep | pass |  |  | 49 |
| ShoulderDragon | fail | suspect clips (see above) | discover: material slot order unavailable (ShooterGame/Content/ASA/Dinos/ShoulderDragon/ShoulderDragon: material slot ar | 7 |
| Sinomacrops | fail | extract | ERROR: InvalidDataException: ShooterGame/Content/LostIsland/Dinos/Sinomacrops/DinoColorSet_Sinomacrops: colour set defin | 4 |
| SnowDragon | pass |  |  | 70 |
| SnowMonster | pass |  |  | 59 |
| SpaceDolphin | pass |  |  | 31 |
| SpaceWhale | fail | suspect clips (see above) | SUSPECT SpaceWhale_Teleport_Out: 74 bones scaled: bone root scaled to (1.53, 1, 1); bone pelvis scaled to (1, 0.28, 0.41 | 13 |
| SpiderL | pass |  |  | 49 |
| SpiderL_VAL | pass |  |  | 48 |
| SpiderS | pass |  |  | 50 |
| Spindles | pass |  |  | 43 |
| SpineyLizard | pass |  |  | 32 |
| Spino | pass |  |  | 42 |
| SpiritBear | pass |  |  | 81 |
| Stag | fail | suspect clips (see above) | SUSPECT Stag-Charge-Fwd: 8 bones scaled: bone transform1 scaled to (0.39, 0.39, 0.39); bone l_upperEye scaled to (2.54,  | 11 |
| Stego | pass |  |  | 40 |
| Summoner | fail | suspect clips (see above) | SUSPECT CSummoner-Summon4: 12 bones jump in length: bone R_topPetalB3 length jumps x1.39 -> x1.86 between frames 45 and  | 9 |
| Tapejara | pass |  |  | 50 |
| TerrorBird | pass |  |  | 35 |
| Therizino | pass |  |  | 51 |
| Thylacoleo | pass |  |  | 43 |
| Titanosaur | pass |  |  | 38 |
| Toad | pass |  |  | 30 |
| Trike | pass |  |  | 45 |
| Troodon | pass |  |  | 28 |
| Tropeognathus | pass |  |  | 54 |
| Turkey | pass |  |  | 44 |
| Turtle | pass |  |  | 35 |
| Tusoteuthis | fail | suspect clips (see above) | SUSPECT Tusoteuthis-Attack-Grab-Loop: 23 of 72 bones off their usual length: r_tentacleD2 x0.61 (usually x0.97), r_tenta | 12 |
| VRDaeodon | fail | suspect clips (see above) | SUSPECT Daeodon-Charge-Fwd: 8 bones scaled: bone transform1 scaled to (0.39, 0.39, 0.39); bone l_upperEye scaled to (2.5 | 10 |
| VREndDrone | pass |  |  | 17 |
| VRGigant | pass |  |  | 30 |
| VRRaptor | pass |  |  | 29 |
| VRRex | pass |  |  | 23 |
| VRTrike | pass |  |  | 31 |
| VRYutyrannus | pass |  |  | 32 |
| ValMegaraptor | pass |  |  | 55 |
| Vulture | pass |  |  | 33 |
| Wyvern_Ash | pass |  |  | 53 |
| Wyvern_Fire | pass |  |  | 45 |
| Wyvern_Ice | pass |  |  | 52 |
| Wyvern_Lightning | pass |  |  | 45 |
| Wyvern_Poison | pass |  |  | 44 |
| Xenomorph | pass |  |  | 61 |
| Xiphactinus_ASA | pass |  |  | 35 |
| Yeti | pass |  |  | 56 |
| YiLing | pass |  |  | 50 |
| YoungIceFox_DinoCompanion | fail | blend gates | GATE FAIL: region 1: recolouring changed no pixels although the masks paint 2.9% of the faces using them with it; region | 46 |
| Yutyrannus | pass |  |  | 32 |
| Zeppelin | pass |  |  | 29 |
| camelsaurus | pass |  |  | 33 |
