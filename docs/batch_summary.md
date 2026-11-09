# Batch build summary

Generated 2026-11-09 12:34 by `scripts/batch_build.py`; 237 of 237 listed creatures run.

- **pass** (all gates): 206
- **fail**: 31
- **timeout**: 0

Passing is not the same as correct: the gates check structure, motion and that each
region recolours its own area. Region placement still needs the wiki sheet, and
animation the contact sheet (HANDOFF.md, Verification discipline).

## Failures by cause

### 8 × blend gates :: GATE FAIL: aim semantics: Up above Center violated; aim semantics: Dwn below Center violated; aim semantics: Lft and Rit on opposite sides violated

Archa, Direbear_LL, Enforcer, Gacha, IceJumper, KingKaiju, Microraptor, Scout

### 4 × suspect clips (see above) :: SUSPECT <name>: N bones scaled: bone transformN scaled to (N, N, N); bone l_upperEye scaled to (N, N, N); bone transformN scaled to (N, N, N)

Daeodon, Equus, Stag, VRDaeodon

### 3 × extract :: ERROR: InvalidDataException: <path> colour set definitions not found in the raw bytes

Arthro, GasBags, Sinomacrops

### 2 × blend gates :: GATE FAIL: aim semantics: Up above Center violated

Owl, Piranha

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

### 1 × suspect clips (see above) :: SUSPECT <name>: N bones scaled: bone root scaled to (N, N, N); bone pelvis scaled to (N, N, N); bone spine_N scaled to (N, N, N)

SpaceWhale

### 1 × suspect clips (see above) :: SUSPECT <name>: N bones jump in length: bone <name> length jumps xN -> xN between frames N and N; bone <name> length jumps xN -> xN between frames N and N; bone

Summoner

### 1 × suspect clips (see above) :: SUSPECT <name>: N of N bones off their usual length: l_front_retract xN (usually xN), l_back_retract xN (usually xN), r_back_retract xN (usually xN), r_front_re

Oasisaur

### 1 × suspect clips (see above) :: SUSPECT <name>: N of N bones off their usual length: l_hip xN (usually xN), l_ankle xN (usually xN), l_lowerleg_N xN (usually xN), l_lowerleg_N xN (usually xN),

HelperBot

### 1 × suspect clips (see above) :: SUSPECT <name>: N bones scaled: bone l_arm_b_base scaled to (N, N, N); bone l_arm_b_N scaled to (N, N, N); bone l_arm_c_base scaled to (N, N, N)

Palaeoctopus

### 1 × suspect clips (see above) :: SUSPECT <name>: N of N bones off their usual length: c_neckN xN (usually xN), c_neckN xN (usually xN), l_eyeN xN (usually xN), l_eyeN xN (usually xN), l_eyeN xN

Achatina

### 1 × suspect clips (see above) :: SUSPECT <name>: N bones jump in length: bone l_clavicle length jumps xN -> xN between frames N and N; bone l_shoulder length jumps xN -> xN between frames N and

Ichthyornis

### 1 × blend gates :: GATE FAIL: aim semantics: Up above Center violated; aim semantics: Dwn below Center violated

Dragonfly

### 1 × suspect clips (see above) :: SUSPECT <name>: N of N bones off their usual length: r_tentacleDN xN (usually xN), r_tentacleDN xN (usually xN), r_tentacleDN xN (usually xN), r_tentacleBN xN (

Tusoteuthis

## Passing builds with checks that could not run

- aim check skipped (no aim set or no head found): 70: Amargasaurus, Andrewsarchus, AngelFox, Archelon_ASA, Axolotl_Small, Basilisk, Bison, BoaFrill, BrainSlug, Cat, Cerberus, Chameleon, Cherufe, Cnidaria, Concavenator, Crab, Cryolophosaurus, Deathworm, Defender, Deinonychus, DeinosuchusASA, DeinotheriumASA, DesertKaiju, DevilFox, Dinopithecus, Doggo, Dreadnoughtus, EndDrone, EndDrone_Lunar, EndTank, EndTank_Lunar, Exosuit, Fasola, FireLion, Gigant, Gigantoraptor, GrandTortugar, Griffin, IceKaiju, Iceworm_Queen, Jackalope, Jerboa, Jugbug_Oil, Jugbug_Water, JumpingSpider, Kaprosuchus, LionfishLion, Mek, Moth, Neophyte, Parrot, Ptero, Sarco, Shapeshifter_Small, Shastasaurus, SnowDragon, SnowMonster, SpineyLizard, SpiritBear, Stego, Therizino, VREndDrone, VRGigant, ValMegaraptor, Vulture, Xiphactinus_ASA, YiLing, YoungIceFox_DinoCompanion, Zeppelin, camelsaurus
- no wiki reference (regions not compared): 131: Allo, Amargasaurus, Andrewsarchus, AngelFox, Ankylo, Ant, Archelon_ASA, Axolotl_Small, Bat, Beaver, Bee, Bee_Queen, Bigfoot, BoaFrill, Bot, BrainSlug, BunnyOviraptor, Carcha, Carno, CaveWolf, Cerberus, Chalico, ChalkGolem, Chameleon, Cherufe, ChupaCabra, Cnidaria, Coel, Crab, CrystalWyvern_Blood, CrystalWyvern_Ember, Defender, DeinosuchusASA, DeinotheriumASA, DesertKaiju, DevilFox, Dilo, DinoCompanion, Dinopithecus, Diplocaulus, Direbear, DodoRex, DodoWyvern, Doggo, Dolphin, DungBeetle, Eel, EndDrone, EndDrone_Lunar, EndTank, EndTank_Lunar, Exosuit, FireLion, FlyingAnt, ForestKaiju, Galli, GiantTurtle, Gorilla, Griffin, Helicoprion, IceGolem, IceKaiju, Iceworm_Queen, Jackalope, Jugbug_Oil, Jugbug_Water, JumpingSpider, Kentro, LanternBird, LanternGoat, LanternLizard, LanternPug, LavaGolem, LionfishLion, Lunar_Salmon, Lystro, Maelizard, Manticore, MilkGlider, MoleRat, Monkey, Mosa, Moth, Neophyte, Para, Parrot, Pela, Ptero, Quetz, RaceDolphin, RaceSnow_Saber, Rare_Lunar_Salmon, Rhino, Rhynio, RockGolem, RubbleGolem, Saber, Salmon, Sauropod, Scorpion, Shapeshifter_Small, Sheep, SnowDragon, SnowMonster, SpaceDolphin, SpiderL, SpiderL_VAL, SpiderS, Spindles, SpineyLizard, SpiritBear, TerrorBird, Toad, Trike, Tropeognathus, Turtle, VREndDrone, VRGigant, VRRaptor, VRRex, VRTrike, VRYutyrannus, Wyvern_Fire, Wyvern_Ice, Wyvern_Lightning, Wyvern_Poison, Xiphactinus_ASA, Yeti, YoungIceFox_DinoCompanion, Zeppelin, camelsaurus
- review notes (one or two bones scaled, stretched or jumping): 206: Allo, Amargasaurus, Andrewsarchus, AngelFox, Angler, Ankylo, Ant, Archelon_ASA, Argent, Axolotl_Small, Baryonyx, Basilisk, Basilosaurus, Bat, Beaver, Bee, Bee_Queen, Bigfoot, Bison, BoaFrill, Boaratos, Bot, BrainSlug, BunnyOviraptor, Carcha, Carno, Cat, CaveWolf, Cerberus, Chalico, ChalkGolem, Chameleon, Cherufe, ChupaCabra, Cnidaria, Coel, Compy, Concavenator, Crab, Cryolophosaurus, CrystalWyvern_Blood, CrystalWyvern_Ember, CrystalWyvern_WS, Deathworm, Defender, Deinonychus, DeinosuchusASA, DeinotheriumASA, DesertKaiju, Desmodus, DevilFox, Dilo, Dimetro, Dimorph, DinoCompanion, Dinopithecus, Diplocaulus, Diplodocus, Direbear, Direwolf, Direwolf_LL, Dodo, DodoRex, DodoWyvern, Doed, Doggo, Dolphin, Dreadnoughtus, DungBeetle, Dunkle, Eel, EndDrone, EndDrone_Lunar, EndTank, EndTank_Lunar, Exosuit, Fasola, FireLion, FlyingAnt, ForestKaiju, Galli, GiantTurtle, Gigant, Gigantoraptor, Gorilla, GrandTortugar, Griffin, Helicoprion, Hesperornis, Hyaenodon, IceGolem, IceKaiju, Iceworm_Queen, Iguanodon, Jackalope, Jerboa, Jugbug_Oil, Jugbug_Water, JumpingSpider, Kairuku, Kaprosuchus, Kentro, LanternBird, LanternGoat, LanternLizard, LanternPug, LavaGolem, Leedsichthys, LionfishLion, Liopleurodon, Lunar_Salmon, Lystro, Maelizard, Mammoth, Manta, Manticore, Mantis, Megalania, Megalodon, Megalosaurus, Megatherium, Mek, MilkGlider, MoleRat, Monkey, Mosa, Moschops, Moth, Neophyte, Otter, Oviraptor, Pachy, Pachyrhino, Para, Paracer, Parrot, Pegomastax, Pela, Phiomia, Phoenix, Plesiosaur, Procoptodon, Ptero, Purlovia, Quetz, RaceDolphin, RaceSnow_Saber, Raptor, Rare_Lunar_Salmon, Rex, Rhino, Rhynio, RockDrake, RockGolem, RubbleGolem, Saber, Salmon, Sarco, Sauropod, Scorpion, Shapeshifter_Small, Shastasaurus, Sheep, SnowDragon, SnowMonster, SpaceDolphin, SpiderL, SpiderL_VAL, SpiderS, Spindles, SpineyLizard, Spino, SpiritBear, Stego, Tapejara, TerrorBird, Therizino, Thylacoleo, Titanosaur, Toad, Trike, Troodon, Tropeognathus, Turkey, Turtle, VREndDrone, VRGigant, VRRaptor, VRRex, VRTrike, VRYutyrannus, ValMegaraptor, Vulture, Wyvern_Ash, Wyvern_Fire, Wyvern_Ice, Wyvern_Lightning, Wyvern_Poison, Xenomorph, Xiphactinus_ASA, Yeti, YiLing, YoungIceFox_DinoCompanion, Yutyrannus, Zeppelin, camelsaurus
- warnings (e.g. material without a base texture, flat placeholder): 18: Archelon_ASA, Boaratos, Deathworm, DeinosuchusASA, DeinotheriumASA, DesertKaiju, Exosuit, Iceworm_Queen, Maelizard, SpaceDolphin, SpiderS, VREndDrone, VRGigant, VRRaptor, VRRex, VRTrike, Xiphactinus_ASA, Zeppelin
- regions defined but painted in no mask: 84: AngelFox, Ant, Archelon_ASA, Beaver, Bigfoot, Bison, Boaratos, BrainSlug, Carno, Cat, Cerberus, ChalkGolem, Chameleon, Cryolophosaurus, Deathworm, Deinonychus, DeinosuchusASA, DeinotheriumASA, DesertKaiju, Desmodus, DevilFox, Dinopithecus, Direbear, Direwolf, Direwolf_LL, DodoWyvern, Doggo, Eel, Fasola, FireLion, FlyingAnt, Gorilla, Helicoprion, IceGolem, Iceworm_Queen, Jackalope, JumpingSpider, LanternGoat, LanternLizard, LanternPug, LavaGolem, Lunar_Salmon, Maelizard, Mammoth, Manta, Mantis, Megalosaurus, Moschops, Pachy, Pachyrhino, Paracer, Parrot, Pegomastax, Pela, Phoenix, Procoptodon, RaceSnow_Saber, Rare_Lunar_Salmon, Rhino, RockGolem, RubbleGolem, Salmon, Sarco, Sheep, SpaceDolphin, SpiderS, Tapejara, TerrorBird, Titanosaur, Tropeognathus, Turtle, VRGigant, VRRaptor, VRRex, ValMegaraptor, Vulture, Wyvern_Ash, Wyvern_Fire, Wyvern_Ice, Wyvern_Lightning, Xenomorph, Xiphactinus_ASA, Yeti, YoungIceFox_DinoCompanion

## Per creature

| creature | status | step | error | s |
|---|---|---|---|---|
| Achatina | fail | suspect clips (see above) | SUSPECT Achatina-Hide-Idle: 19 of 45 bones off their usual length: c_neck3 x0.23 (usually x1.25), c_neck4 x0.75 (usually | 8 |
| Acrocanthosaurus | fail | suspect clips (see above) | SUSPECT Acro_AdrenalineSwelling_Additive: 10 bones scaled: bone HeadAdrenaline_M scaled to (1.5, 1.5, 1.5); bone Neck4Ad | 13 |
| Allo | pass |  |  | 46 |
| Amargasaurus | pass |  |  | 32 |
| Andrewsarchus | pass |  |  | 97 |
| AngelFox | pass |  |  | 183 |
| Angler | pass |  |  | 27 |
| Ankylo | pass |  |  | 50 |
| Ant | pass |  |  | 28 |
| Archa | fail | blend gates | GATE FAIL: aim semantics: Up above Center violated; aim semantics: Dwn below Center violated; aim semantics: Lft and Rit | 153 |
| Archelon_ASA | pass |  |  | 49 |
| Argent | pass |  |  | 51 |
| Arthro | fail | extract | ERROR: InvalidDataException: ShooterGame/Content/PrimalEarth/CoreBlueprints/DinoColorSet_Arthro: colour set definitions  | 4 |
| Axolotl_Small | pass |  |  | 35 |
| Baryonyx | pass |  |  | 35 |
| Basilisk | pass |  |  | 49 |
| Basilosaurus | pass |  |  | 30 |
| Bat | pass |  |  | 46 |
| Beaver | pass |  |  | 39 |
| Bee | pass |  |  | 29 |
| Bee_Queen | pass |  |  | 82 |
| Bigfoot | pass |  |  | 121 |
| Bison | pass |  |  | 62 |
| BoaFrill | pass |  |  | 95 |
| Boaratos | pass |  |  | 84 |
| BogSpider | fail | suspect clips (see above) | SUSPECT BogSpider_Sling_Takeoff_Air: 25 bones jump in length: bone r_leg_fore_1 length jumps x1.04 -> x0.63 between fram | 17 |
| Bot | pass |  |  | 87 |
| BrainSlug | pass |  |  | 38 |
| BunnyOviraptor | pass |  |  | 160 |
| Carcha | pass |  |  | 44 |
| Carno | pass |  |  | 96 |
| Cat | pass |  |  | 45 |
| CaveWolf | pass |  |  | 51 |
| Ceratosaurus_ASA | fail | extract | ERROR: InvalidDataException: ShooterGame/Content/ASA/Dinos/Ceratosaurus/Dinos/DinoColorSet_Cerato_ASA: raw colour set re | 3 |
| Cerberus | pass |  |  | 90 |
| Chalico | pass |  |  | 37 |
| ChalkGolem | pass |  |  | 111 |
| Chameleon | pass |  |  | 71 |
| Cherufe | pass |  |  | 158 |
| ChupaCabra | pass |  |  | 47 |
| Cnidaria | pass |  |  | 16 |
| Coel | pass |  |  | 22 |
| Compy | pass |  |  | 86 |
| Concavenator | pass |  |  | 64 |
| Crab | pass |  |  | 46 |
| Cryolophosaurus | pass |  |  | 77 |
| CrystalWyvern_Blood | pass |  |  | 224 |
| CrystalWyvern_Ember | pass |  |  | 101 |
| CrystalWyvern_WS | pass |  |  | 223 |
| Daeodon | fail | suspect clips (see above) | SUSPECT Daeodon-Charge-Fwd: 8 bones scaled: bone transform1 scaled to (0.39, 0.39, 0.39); bone l_upperEye scaled to (2.5 | 8 |
| DarkPegasus | fail | suspect clips (see above) | SUSPECT DarkPegasus_Torpid_Death_Fwd: 18 bones jump in length: bone l_thigh_muscle_02 length jumps x0.93 -> x1.77 betwee | 14 |
| Deathworm | pass |  |  | 36 |
| Defender | pass |  |  | 24 |
| Deinonychus | pass |  |  | 53 |
| DeinosuchusASA | pass |  |  | 55 |
| DeinotheriumASA | pass |  |  | 72 |
| DesertKaiju | pass |  |  | 82 |
| Desmodus | pass |  |  | 61 |
| DevilFox | pass |  |  | 35 |
| Dilo | pass |  |  | 36 |
| Dimetro | pass |  |  | 90 |
| Dimorph | pass |  |  | 87 |
| DinoCompanion | pass |  |  | 131 |
| Dinopithecus | pass |  |  | 125 |
| Diplocaulus | pass |  |  | 88 |
| Diplodocus | pass |  |  | 31 |
| Direbear | pass |  |  | 49 |
| Direbear_LL | fail | blend gates | GATE FAIL: aim semantics: Up above Center violated; aim semantics: Dwn below Center violated; aim semantics: Lft and Rit | 85 |
| Direwolf | pass |  |  | 115 |
| Direwolf_LL | pass |  |  | 66 |
| Dodo | pass |  |  | 30 |
| DodoRex | pass |  |  | 82 |
| DodoWyvern | pass |  |  | 95 |
| Doed | pass |  |  | 31 |
| Doggo | pass |  |  | 52 |
| Dolphin | pass |  |  | 26 |
| Dragonfly | fail | blend gates | GATE FAIL: aim semantics: Up above Center violated; aim semantics: Dwn below Center violated | 79 |
| Dreadnoughtus | pass |  |  | 60 |
| DungBeetle | pass |  |  | 31 |
| Dunkle | pass |  |  | 91 |
| Eel | pass |  |  | 26 |
| EndDrone | pass |  |  | 18 |
| EndDrone_Lunar | pass |  |  | 79 |
| EndTank | pass |  |  | 25 |
| EndTank_Lunar | pass |  |  | 146 |
| Enforcer | fail | blend gates | GATE FAIL: aim semantics: Up above Center violated; aim semantics: Dwn below Center violated; aim semantics: Lft and Rit | 35 |
| Equus | fail | suspect clips (see above) | SUSPECT Equus-Attack-Buck: 8 bones scaled: bone transform1 scaled to (0.39, 0.39, 0.39); bone l_upperEye scaled to (2.54 | 8 |
| Exosuit | pass |  |  | 98 |
| Fasola | pass |  |  | 48 |
| FireLion | pass |  |  | 101 |
| FlyingAnt | pass |  |  | 88 |
| ForestKaiju | pass |  |  | 79 |
| Gacha | fail | blend gates | GATE FAIL: aim semantics: Up above Center violated; aim semantics: Dwn below Center violated; aim semantics: Lft and Rit | 40 |
| Galli | pass |  |  | 31 |
| GasBags | fail | extract | ERROR: InvalidDataException: ShooterGame/Content/Extinction/CoreBlueprints/DinoColorSet_GasBags: colour set definitions  | 3 |
| GiantTurtle | pass |  |  | 48 |
| Gigant | pass |  |  | 52 |
| Gigantoraptor | pass |  |  | 60 |
| Gorilla | pass |  |  | 41 |
| GrandTortugar | pass |  |  | 99 |
| Griffin | pass |  |  | 121 |
| Helicoprion | pass |  |  | 33 |
| HelperBot | fail | suspect clips (see above) | SUSPECT HelperBot_Idle_Death_Bak: 28 of 88 bones off their usual length: l_hip x0.2 (usually x1), l_ankle x0.5 (usually  | 8 |
| Hesperornis | pass |  |  | 28 |
| Hyaenodon | pass |  |  | 38 |
| IceGolem | pass |  |  | 48 |
| IceJumper | fail | blend gates | GATE FAIL: aim semantics: Up above Center violated; aim semantics: Dwn below Center violated; aim semantics: Lft and Rit | 104 |
| IceKaiju | pass |  |  | 191 |
| Iceworm_Queen | pass |  |  | 38 |
| Ichthyornis | fail | suspect clips (see above) | SUSPECT Ichthyornis-Ground-Idle_Death_Rit: 7 bones jump in length: bone l_clavicle length jumps x1.66 -> x0.99 between f | 8 |
| Iguanodon | pass |  |  | 33 |
| Jackalope | pass |  |  | 66 |
| Jerboa | pass |  |  | 43 |
| Jugbug_Oil | pass |  |  | 34 |
| Jugbug_Water | pass |  |  | 88 |
| JumpingSpider | pass |  |  | 37 |
| Kairuku | pass |  |  | 27 |
| Kaprosuchus | pass |  |  | 33 |
| Kentro | pass |  |  | 95 |
| KingKaiju | fail | blend gates | GATE FAIL: aim semantics: Up above Center violated; aim semantics: Dwn below Center violated; aim semantics: Lft and Rit | 45 |
| LanternBird | pass |  |  | 51 |
| LanternGoat | pass |  |  | 49 |
| LanternLizard | pass |  |  | 50 |
| LanternPug | pass |  |  | 44 |
| LavaGolem | pass |  |  | 101 |
| Leedsichthys | pass |  |  | 89 |
| LionfishLion | pass |  |  | 117 |
| Liopleurodon | pass |  |  | 92 |
| Lunar_Salmon | pass |  |  | 22 |
| Lystro | pass |  |  | 25 |
| Maelizard | pass |  |  | 97 |
| Mammoth | pass |  |  | 63 |
| Manta | pass |  |  | 25 |
| Manticore | pass |  |  | 106 |
| Mantis | pass |  |  | 43 |
| Megalania | pass |  |  | 42 |
| Megalodon | pass |  |  | 86 |
| Megalosaurus | pass |  |  | 57 |
| Megatherium | pass |  |  | 44 |
| Mek | pass |  |  | 282 |
| Microraptor | fail | blend gates | GATE FAIL: aim semantics: Up above Center violated; aim semantics: Dwn below Center violated; aim semantics: Lft and Rit | 37 |
| MilkGlider | pass |  |  | 32 |
| MoleRat | pass |  |  | 47 |
| Monkey | pass |  |  | 93 |
| Mosa | pass |  |  | 96 |
| Moschops | pass |  |  | 32 |
| Moth | pass |  |  | 45 |
| Neophyte | pass |  |  | 58 |
| Oasisaur | fail | suspect clips (see above) | SUSPECT Oasisaur_Fly_Death_Idle: 4 of 13 bones off their usual length: l_front_retract x0.48 (usually x1), l_back_retrac | 12 |
| Otter | pass |  |  | 40 |
| Oviraptor | pass |  |  | 38 |
| Owl | fail | blend gates | GATE FAIL: aim semantics: Up above Center violated | 104 |
| Pachy | pass |  |  | 36 |
| Pachyrhino | pass |  |  | 159 |
| Palaeoctopus | fail | suspect clips (see above) | SUSPECT Palaeoctopus_Swim_Dwn: 14 bones scaled: bone l_arm_b_base scaled to (1, 1.25, 1.25); bone l_arm_b_06 scaled to ( | 16 |
| Para | pass |  |  | 35 |
| Paracer | pass |  |  | 167 |
| Parrot | pass |  |  | 50 |
| Pegomastax | pass |  |  | 33 |
| Pela | pass |  |  | 113 |
| Phiomia | pass |  |  | 32 |
| Phoenix | pass |  |  | 42 |
| Piranha | fail | blend gates | GATE FAIL: aim semantics: Up above Center violated | 18 |
| Plesiosaur | pass |  |  | 92 |
| Procoptodon | pass |  |  | 45 |
| Ptero | pass |  |  | 39 |
| Purlovia | pass |  |  | 30 |
| Quetz | pass |  |  | 108 |
| RaceDolphin | pass |  |  | 274 |
| RaceSnow_Saber | pass |  |  | 226 |
| Raptor | pass |  |  | 39 |
| Rare_Lunar_Salmon | pass |  |  | 23 |
| Rex | pass |  |  | 42 |
| Rhino | pass |  |  | 225 |
| Rhynio | pass |  |  | 130 |
| RockDrake | pass |  |  | 68 |
| RockGolem | pass |  |  | 42 |
| RubbleGolem | pass |  |  | 279 |
| Saber | pass |  |  | 37 |
| Salmon | pass |  |  | 22 |
| Sarco | pass |  |  | 41 |
| Sauropod | pass |  |  | 35 |
| Scorpion | pass |  |  | 32 |
| Scout | fail | blend gates | GATE FAIL: aim semantics: Up above Center violated; aim semantics: Dwn below Center violated; aim semantics: Lft and Rit | 19 |
| Shapeshifter_Small | pass |  |  | 41 |
| Shastasaurus | pass |  |  | 51 |
| Sheep | pass |  |  | 59 |
| ShoulderDragon | fail | suspect clips (see above) | discover: material slot order unavailable (ShooterGame/Content/ASA/Dinos/ShoulderDragon/ShoulderDragon: material slot ar | 7 |
| Sinomacrops | fail | extract | ERROR: InvalidDataException: ShooterGame/Content/LostIsland/Dinos/Sinomacrops/DinoColorSet_Sinomacrops: colour set defin | 3 |
| SnowDragon | pass |  |  | 197 |
| SnowMonster | pass |  |  | 126 |
| SpaceDolphin | pass |  |  | 93 |
| SpaceWhale | fail | suspect clips (see above) | SUSPECT SpaceWhale_Teleport_Out: 74 bones scaled: bone root scaled to (1.53, 1, 1); bone pelvis scaled to (1, 0.28, 0.41 | 12 |
| SpiderL | pass |  |  | 44 |
| SpiderL_VAL | pass |  |  | 40 |
| SpiderS | pass |  |  | 57 |
| Spindles | pass |  |  | 40 |
| SpineyLizard | pass |  |  | 150 |
| Spino | pass |  |  | 49 |
| SpiritBear | pass |  |  | 81 |
| Stag | fail | suspect clips (see above) | SUSPECT Stag-Charge-Fwd: 8 bones scaled: bone transform1 scaled to (0.39, 0.39, 0.39); bone l_upperEye scaled to (2.54,  | 9 |
| Stego | pass |  |  | 49 |
| Summoner | fail | suspect clips (see above) | SUSPECT CSummoner-Summon4: 12 bones jump in length: bone R_topPetalB3 length jumps x1.39 -> x1.86 between frames 45 and  | 7 |
| Tapejara | pass |  |  | 58 |
| TerrorBird | pass |  |  | 46 |
| Therizino | pass |  |  | 122 |
| Thylacoleo | pass |  |  | 112 |
| Titanosaur | pass |  |  | 44 |
| Toad | pass |  |  | 31 |
| Trike | pass |  |  | 49 |
| Troodon | pass |  |  | 31 |
| Tropeognathus | pass |  |  | 58 |
| Turkey | pass |  |  | 50 |
| Turtle | pass |  |  | 38 |
| Tusoteuthis | fail | suspect clips (see above) | SUSPECT Tusoteuthis-Attack-Grab-Loop: 23 of 72 bones off their usual length: r_tentacleD2 x0.61 (usually x0.97), r_tenta | 10 |
| VRDaeodon | fail | suspect clips (see above) | SUSPECT Daeodon-Charge-Fwd: 8 bones scaled: bone transform1 scaled to (0.39, 0.39, 0.39); bone l_upperEye scaled to (2.5 | 9 |
| VREndDrone | pass |  |  | 16 |
| VRGigant | pass |  |  | 33 |
| VRRaptor | pass |  |  | 32 |
| VRRex | pass |  |  | 26 |
| VRTrike | pass |  |  | 28 |
| VRYutyrannus | pass |  |  | 96 |
| ValMegaraptor | pass |  |  | 57 |
| Vulture | pass |  |  | 36 |
| Wyvern_Ash | pass |  |  | 110 |
| Wyvern_Fire | pass |  |  | 45 |
| Wyvern_Ice | pass |  |  | 108 |
| Wyvern_Lightning | pass |  |  | 103 |
| Wyvern_Poison | pass |  |  | 102 |
| Xenomorph | pass |  |  | 118 |
| Xiphactinus_ASA | pass |  |  | 215 |
| Yeti | pass |  |  | 66 |
| YiLing | pass |  |  | 52 |
| YoungIceFox_DinoCompanion | pass |  |  | 122 |
| Yutyrannus | pass |  |  | 37 |
| Zeppelin | pass |  |  | 26 |
| camelsaurus | pass |  |  | 210 |
