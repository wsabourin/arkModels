# Batch build summary

Generated 2026-11-09 12:59 by `scripts/batch_build.py`; 237 of 237 listed creatures run.

- **pass** (all gates): 215
- **fail**: 22
- **timeout**: 0

Passing is not the same as correct: the gates check structure, motion and that each
region recolours its own area. Region placement still needs the wiki sheet, and
animation the contact sheet (HANDOFF.md, Verification discipline).

## Failures by cause

### 4 × suspect clips (see above) :: SUSPECT <name>: N bones scaled: bone transformN scaled to (N, N, N); bone l_upperEye scaled to (N, N, N); bone transformN scaled to (N, N, N)

Daeodon, Equus, Stag, VRDaeodon

### 3 × extract :: ERROR: InvalidDataException: <path> colour set definitions not found in the raw bytes

Arthro, GasBags, Sinomacrops

### 1 × suspect clips (see above) :: SUSPECT <name>: N bones scaled: bone <name> scaled to (N, N, N); bone <name> scaled to (N, N, N); bone <name> scaled to (N, N, N)

Acrocanthosaurus

### 1 × extract :: ERROR: InvalidDataException: <path> raw colour set read disagrees with the property parse

Ceratosaurus_ASA

### 1 × suspect clips (see above) :: SUSPECT <name>: N bones jump in length: bone l_thigh_muscle_N length jumps xN -> xN between frames N and N; bone c_neck_muscle_N length jumps xN -> xN between f

DarkPegasus

### 1 × blend gates :: GATE FAIL: aim check: no vertices weighted to the head bone c_head or below it; aim semantics: Up above Center violated; aim semantics: Dwn below Center violate

Direbear_LL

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

### 1 × blend gates :: GATE FAIL: aim semantics: Up above Center violated

Manta

### 1 × suspect clips (see above) :: SUSPECT <name>: N of N bones off their usual length: r_tentacleDN xN (usually xN), r_tentacleDN xN (usually xN), r_tentacleDN xN (usually xN), r_tentacleBN xN (

Tusoteuthis

## Passing builds with checks that could not run

- aim check skipped (no aim set or no head found): 70: Amargasaurus, Andrewsarchus, AngelFox, Archelon_ASA, Axolotl_Small, Basilisk, Bison, BoaFrill, BrainSlug, Cat, Cerberus, Chameleon, Cherufe, Cnidaria, Concavenator, Crab, Cryolophosaurus, Deathworm, Defender, Deinonychus, DeinosuchusASA, DeinotheriumASA, DesertKaiju, DevilFox, Dinopithecus, Doggo, Dreadnoughtus, EndDrone, EndDrone_Lunar, EndTank, EndTank_Lunar, Exosuit, Fasola, FireLion, Gigant, Gigantoraptor, GrandTortugar, Griffin, IceKaiju, Iceworm_Queen, Jackalope, Jerboa, Jugbug_Oil, Jugbug_Water, JumpingSpider, Kaprosuchus, LionfishLion, Mek, Moth, Neophyte, Parrot, Ptero, Sarco, Shapeshifter_Small, Shastasaurus, SnowDragon, SnowMonster, SpineyLizard, SpiritBear, Stego, Therizino, VREndDrone, VRGigant, ValMegaraptor, Vulture, Xiphactinus_ASA, YiLing, YoungIceFox_DinoCompanion, Zeppelin, camelsaurus
- no wiki reference (regions not compared): 135: Allo, Amargasaurus, Andrewsarchus, AngelFox, Ankylo, Ant, Archa, Archelon_ASA, Axolotl_Small, Bat, Beaver, Bee, Bee_Queen, Bigfoot, BoaFrill, Bot, BrainSlug, BunnyOviraptor, Carno, CaveWolf, Cerberus, Chalico, ChalkGolem, Chameleon, Cherufe, ChupaCabra, Cnidaria, Coel, Crab, CrystalWyvern_Blood, CrystalWyvern_Ember, CrystalWyvern_WS, Defender, DeinosuchusASA, DeinotheriumASA, DesertKaiju, DevilFox, Dilo, DinoCompanion, Dinopithecus, Diplocaulus, Direbear, DodoRex, DodoWyvern, Doggo, Dolphin, Dragonfly, DungBeetle, Eel, EndDrone, EndDrone_Lunar, EndTank, EndTank_Lunar, Exosuit, FireLion, FlyingAnt, ForestKaiju, Galli, GiantTurtle, Gorilla, Griffin, Helicoprion, IceGolem, IceJumper, IceKaiju, Iceworm_Queen, Jackalope, Jugbug_Oil, Jugbug_Water, JumpingSpider, Kentro, KingKaiju, LanternGoat, LanternLizard, LanternPug, LavaGolem, LionfishLion, Lunar_Salmon, Lystro, Maelizard, Manticore, MilkGlider, MoleRat, Monkey, Mosa, Moth, Neophyte, Owl, Pachyrhino, Para, Pela, Ptero, Quetz, RaceDolphin, RaceSnow_Saber, Rare_Lunar_Salmon, Rhino, RockGolem, RubbleGolem, Saber, Salmon, Sauropod, Scorpion, Shapeshifter_Small, Sheep, SnowDragon, SnowMonster, SpaceDolphin, SpiderL, SpiderL_VAL, SpiderS, Spindles, SpineyLizard, SpiritBear, TerrorBird, Toad, Trike, Tropeognathus, Turtle, VREndDrone, VRGigant, VRRaptor, VRRex, VRTrike, VRYutyrannus, Wyvern_Ash, Wyvern_Fire, Wyvern_Ice, Wyvern_Lightning, Wyvern_Poison, Xiphactinus_ASA, Yeti, YoungIceFox_DinoCompanion, Zeppelin, camelsaurus
- review notes (one or two bones scaled, stretched or jumping): 215: Allo, Amargasaurus, Andrewsarchus, AngelFox, Angler, Ankylo, Ant, Archa, Archelon_ASA, Argent, Axolotl_Small, Baryonyx, Basilisk, Basilosaurus, Bat, Beaver, Bee, Bee_Queen, Bigfoot, Bison, BoaFrill, Boaratos, Bot, BrainSlug, BunnyOviraptor, Carcha, Carno, Cat, CaveWolf, Cerberus, Chalico, ChalkGolem, Chameleon, Cherufe, ChupaCabra, Cnidaria, Coel, Compy, Concavenator, Crab, Cryolophosaurus, CrystalWyvern_Blood, CrystalWyvern_Ember, CrystalWyvern_WS, Deathworm, Defender, Deinonychus, DeinosuchusASA, DeinotheriumASA, DesertKaiju, Desmodus, DevilFox, Dilo, Dimetro, Dimorph, DinoCompanion, Dinopithecus, Diplocaulus, Diplodocus, Direbear, Direwolf, Direwolf_LL, Dodo, DodoRex, DodoWyvern, Doed, Doggo, Dolphin, Dragonfly, Dreadnoughtus, DungBeetle, Dunkle, Eel, EndDrone, EndDrone_Lunar, EndTank, EndTank_Lunar, Enforcer, Exosuit, Fasola, FireLion, FlyingAnt, ForestKaiju, Gacha, Galli, GiantTurtle, Gigant, Gigantoraptor, Gorilla, GrandTortugar, Griffin, Helicoprion, Hesperornis, Hyaenodon, IceGolem, IceJumper, IceKaiju, Iceworm_Queen, Iguanodon, Jackalope, Jerboa, Jugbug_Oil, Jugbug_Water, JumpingSpider, Kairuku, Kaprosuchus, Kentro, KingKaiju, LanternBird, LanternGoat, LanternLizard, LanternPug, LavaGolem, Leedsichthys, LionfishLion, Liopleurodon, Lunar_Salmon, Lystro, Maelizard, Mammoth, Manticore, Mantis, Megalania, Megalodon, Megalosaurus, Megatherium, Mek, Microraptor, MilkGlider, MoleRat, Monkey, Mosa, Moschops, Moth, Neophyte, Otter, Oviraptor, Owl, Pachy, Pachyrhino, Para, Paracer, Parrot, Pegomastax, Pela, Phiomia, Phoenix, Piranha, Plesiosaur, Procoptodon, Ptero, Purlovia, Quetz, RaceDolphin, RaceSnow_Saber, Raptor, Rare_Lunar_Salmon, Rex, Rhino, Rhynio, RockDrake, RockGolem, RubbleGolem, Saber, Salmon, Sarco, Sauropod, Scorpion, Scout, Shapeshifter_Small, Shastasaurus, Sheep, SnowDragon, SnowMonster, SpaceDolphin, SpiderL, SpiderL_VAL, SpiderS, Spindles, SpineyLizard, Spino, SpiritBear, Stego, Tapejara, TerrorBird, Therizino, Thylacoleo, Titanosaur, Toad, Trike, Troodon, Tropeognathus, Turkey, Turtle, VREndDrone, VRGigant, VRRaptor, VRRex, VRTrike, VRYutyrannus, ValMegaraptor, Vulture, Wyvern_Ash, Wyvern_Fire, Wyvern_Ice, Wyvern_Lightning, Wyvern_Poison, Xenomorph, Xiphactinus_ASA, Yeti, YiLing, YoungIceFox_DinoCompanion, Yutyrannus, Zeppelin, camelsaurus
- warnings (e.g. material without a base texture, flat placeholder): 20: Archelon_ASA, Boaratos, Deathworm, DeinosuchusASA, DeinotheriumASA, DesertKaiju, Dragonfly, Exosuit, Iceworm_Queen, Maelizard, Scout, SpaceDolphin, SpiderS, VREndDrone, VRGigant, VRRaptor, VRRex, VRTrike, Xiphactinus_ASA, Zeppelin
- regions defined but painted in no mask: 89: AngelFox, Ant, Archa, Archelon_ASA, Beaver, Bigfoot, Bison, Boaratos, BrainSlug, Carno, Cat, Cerberus, ChalkGolem, Chameleon, Cryolophosaurus, Deathworm, Deinonychus, DeinosuchusASA, DeinotheriumASA, DesertKaiju, Desmodus, DevilFox, Dinopithecus, Direbear, Direwolf, Direwolf_LL, DodoWyvern, Doggo, Eel, Enforcer, Fasola, FireLion, FlyingAnt, Gacha, Gorilla, Helicoprion, IceGolem, IceJumper, Iceworm_Queen, Jackalope, JumpingSpider, LanternGoat, LanternLizard, LanternPug, LavaGolem, Lunar_Salmon, Maelizard, Mammoth, Mantis, Megalosaurus, Microraptor, Moschops, Pachy, Pachyrhino, Paracer, Parrot, Pegomastax, Pela, Phoenix, Piranha, Procoptodon, RaceSnow_Saber, Rare_Lunar_Salmon, Rhino, RockGolem, RubbleGolem, Salmon, Sarco, Sheep, SpaceDolphin, SpiderS, Tapejara, TerrorBird, Titanosaur, Tropeognathus, Turtle, VRGigant, VRRaptor, VRRex, ValMegaraptor, Vulture, Wyvern_Ash, Wyvern_Fire, Wyvern_Ice, Wyvern_Lightning, Xenomorph, Xiphactinus_ASA, Yeti, YoungIceFox_DinoCompanion

## Per creature

| creature | status | step | error | s |
|---|---|---|---|---|
| Achatina | fail | suspect clips (see above) | SUSPECT Achatina-Hide-Idle: 19 of 45 bones off their usual length: c_neck3 x0.23 (usually x1.25), c_neck4 x0.75 (usually | 9 |
| Acrocanthosaurus | fail | suspect clips (see above) | SUSPECT Acro_AdrenalineSwelling_Additive: 10 bones scaled: bone HeadAdrenaline_M scaled to (1.5, 1.5, 1.5); bone Neck4Ad | 14 |
| Allo | pass |  |  | 52 |
| Amargasaurus | pass |  |  | 50 |
| Andrewsarchus | pass |  |  | 39 |
| AngelFox | pass |  |  | 64 |
| Angler | pass |  |  | 24 |
| Ankylo | pass |  |  | 56 |
| Ant | pass |  |  | 30 |
| Archa | pass |  |  | 59 |
| Archelon_ASA | pass |  |  | 37 |
| Argent | pass |  |  | 64 |
| Arthro | fail | extract | ERROR: InvalidDataException: ShooterGame/Content/PrimalEarth/CoreBlueprints/DinoColorSet_Arthro: colour set definitions  | 4 |
| Axolotl_Small | pass |  |  | 43 |
| Baryonyx | pass |  |  | 41 |
| Basilisk | pass |  |  | 37 |
| Basilosaurus | pass |  |  | 35 |
| Bat | pass |  |  | 55 |
| Beaver | pass |  |  | 47 |
| Bee | pass |  |  | 33 |
| Bee_Queen | pass |  |  | 33 |
| Bigfoot | pass |  |  | 70 |
| Bison | pass |  |  | 63 |
| BoaFrill | pass |  |  | 44 |
| Boaratos | pass |  |  | 68 |
| BogSpider | fail | suspect clips (see above) | SUSPECT BogSpider_Sling_Takeoff_Air: 25 bones jump in length: bone r_leg_fore_1 length jumps x1.04 -> x0.63 between fram | 17 |
| Bot | pass |  |  | 94 |
| BrainSlug | pass |  |  | 45 |
| BunnyOviraptor | pass |  |  | 51 |
| Carcha | pass |  |  | 63 |
| Carno | pass |  |  | 45 |
| Cat | pass |  |  | 37 |
| CaveWolf | pass |  |  | 105 |
| Ceratosaurus_ASA | fail | extract | ERROR: InvalidDataException: ShooterGame/Content/ASA/Dinos/Ceratosaurus/Dinos/DinoColorSet_Cerato_ASA: raw colour set re | 3 |
| Cerberus | pass |  |  | 71 |
| Chalico | pass |  |  | 51 |
| ChalkGolem | pass |  |  | 102 |
| Chameleon | pass |  |  | 49 |
| Cherufe | pass |  |  | 39 |
| ChupaCabra | pass |  |  | 163 |
| Cnidaria | pass |  |  | 22 |
| Coel | pass |  |  | 34 |
| Compy | pass |  |  | 36 |
| Concavenator | pass |  |  | 52 |
| Crab | pass |  |  | 37 |
| Cryolophosaurus | pass |  |  | 56 |
| CrystalWyvern_Blood | pass |  |  | 51 |
| CrystalWyvern_Ember | pass |  |  | 52 |
| CrystalWyvern_WS | pass |  |  | 51 |
| Daeodon | fail | suspect clips (see above) | SUSPECT Daeodon-Charge-Fwd: 8 bones scaled: bone transform1 scaled to (0.39, 0.39, 0.39); bone l_upperEye scaled to (2.5 | 10 |
| DarkPegasus | fail | suspect clips (see above) | SUSPECT DarkPegasus_Torpid_Death_Fwd: 18 bones jump in length: bone l_thigh_muscle_02 length jumps x0.93 -> x1.77 betwee | 10 |
| Deathworm | pass |  |  | 43 |
| Defender | pass |  |  | 82 |
| Deinonychus | pass |  |  | 65 |
| DeinosuchusASA | pass |  |  | 217 |
| DeinotheriumASA | pass |  |  | 131 |
| DesertKaiju | pass |  |  | 83 |
| Desmodus | pass |  |  | 50 |
| DevilFox | pass |  |  | 45 |
| Dilo | pass |  |  | 41 |
| Dimetro | pass |  |  | 38 |
| Dimorph | pass |  |  | 38 |
| DinoCompanion | pass |  |  | 82 |
| Dinopithecus | pass |  |  | 72 |
| Diplocaulus | pass |  |  | 38 |
| Diplodocus | pass |  |  | 43 |
| Direbear | pass |  |  | 67 |
| Direbear_LL | fail | blend gates | GATE FAIL: aim check: no vertices weighted to the head bone c_head or below it; aim semantics: Up above Center violated; | 23 |
| Direwolf | pass |  |  | 71 |
| Direwolf_LL | pass |  |  | 60 |
| Dodo | pass |  |  | 41 |
| DodoRex | pass |  |  | 27 |
| DodoWyvern | pass |  |  | 52 |
| Doed | pass |  |  | 45 |
| Doggo | pass |  |  | 59 |
| Dolphin | pass |  |  | 37 |
| Dragonfly | pass |  |  | 32 |
| Dreadnoughtus | pass |  |  | 55 |
| DungBeetle | pass |  |  | 40 |
| Dunkle | pass |  |  | 37 |
| Eel | pass |  |  | 37 |
| EndDrone | pass |  |  | 137 |
| EndDrone_Lunar | pass |  |  | 76 |
| EndTank | pass |  |  | 120 |
| EndTank_Lunar | pass |  |  | 22 |
| Enforcer | pass |  |  | 39 |
| Equus | fail | suspect clips (see above) | SUSPECT Equus-Attack-Buck: 8 bones scaled: bone transform1 scaled to (0.39, 0.39, 0.39); bone l_upperEye scaled to (2.54 | 9 |
| Exosuit | pass |  |  | 46 |
| Fasola | pass |  |  | 47 |
| FireLion | pass |  |  | 38 |
| FlyingAnt | pass |  |  | 33 |
| ForestKaiju | pass |  |  | 200 |
| Gacha | pass |  |  | 47 |
| Galli | pass |  |  | 36 |
| GasBags | fail | extract | ERROR: InvalidDataException: ShooterGame/Content/Extinction/CoreBlueprints/DinoColorSet_GasBags: colour set definitions  | 3 |
| GiantTurtle | pass |  |  | 116 |
| Gigant | pass |  |  | 63 |
| Gigantoraptor | pass |  |  | 46 |
| Gorilla | pass |  |  | 51 |
| GrandTortugar | pass |  |  | 105 |
| Griffin | pass |  |  | 63 |
| Helicoprion | pass |  |  | 88 |
| HelperBot | fail | suspect clips (see above) | SUSPECT HelperBot_Idle_Death_Bak: 28 of 88 bones off their usual length: l_hip x0.2 (usually x1), l_ankle x0.5 (usually  | 9 |
| Hesperornis | pass |  |  | 30 |
| Hyaenodon | pass |  |  | 53 |
| IceGolem | pass |  |  | 158 |
| IceJumper | pass |  |  | 50 |
| IceKaiju | pass |  |  | 134 |
| Iceworm_Queen | pass |  |  | 94 |
| Ichthyornis | fail | suspect clips (see above) | SUSPECT Ichthyornis-Ground-Idle_Death_Rit: 7 bones jump in length: bone l_clavicle length jumps x1.66 -> x0.99 between f | 10 |
| Iguanodon | pass |  |  | 45 |
| Jackalope | pass |  |  | 69 |
| Jerboa | pass |  |  | 59 |
| Jugbug_Oil | pass |  |  | 45 |
| Jugbug_Water | pass |  |  | 41 |
| JumpingSpider | pass |  |  | 46 |
| Kairuku | pass |  |  | 37 |
| Kaprosuchus | pass |  |  | 45 |
| Kentro | pass |  |  | 46 |
| KingKaiju | pass |  |  | 47 |
| LanternBird | pass |  |  | 164 |
| LanternGoat | pass |  |  | 100 |
| LanternLizard | pass |  |  | 102 |
| LanternPug | pass |  |  | 34 |
| LavaGolem | pass |  |  | 44 |
| Leedsichthys | pass |  |  | 36 |
| LionfishLion | pass |  |  | 71 |
| Liopleurodon | pass |  |  | 38 |
| Lunar_Salmon | pass |  |  | 23 |
| Lystro | pass |  |  | 33 |
| Maelizard | pass |  |  | 40 |
| Mammoth | pass |  |  | 70 |
| Manta | fail | blend gates | GATE FAIL: aim semantics: Up above Center violated | 24 |
| Manticore | pass |  |  | 62 |
| Mantis | pass |  |  | 45 |
| Megalania | pass |  |  | 47 |
| Megalodon | pass |  |  | 33 |
| Megalosaurus | pass |  |  | 71 |
| Megatherium | pass |  |  | 56 |
| Mek | pass |  |  | 245 |
| Microraptor | pass |  |  | 63 |
| MilkGlider | pass |  |  | 37 |
| MoleRat | pass |  |  | 164 |
| Monkey | pass |  |  | 55 |
| Mosa | pass |  |  | 52 |
| Moschops | pass |  |  | 53 |
| Moth | pass |  |  | 47 |
| Neophyte | pass |  |  | 78 |
| Oasisaur | fail | suspect clips (see above) | SUSPECT Oasisaur_Fly_Death_Idle: 4 of 13 bones off their usual length: l_front_retract x0.48 (usually x1), l_back_retrac | 13 |
| Otter | pass |  |  | 61 |
| Oviraptor | pass |  |  | 54 |
| Owl | pass |  |  | 114 |
| Pachy | pass |  |  | 52 |
| Pachyrhino | pass |  |  | 39 |
| Palaeoctopus | fail | suspect clips (see above) | SUSPECT Palaeoctopus_Swim_Dwn: 14 bones scaled: bone l_arm_b_base scaled to (1, 1.25, 1.25); bone l_arm_b_06 scaled to ( | 18 |
| Para | pass |  |  | 39 |
| Paracer | pass |  |  | 46 |
| Parrot | pass |  |  | 50 |
| Pegomastax | pass |  |  | 40 |
| Pela | pass |  |  | 68 |
| Phiomia | pass |  |  | 40 |
| Phoenix | pass |  |  | 52 |
| Piranha | pass |  |  | 29 |
| Plesiosaur | pass |  |  | 39 |
| Procoptodon | pass |  |  | 64 |
| Ptero | pass |  |  | 56 |
| Purlovia | pass |  |  | 42 |
| Quetz | pass |  |  | 60 |
| RaceDolphin | pass |  |  | 30 |
| RaceSnow_Saber | pass |  |  | 43 |
| Raptor | pass |  |  | 52 |
| Rare_Lunar_Salmon | pass |  |  | 26 |
| Rex | pass |  |  | 53 |
| Rhino | pass |  |  | 57 |
| Rhynio | pass |  |  | 77 |
| RockDrake | pass |  |  | 55 |
| RockGolem | pass |  |  | 51 |
| RubbleGolem | pass |  |  | 52 |
| Saber | pass |  |  | 51 |
| Salmon | pass |  |  | 36 |
| Sarco | pass |  |  | 50 |
| Sauropod | pass |  |  | 40 |
| Scorpion | pass |  |  | 38 |
| Scout | pass |  |  | 25 |
| Shapeshifter_Small | pass |  |  | 43 |
| Shastasaurus | pass |  |  | 53 |
| Sheep | pass |  |  | 70 |
| ShoulderDragon | fail | suspect clips (see above) | discover: material slot order unavailable (ShooterGame/Content/ASA/Dinos/ShoulderDragon/ShoulderDragon: material slot ar | 5 |
| Sinomacrops | fail | extract | ERROR: InvalidDataException: ShooterGame/Content/LostIsland/Dinos/Sinomacrops/DinoColorSet_Sinomacrops: colour set defin | 3 |
| SnowDragon | pass |  |  | 91 |
| SnowMonster | pass |  |  | 82 |
| SpaceDolphin | pass |  |  | 102 |
| SpaceWhale | fail | suspect clips (see above) | SUSPECT SpaceWhale_Teleport_Out: 74 bones scaled: bone root scaled to (1.53, 1, 1); bone pelvis scaled to (1, 0.28, 0.41 | 13 |
| SpiderL | pass |  |  | 50 |
| SpiderL_VAL | pass |  |  | 48 |
| SpiderS | pass |  |  | 65 |
| Spindles | pass |  |  | 43 |
| SpineyLizard | pass |  |  | 41 |
| Spino | pass |  |  | 54 |
| SpiritBear | pass |  |  | 79 |
| Stag | fail | suspect clips (see above) | SUSPECT Stag-Charge-Fwd: 8 bones scaled: bone transform1 scaled to (0.39, 0.39, 0.39); bone l_upperEye scaled to (2.54,  | 12 |
| Stego | pass |  |  | 55 |
| Summoner | fail | suspect clips (see above) | SUSPECT CSummoner-Summon4: 12 bones jump in length: bone R_topPetalB3 length jumps x1.39 -> x1.86 between frames 45 and  | 9 |
| Tapejara | pass |  |  | 65 |
| TerrorBird | pass |  |  | 58 |
| Therizino | pass |  |  | 72 |
| Thylacoleo | pass |  |  | 59 |
| Titanosaur | pass |  |  | 57 |
| Toad | pass |  |  | 42 |
| Trike | pass |  |  | 52 |
| Troodon | pass |  |  | 35 |
| Tropeognathus | pass |  |  | 63 |
| Turkey | pass |  |  | 55 |
| Turtle | pass |  |  | 40 |
| Tusoteuthis | fail | suspect clips (see above) | SUSPECT Tusoteuthis-Attack-Grab-Loop: 23 of 72 bones off their usual length: r_tentacleD2 x0.61 (usually x0.97), r_tenta | 11 |
| VRDaeodon | fail | suspect clips (see above) | SUSPECT Daeodon-Charge-Fwd: 8 bones scaled: bone transform1 scaled to (0.39, 0.39, 0.39); bone l_upperEye scaled to (2.5 | 10 |
| VREndDrone | pass |  |  | 18 |
| VRGigant | pass |  |  | 37 |
| VRRaptor | pass |  |  | 35 |
| VRRex | pass |  |  | 29 |
| VRTrike | pass |  |  | 32 |
| VRYutyrannus | pass |  |  | 38 |
| ValMegaraptor | pass |  |  | 113 |
| Vulture | pass |  |  | 45 |
| Wyvern_Ash | pass |  |  | 235 |
| Wyvern_Fire | pass |  |  | 53 |
| Wyvern_Ice | pass |  |  | 171 |
| Wyvern_Lightning | pass |  |  | 54 |
| Wyvern_Poison | pass |  |  | 49 |
| Xenomorph | pass |  |  | 232 |
| Xiphactinus_ASA | pass |  |  | 34 |
| Yeti | pass |  |  | 81 |
| YiLing | pass |  |  | 49 |
| YoungIceFox_DinoCompanion | pass |  |  | 71 |
| Yutyrannus | pass |  |  | 45 |
| Zeppelin | pass |  |  | 32 |
| camelsaurus | pass |  |  | 50 |
