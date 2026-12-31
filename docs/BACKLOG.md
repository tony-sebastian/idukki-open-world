# Backlog

The next tasks, in order and each with a check that says when it is done, are in `docs/HANDOVER.md`.

What the owner has asked for and is not built yet, in the order it will be done. Move an item to `CHANGELOG.md` when it ships.

Rewritten on 2026-12-29: what is built was taken out (it is in `CHANGELOG.md`), and what is left is here.

1. Waits for the owner's eyes and ears, nothing to build before that: how the game runs on his laptop (level and frame rate), the feel of the mouse, the jeep, the auto and the urumi, every sound, every bird call
   (`Builds/Previews/bird_calls.wav`), the Malayalam lines in `People/Lines` and on the screen, the bus fares, the colours of the auto.
2. Waits for a decision of his: the story and missions; the art in the land (test view `Builds/Previews/art_*.png`); where the club is near which a house should be sold; real shop fronts from his photos.
3. Waits for material: the recording for the town festival (`WORLD_LIFE.md`); realistic models of cow, goat, dog, hens and forest animals that may be sold in a game (the free ones are stylised, and home-made ones would look like toys,
   which he has ruled out); voices for people.
4. The rest of Idukki district, with Kulamavu dam ("rest of Idukki later", 2026-12-28).
5. (Done 2026-12-31: the teleport is out.)
6. Tests: add a play test with every new thing the player can do.
7. Vehicles, unknown figures: the jeep's low range and fifth gear, a measured 0-60 time (`VEHICLES.md`).
8. The look, from the owner's two videos of 2026-12-29 (`.claude/skills/idukki-game/references/graphics-techniques.md`), in this order, he said yes to beginning with the first: time of day with low sun, night and lamps (built 2026-12-29, waits for his eyes); then volumetric mist in the valleys; rock with
   real shape near the player; clear coat on vehicles, light through cloth and skin; wet edges and puddles; weak motion blur, depth of field when talking. And a workshop to paint the jeep and buy fittings.
9. Speed and size, from the owner's third video of 2026-12-29 (`.claude/skills/idukki-game/references/performance-techniques.md`), in this order: static batching off (52% of the game's data are glued copies of meshes), 16-bit meshes,
   walkers used again instead of made anew, painted light under street lamps, occlusion culling as a trial.
10. From the three sources of 2026-12-29 (`.claude/skills/idukki-game/references/studio-voice-music.md`): music (ACE-Step, needs a graphics card, so the owner's Colab); mouths that follow the words (tool made and tried on our man; needs voices);
   a long-run test that counts objects and memory; a table of every way to earn and spend.
10b. Roads.
   Still wrong: (1) steps of more than 15 cm where road surfaces overlap: 6 of 1,186 points in Kattappana, all at one spot (east 3884, north -15454, where two junctions' surfaces lie on each other; worst 0.55 m), none anywhere
   else (measured on the whole world, 2026-12-29). The step test prints every such place in the edit-test log (`IDUKKI_ROAD_STEPS`).
   Tried on the way and measured: one fan through the cut road ends only (59 built, 21 of 209 points stepped, holes
   suspected); a fan to the far side of every arm (59 built, 42 of 813 stepped, 3 centre-line points unpaved where two
   junctions 6 m apart each left the link between them to the other); joining junctions closer than 16 m into one
   surface (no holes, 39 of 738); round patches and the hub's edge following their own roads (10 of about 730).
   Also still wrong at junctions: where the ground falls away beside a junction, the face under its edge is a flat
   sheet with a stone texture, not a built wall with a coping and weep holes. A junction's tarmac runs a few metres up
   an earth track that joins it, with a straight edge. Where one road's strip lies exactly on another's (a side road
   on the main road's tarmac) the two surfaces are at one height and may shimmer against each other at a distance.
   (2) Hairpins: looked at from above at the tightest places on 2026-12-29; a bank or a breast wall lies between the legs everywhere, no road hangs over another. (3) and (5), the river too wide under its bridge and the heap of earth
   by the main junction: not seen any more in the pictures of 2026-12-29. (4) Cured: bridges have posts, rails and joints.
11. Later: online play, Android (see `ROADMAP.md`).

## Next, in the owner's order (evening of 2026-12-28)

N1. [x] Standing still, he does not turn with the camera: the view goes all the way round him and shows his face.
N2. [x] Speed: the owner is content with Extra Low on his laptop and will test other levels himself; not a task now. (Fixed on the way: the chosen level reached only the squares loaded at the time.)
N3. [x] Town junctions that differ from place to place: 32 trades in 20 rooms, five kinds of landmark, shopkeepers, things to buy (item 9). Still open: real shop fronts from the owner's photos.
N4. [x] People who fight back, and police (`docs/COMBAT.md`, `docs/WORLD_LIFE.md`).
N5. [x] Trees as other games make them (sprays and fronds as pictures on bent cards, crown lighting, far pictures from the side and from above), and only trees that grow in Idukki, each where it grows.
N6. [x] A marijuana plantation hidden in the forest. Scenery; not shown to the player on the map.
N7. [x] Important places highlighted on the map.
N8. [x] Teleport to any spot marked on the map, to each important place and to the hidden plantation (`CheckTeleport`). TEMPORARY, for checking: to be removed later.
V1. [x] Grass (owner's video "6 simple tips to improve grass billboards", youtu.be/yhVFZ98kTNM; done before N4): clumps of at least four planes, off centre, of different sizes and pictures,
    tilted so that they fill from above, the foot faded into the ground.
V2. [x] Level of detail (owner's videos youtu.be/h_WVyT0SYN4 and youtube.com/shorts/_7XgnvcIXnY; after V1, before N4): the swap faded and with a margin, levels for people, vehicles and shop
    things (Unity's Mesh LOD), houses of far squares as one shape, people far off lighter and thinking less often, textures streamed, the outline the same at every level.
N9. [x] Up steep roads: 30% more pull, 20% more speed, never slower than 40 km/h (jeep) and 35 km/h (auto).
V3. [x] Far trees (owner's video of 2026-12-29, "a million trees"): 256 views of each tree on one card, with facing and depth, so the light on them follows the sun (`World/FarTreeBaker`).
V4. [x] Wind (owner's video of 2026-12-29, "Grassworks 2.0"): three layers of gusts for grass and trees, stronger with the weather (`IdukkiWind.hlsl`).
J1. [x] The jeep is the Mahindra Major by Aakash Damare (owner, 2026-12-29), credited in the game.
J1a. [x] The driver's back no longer comes through his seat; the number plate sits on the back door in two lines.
F1. [x] Flicker (owner, 2026-12-29: somebody else saw it too, on every level): smoothed over time, 97% less, measured (`HuntForFlicker`).
Put by on 2026-12-29 because the owner has other work first; go on here in this order:
L1. [ ] Far street lamps that light the road (painted light, real light only for the nearest), and people on the road who are used again instead of made anew. Written, not yet checked.
L2. [ ] The mirrors of the new jeep: look at them in the running game and send the owner a picture (he asked; they work only from the driver's seat, on Medium and higher).
L3. [ ] The look, one after the other, each compared before and after: mist in the valleys; clear coat on paint and wet edges; light through leaves and cloth; rock with real shape; weak motion blur; a soft background in talk.
L4. [ ] Trial of Unity 6.7's bounced light and reflections, for High and Ultra, with leaves and terrain.
L5. [ ] Things hidden behind hills not drawn: a trial on a PC with a real graphics card.
Later, not to be started before the owner says so (his words of 2026-12-29, about the jeep):
J2. [ ] Wipers that run while it rains (the Major has two; `Weather.Wet` and rain are there).
J3. [ ] More people in the jeep: two more in front beside the driver, three on each side bench in the back.
J4. [ ] People who stand on the outside, as in Idukki: on the step at the back, and at the left and right openings with the feet on the side step and the hands on the rod above the door. First study photos and films of how
    they stand, hold on and lean in bends; children never on the outside.
Not now: missions (the owner decides the story first), the rest of Idukki district.

## Day of 2026-12-28 (the owner's words, in his order; a line is ticked only when tested and looked at)

R1. [x] Junctions smooth as tarred road: no steps, creases or sharp corners (`JunctionBuilder`).
R2. [x] Water, "very important, the physics should be perfect": rivers broader; proper water under bridges; from under water, looking up, the surface seen from below; diving and swimming;
    vehicles in water. All of it tested.
R3. [x] Adimali and Kallarkutty dam: the world was extended to them and to the Idukki dams; six dams are built (`DamBuilder`).
    Lower Periyar and Sengulam followed on 2026-12-29, with gates that open in the rain and rock under the arch. Open: Kulamavu (it lies west of the built country and comes with the rest of the district);
    the off-road track crosses no stream, because no stream lies on a slope a jeep can climb near his house.
R4. [x] Fish and crocodiles in the reservoirs.
R5. [x] An off-road track, extremely realistic to drive.

## Night of 2026-12-28: the order of work (owner asleep; decide, note the decision, do not wait)

Nothing is left "to fix later": an item is done when it is tested, looked at in pictures, documented and pushed.

1. [x] The person's body and stance (P1).
2. [x] Vehicles V1, V2, V3 below.
2a. [x] D1, D2 the driver and the jeep's cabin (below).
2b. [x] F1 footsteps, then F2 collisions and damage (below).
3. [x] P2 jump, climb, fall; P3 bridge railings; P4 water.
4. [x] The start of the game (S1 to S3 below).
5. [x] The large map and road signs (M1, M2).
6. [x] The world grows (W1, W2); W3, the whole district, later.
7. [x] The look: real colour (done); clothes (done). Art in the land and the second state of the world: a test view first.
8. [x] P5 acrobatics, P6 urumi.

### The driver and the jeep's cabin (owner, 2026-12-28)
D1. [x] The jeep's steering has an extra piece sticking out towards the driver, in both views: an old wheel and column left inside the body model.
D2. [x] The driver's legs go through the floor of the jeep and the auto, sometimes below the road. Feet on the floor and pedals.

### Footsteps and collisions (owner, 2026-12-28)
F1. [x] Footsteps are still generated by code and do not sound like steps. Real recordings by surface (tarmac, laterite soil, grass and leaves,
    concrete, wood, water), several of each, never the same one twice running; walking, running, landing. Then check that no other
    generated sound is left in the game.
F2. [x] Collisions as in the big open-world games: dents and scratches, broken glass and lamps, smoke, then fire, then an explosion. A burnt-out
    vehicle cannot be used and is cleared away after a while when nobody is looking. Settings gets "Vehicle damage" on or off.
    Look up how GTA and others do it before building.

### The start of the game (owner, 2026-12-28)
S1. [x] The game starts in the player's house in Perinjamkutty: he comes out of the door on foot, as in GTA, with one vehicle parked outside.
    It is also where the game is saved.
S2. [x] Other vehicles are driving about from the start.
S3. [x] More houses can be bought and used the same way. One idea of his: near the Adikaniti club and court (his spelling; find it in the map data).

Decided: "Adikaniti club and court" is not in the map data. The nearest thing it has is the Vyjayanthy Arts and Sports Club, so the house for sale stands
near that (4,50,000 rupees; he starts with 5,00,000). The owner should say where the real place is.
Earning money: carrying passengers (done, `FareWork`); more kinds of work later (spice loads, tea leaf, trips to the hills).

### Map and signs
M1. [x] A large map over the whole world, besides the small one in the corner, with place names.
M2. [x] Road signs at junctions showing which place lies left, right and ahead.

### The world grows
W1. [x] From the present area to all the places below, joined up, from open data only (never Google): heights from Copernicus DEM, roads, rivers and
    names from OpenStreetMap, land cover from ESA WorldCover, buildings from open footprints, street-level looks from Mapillary and Commons.
    Everything near the road is as finished as in Perinjamkutty.
    Parathode, Pullukandam, Panickankudy, Muniyara, Mullarikudy, Perinjamkutty, Kailasam, Karithodu, Mavady, Nedumkandam, Manjapetty,
    Manjappara, Pachady, Pathuvalavu, Kurishupara, Bethel, Melechinnar, Kattappana, Kallarmukku, Eettithoppu, Santhigram, Erattayar.
W2. [x] The world is loaded in pieces around the player; the owner's Intel UHD laptop must still run it.
W3. After that: the whole of Idukki district.

## The person (owner, 2026-12-27; in this order, each step needs the one before)

He finds the present body and movement robotic. Every step applies to every character: one Humanoid setup, so a move made once
plays on all; children, women, men and old people get their own proportions and their own walks, not a scaled adult.

P1. Realistic human body and movement. Done 2026-12-27: walk, jog, run, standing, hands, feet on uneven ground, turning to face the way
    he walks; waits for the owner's verdict. Left: captured starts, stops and turns (100STYLE has them), the body and face themselves.
    Sources for P2, P4 and P5: Universal Animation Library 1 and 2 by Quaternius (CC0: jumps, rolls, climbing, swimming, sword).
P2. [x] Jump, vault and climb over things, fall, land, roll out of a fall, hurt by big falls.
P3. [x] Bridge railings at hip height on both sides; going over one means falling into the river.
P4. [x] Water: splash, swim, dive, climb out on the bank.
P5. [x] Acrobatics a little beyond human: flips, rolls, long leaps, short wall runs. No flying, no super speed.
P6. [x] Urumi (made anew 2026-12-28 with real blade physics; not shown when put away): draw, swing, combos; 18+ gore including beheading. Missions come later on top of this.

Rule: children walk, run, play and talk, and can never be hit, cut or killed.

## Vehicle faults found by the owner (2026-12-27; right after P1)

V1. [x] Auto and jeep stick on steep roads. Both must climb every road on the map in first gear, from a standstill, loaded; top speed stays as
    it is. Test: drive the steepest road of the real data, not a made-up slope.
V2. [x] On a climb the gearbox hunts between first and second and is heard doing it. Hold first until second can really pull the hill;
    first gear under load is one steady, strong sound.
V3. [x] A vehicle on its side or roof: instead of "get in", an option to push it upright, with the person pushing and the vehicle rolling
    over onto its wheels. Any vehicle.

## Dress the Kerala way (owner, 2026-12-27; after P1)

Look up photographs of what people really wear, footwear included, before modelling. Styles only: no brand names or logos.

- Men above 30 to 40: mundu with shirt or T-shirt; at home often a mundu and no shirt. Younger men: pants or mundu, T-shirts.
- Women: nightie or maxi at home; churidar or saree outside.
- Schoolchildren (classes 1 to 4): uniform with trousers; at home trousers with shirt or T-shirt. Under 18: pants or three-quarters, T-shirts.
- Larger towns: more pants and shirts. Small towns like ours: more mundu.
- Feet: rubber slippers, strap sandals (school), some shoes, bare feet at home.
- Later: a dress shop where the player changes clothes.

## The look (owner, 2026-12-27): trippy, the Kerala way

"Everything is completely green" is wrong for a first look. The major theme of the game is Kerala's art forms.
Make one test view with pictures for him before changing the world.

- [x] Real colour: gulmohar, jacaranda, bougainvillea, crotons, mixed tea greens, laterite, painted houses, churches and temples, posters, buses.
- Test view drawn 2026-12-28 (`ArtView`, pictures `Builds/Previews/art_*.png`): waits for the owner's choice. Nothing of it is in the world.
- Art in the land: Theyyam, Kathakali, kalamezhuthu, mural and pookalam patterns, visible from above in tea rows and hills.
- A second state of the world (dawn, mist, festivals, missions) where colour deepens and patterns move.

## The new body and what the owner said on seeing the build of 6256b05 (2026-12-29, night; decision 0008)

In his order of importance: every movement of the character and his dress come first.

**Order set by the owner, 2026-12-31 03:41 IST (it replaces every earlier order): 1. finish the folding and letting down of the mundu, and push it; 2. the women's work is kept as it
is, locally; 3. N30, the new small map: "the map is the priority" (`docs/briefs/small-map.md`), and push; 4. N33, builds for Windows, Linux, macOS and Android side by side (`docs/briefs/four-platforms.md`, 03:55); 5. then the saree and the other women's clothes; 6. N13, the refactor.** He sleeps from 03:50: everything until then is decided by us.

(Replaced:) **Order of 2026-12-30 21:56 IST: 1. the characters, whole (men, then women piece by piece); 2. N30, the map made small; 3. N13, the complete refactor.** "The refactor comes only after the map has been made smaller." Not to be begun out of order.

- [ ] **N31 Folding the mundu and letting it down, as he does it (owner, 2026-12-30, 22:46 to 23:51; `docs/briefs/mundu-folding.md`).** Folding: one kick only, with the left
  heel; the right hand takes the right side as the edge comes up behind him. Letting down: no kick; the tuck is pulled out, both sides opened, and the cloth
  falls by its own weight. Part of the characters, before N30. If his rating of the folding stays under 95, that one clip goes to an animator.
- [ ] **N32 Kailis for the village, and men who fold them (owner, 2026-12-31 00:55, in Malayalam; part of the characters).** "That is what this animation is for."
  - **Cloth:** the men of the village wear kailis (lungis) without a kara, checked, striped and plain, not the mundu; the white mundu with its kara is the player's
    alone for now. Same cloth, same movement, other pictures: `Tools/blender/kaili.py`, eight so far.
  - **How they wear them:** some let down, some folded up.
  - **What they do:** now and then, at random, one stops on his way, folds it and walks on. Never folding and letting down over and over. Some who are folded up let it
    down when the player comes past, out of respect. Rule: `Rules/Dress/MunduHabit`.
  - **Later:** a cloth shop where kailis and mundus are bought and the player's own is changed.
  - Done when: seen in the village on at least six men in different cloths, one folding on the road, one letting down as the player passes; cost of the moving cloth measured.
- [ ] **N33 Four platforms side by side (owner, 2026-12-31 03:55):** `docs/briefs/four-platforms.md`. Done when all four jobs start together, build, and their tests pass.
- [ ] **N30 is built (2026-12-31; about 4 km radius, his change of 04:17; what is left stands in "Still open" of the brief). Newest wishes: `docs/briefs/small-map.md`: one small town, invented names, spring, waterfall, river with planar reflections, no teleport. Where it differs from the lines below, the brief wins.**
- [ ] **N30 A smaller map of our own (owner, 2026-12-30 21:56, in Malayalam; after the characters, before the refactor).** "The map is already too much right now." Missions will widen it again, little by little.
  - **Size and shape:** everything within about 10 km of the middle, 25 to 30 km round about at most (less is fine). Not a circle: seen on the map it has a shape of its own, unlike any other. It need not follow the real map of Idukki or of Kerala.
  - **Roads:** good roads and a highway stay. Most by-lanes (idavazhi) go; there are far too many now. A few may come back with the missions.
  - **Land:** big hills and mountains as now. A river, with one or two bridges. One dam, which may stand closer than the real one, and where its water runs down to must be there and make sense. A small backwater (kayal). A paddy field. One pepper garden (kodi). One cardamom estate (elam). The off-road track stays (he said it twice).
  - **Places:** three towns at most, in three different places, with the shops that matter, as he described before. Other places of Kerala may lie a little apart (the paddy, the backwater).
  - **Stays as it is:** every vehicle there is now (jeep, auto and the rest) with exactly the same driving physics; the village's people.
  - **Taken out for now:** police vehicles and police people.
  - Before it is built: a drawing of the new map (shape, towns, river from dam to backwater, roads) is shown to him.
  - Done when: he has seen and accepted the drawing; the world builds from the new data; every play test that names a place that is gone is changed, not loosened; size of the download and time of the build measured before and after.

**Order set by the owner, 2026-12-30 14:19 IST (replaced by the order above):** 1. Mixamo's swimming in the game and pushed, so that his testers get it (done the same afternoon, see N21 and N25). 2. Every character put right, hands and all (N9, B7, B9, with N1 to N5). 3. Then the complete refactor, all of N13, to the end: "that's the most important thing". His finds of 13:48 (N23 getting out in the river, N24 diving by where he looks) are done where the system they live in is moved, unless he asks for them sooner. **And his rule of 15:11: a look at a movement may take five to ten minutes, not 55** (`docs/CHARACTERS.md`, "Looking at a clip").

- [ ] N1 The player on the Rocketbox man in a boxer (`make_man.py`, `skin_tone.py`): Kerala brown, black hair, dark eyes; seen and scored against the library's own picture before the owner sees him.
- [ ] N2 The library's walk, jog, run and standing on him; then turns, starting and stopping, sitting down and standing up, more ways of standing.
- [ ] N3 Shirt: "was very bad". Made right on the new body: collar, sleeves, fall, cloth that reads as woven.
- [ ] N4 Mundu (owner, 2026-12-29 and 30, with six photographs he sent as reference for the cloth only; they are not kept): he walks with it let down. **Folded up (madakki kuthu):** tucked at the centre front, a little below the waist; the two lifted corners meet there in a crumple; the hem hangs in a curve, lower at the sides; it must read as the same cotton cloth doubled over, not as another garment. **The movement:** left leg lifted a little backwards so the cloth comes to the left hand, that side lifted, the right hand scoops the other side from behind, tucked at the centre. When he suddenly starts to run: this movement with a small hop, then he runs. Never a silent swap of meshes. **Let down:** the pleats (njori) are tucked in under the shirt on his right and do not push the shirt out.
- [x] N4a Shirt and mundu can be taken off: shirt off shows his body, mundu off the boxer and whole legs. The body stays whole under the clothes, in parts that are hidden while they are worn (`Chest`, `Boxer`, `Legs`). **Done 2026-12-30 as a rule first** (`Rules/Dress/Wearing`, `DressKeys`): on foot **H** takes the shirt off or puts it on, **J** the mundu (G still folds it); only standing or at a walk; a mundu put on again is let down. The keys are in the settings and can be changed. Not yet: a movement of the hands for taking clothes off (it changes at once), and what is worn is not yet kept in the saved game. **Looked at on film the same night and put right** (see-through waist with the shirt off, holes in the shirt, boxer through the tail: CHANGELOG, Fixed). Still to do, seen from under two metres: as the shirt's cloth moves, a nick of mundu a centimetre or two long can show at the hem beside the buttons, and there are small dark flecks at a cuff and the hem; and the film showed a dark crease on the mundu for a moment after it is put on again.
- [ ] N4b The body can do whatever a mission asks: crawl under a wire, climb a tree. Movements for these, on the new skeleton.
- [ ] N5 Jump, climb, swim, getting into the jeep and the auto: "very, very bad" on the old body; looked at one by one on the new one and replaced where they do not hold.
- [x] N6 Water (bug, his build): swimming and diving do not work; in the water he is stuck and can hardly move. **Cause found by putting him in the river by his house (2026-12-30):** swimming, diving and coming up all work there; but a side stream runs into the river at 1.2 to 1.7 m/s and he swam at 0.9 m/s, so against it he made no way and slid along at 0.3 m/s. **Fixed in the rule** (`Rules/Water/Swimming`): a strong swimmer's speeds (1.3 easy, 2.0 all out) and against a current he swims harder by himself; the same place is now passed. Not checked by eye: how the swimming movement looks on the new body (N5).
- [x] N7 Stars and police switched off for now (the code stays). **Done 2026-12-30:** one switch, `Rules/Features.Police` (false). The law is still built into the world, asleep; nobody reports him, nobody comes, no levels show. The play tests switch it on for themselves, so it stays tested.
- [ ] N8 The face and hair (MF): see the open point of decision 0008.
- [ ] N9 The woman's base body (`Sports_Female_01`) and the other people onto library bodies. **First part done 2026-12-30:** eight men of the village stand on the player's body with its hands and his clothes, each with his own height, girth, skin, grey, shirt or bare chest, mundu let down or folded, or a checked lungi (`PeopleFactory.LibraryMan`; `docs/CHARACTERS.md`, "Other people"). **Still to do, in this order:** (a) faces: all eight have one face, which waits for the owner's choice (N8); until then a moustache, other hair and small changes of the head's shape would tell them apart; (b) a body that is not an athlete's for the stout and the old (bare-chested they show a six-pack); (c) the old man's thorthu; (d) the police: trousers, belt, cap on this body; (e) the women: **done 2026-12-30 for six of them** (saree x2, set-mundu, churidar x2, nightie) on the library's woman with `make_people.py`'s tailoring (`make_man.py`, stage `person`; `docs/CHARACTERS.md`, "Other people"). Still to do for them: skin, age (grey hair, the old woman), build and face of their own; the stretched print on yokes and sleeves; the patch of skin at the short sleeves' ends; a woman's walk from the library's `Assets/Animations` if it has one; then their clothes as cloth in `garments.py` (B7), which is what will make a saree fall like a saree; (f) the children: a child's body from the library; (g) a code test for a man's girth and for "no two men who stand together look alike".
- [ ] N10 A weapon wheel (owner, 2026-12-29 23:37): a key (he suggests Q) opens a wheel from which the weapon is picked. Today only the urumi; a country gun with its cartridges is to come (he said a word heard as "Totakodal": ask him for the spelling before it is written anywhere). First study how the wheel is laid out and behaves in GTA 5, GTA 6 and other big games (slots by kind, time slowing while it is open, ammunition shown, stick or mouse to choose), then design ours.
- [ ] N11 A test that fails now and then (GitHub run 52585793589, same game as the run before it, which passed): `BirdsAreSeenInTheSkyAndHeardInTheTrees` found a kingfisher 4.14 m above the ground where it asks for 5. Cause: a party that crosses low climbs to its height over its first seconds (`BirdLife`, `party.Rise`: 6 m x 0.69 = 4.14), and the test asks every bird in the air for 5 m whether it has finished climbing or not. The test must ask a climbing bird for its height so far, and a bird at its height for the 5 m.
- [ ] N12 Slower since the build of 734c672 (Unity 6.7 and much else in one push): the world takes about 1200 s against 950, the play tests 1900 s against 1480, and the sunset, lamps and morning test 360 s against 155, in two runs in a row. Find which of the two it is, starting with that one test.
- [x] **N23 In a vehicle that has gone into the river he cannot get out until it lies on the bed (owner, played 2026-12-30, 13:48 IST).** **Done the same evening, rule first** (`Rules/Vehicles/Alighting`, four code tests; play test `OutOfAJeepTheRiverCarriesHeGetsAndSwims` runs on GitHub): in water he can swim in he gets out at any speed and swims beside the door. What was planned: Cause read in the code, not yet reproduced: `PlayerSession.CanGetOut` allows it only under 5 km/h, and a vehicle carried by the river or sinking moves faster than that. To do, rule first (`Rules/Vehicles`): in water he can always get out, at any speed, and comes out swimming beside the door; on land the 5 km/h stays. A play test that drives the jeep into the river by his house and gets out while it still floats.
- [x] **N24 Diving by where he looks (owner, 2026-12-30, 13:48 IST: "if I point my mouse downwards and try to swim, it should dive").** **Done the same evening in the rule** (`Swimming.Pull`, `LooksDownPast` 0.42, about 25 degrees; one code test): swimming forward and looking down more steeply than that he goes under and on where he looks; looking up under water brings him up, as before; the key stays. Not played by the owner yet: if 25 degrees is too much or too little with his mouse, it is that one number. What was planned: Today only the dive key (Left Ctrl, held) takes him under; the view does nothing. To do in the rule (`Rules/Water/Swimming`): swimming forward he goes where he looks, down past a small angle he dives, up he comes to the surface; the key stays. Tests in code for the angles, a play test in the river.
- [ ] **N25 The swimming movements are poor (owner, 2026-12-30, 13:48 IST; he suggests Mixamo).** With N5. First source to try: Mixamo's swims (breast stroke, crawl, treading water, a dive from standing) through N21, on our man by humanoid retargeting; kept out of the public repository as N21 says. **Done so far, 2026-12-30 15:25 IST:** Mixamo's three swims are in (decision 0010): breast stroke along the surface, a swim under water, treading water; which one he makes is the rule `Rules/Water/Strokes`; code tests, the water play test and a film passed. Seen in the film and still open: in the breast stroke one foot flicks up over his back; treading he leans further forward than a man does; the let-down mundu stretches between his legs as he kicks (B6a); the second half of "Swimming To Edge", a man arriving at the edge, is to be used where he reaches a bank; Mixamo has no crawl and no dive from standing. **Added 2026-12-30 16:30 IST (the owner, 15:26 and 15:28: "reaching the bank of the river and getting up", "diving into the water when we reach the river and try to jump"):** swimming into water where he can stand he brings his feet under him and rises (`SwimOut`, rule `Rules/Water/Landfall`); running and jumping where the water ahead is at least 1.8 m deep he dives, stretched out, following his flight, and the dive carries on under the water (`Dive`, rule `Rules/Water/HeadFirst`; over a jetty, a bridge or shallow water a jump stays a jump). Code tests and a film passed. Still open in the dive: his legs are apart as he flies (the clip's leap pose; a pose with the legs together would be better), and there is no dive from a stand.
- [ ] **N26 Carry the older faults into `docs/PROBLEMS.md` (owner, 2026-12-30 16:30 IST).** The record begins with the faults of 2026-12-30. Still to bring in, each with seen, cause, fix and guard: every "Fixed" entry of `CHANGELOG.md`, the project skill's "Checks that pictures and tests do not make for you" and "The world must obey physics", the build failures of 28 and 29 December, and the mundu and hand faults. Done a part at a time, with the system it belongs to; an entry is written only where the cause is known from the code or the commit, never guessed.
- [ ] **N27 Faster tests (owner, 2026-12-30 17:08: "these play tests are taking too much time ... is there any way to do the fast testing?").** Done the same hour: play tests are no longer run in the workspace, only written there (code tests and a picture are); a push no longer cancels the test round of the push before it. **To do:** (a) a small test stage (flat ground, one man, one vehicle, a tank of water) for the play tests that do not need the world, which today all load it: the largest gain expected; (b) the play round on GitHub split over three or four machines at once (public repository: no cost), about 30 minutes down to about 10; (c) Unity kept open between checks in the workspace instead of started each time (about a minute a check); (d) with every system N13 moves into rules, its play tests cut down to the one or two that need the engine. N12 (the round got slower with Unity 6.7) belongs here.
- [ ] **N22 Birds over deep water (found reading the code, 2026-12-30; not yet seen).** `BirdLife.Ground` gives the highest terrain under a bird; over a reservoir that is the bed, and every party's height is counted from it. Look at the birds over the Idukki reservoir and Anchuruli (`-idukki-shot`, long lens); if any is under the surface, let `Ground` count the water (`WaterMap.Find`, the lakes) and measure what that costs a frame.
- [ ] **N35 The whole code at the standard of a studio (owner, 2026-12-31, 20:16: "is it studio level"; 20:18: "I want this first").** Done: one form, no warnings, checks before every push
  (`docs/standards/CHECKS.md`). Open: `Tools/lint/known-too-long.txt` down to nothing (methods over 60 lines, files over 400), quick tests for the Python calculations.
- [x] **(Done 2027-01-01: `Tools/characters/new-person.sh`, `cast.json`; tried with a man of 1.85 m on another skeleton. Open: his own folding of the mundu by hand; the women's clothes on another woman.) N38 A new person is a small job (owner, 2026-12-31, 22:51: "if I just want to change the character ... it should not be a very large change"; "new characters should be able to wear that
  dress also"; "you can test it by swapping another character").** Comes straight after the splitting of N35. One folder and one settings file for each person (model, height, skin, clothes, movements);
  no tool names `Human_A`; one command takes in a model (FBX or GLB): scale, facing, bones matched to ours, measured, capsules for each body part; movements by the Humanoid skeleton; the clothes made
  again from the new body's measures, with the see-through test at the end; a guide in `docs/CHARACTERS.md` with what a model must be like. **Done when** another body of another height and build
  has been swapped in, dressed, and has passed the same checks as the present man. Known to stay handwork: the folding of the mundu by his fingers.
- [ ] **N39 Look real without costing more (owner, 2027-01-01, 00:07: "currently I feel it like cartoonish"; "without increasing the GPU"; "find an open source project that has already done this").**
  Comes after the tree speed-up for the phone, for that pays for it. For each point first a brief: what is on the internet about doing it cheaply in Unity's URP, which open projects
  made after 2020 have done it, what we take. Then measured before and after on every level; what costs too much on a level is not on that level. First look round: `docs/briefs/real-look.md`.
  - [ ] a. **Mirrors on all water.** There: a planar mirror on the river and the pool on the higher levels (`WaterMirror`). Missing: puddles on the road after rain, brooks and small
    ponds, the lower levels. One mirror at a time (the water nearest to him), few things drawn in it, or the screen's own picture mirrored; puddles only where the road is low.
  - [ ] b. **Materials (PBR).** All are URP's physically based ones already; 47 pictures for bumps and gloss. Missing: gloss and shade pictures on much of the houses, shops and
    goods, and wear and dirt that differ from house to house. Go through all, worst first.
  - [ ] c. **Hands and feet by IK.** There: both hands on the wheel, feet on the pedals and on the ground. Missing: one hand on the wheel and the other on the gear lever, the door or
    his lap; passengers who hold on to the bar and sway in bends; a hand on a rail or a wall.
  - [ ] d. **Light through skin and leaves** (subsurface scattering). None yet. The cheap way: a look-up picture for skin, light through the ears and through leaves against the sun.
  - [ ] e. **Light in the air** (volumetric lighting). None yet: mist is a colour. Shafts through trees, morning mist in the valley, headlamps in rain. At a quarter of the size.
  - [ ] f. **Blur of what moves** (per-object motion blur). None yet. Only for higher levels and with a switch in Settings; never on phones by default.
  - [x] g. Film colours (ACES): in the game since the first weeks (`SkyAndLighting`). Look at them again when d and e are in.
  - [ ] h. **Automatic never below 30 pictures a second.** There: it goes down when it falls under 40 for some seconds. Missing: when the lowest level is still under 30 it must draw
    fewer points still; "Measure this device" says plainly whether 30 is held on each level and what costs most.
- [ ] **N36 Every big system held against the best that is open to read (owner, 2026-12-31, 21:46: "did you take any reference ... released after 2024 or 2023?").** The roads were made without
  one. For each system: what recent work does (2023 or later, open source, talks, Unity's own samples), what we take, what we mend, in a brief. Order: far trees and phone speed, roads, water,
  traffic, climbing and movement. Code is taken only where its licence allows a sold game.
- [ ] **N37 A core for the next game (owner, 2026-12-31, 21:46: "we are planning to reuse this engine").** What any game can use (rules, movement, vehicles, water, saves, menus, touch) in packages of
  its own under `Game/Packages`, Idukki's map, people and story on top. Then: Burst where a measurement asks for it; a speed check on GitHub that fails when a change makes the game slower. No
  Rust in the game (reasons told to the owner the same evening): Burst does the same work without a build for every platform. Online missions later: a server in C# with the same `Idukki.Rules`.
- [ ] **N34b What the graphics chip of his phone does (his three files, 2027-01-01 01:01 to 01:15, version before the far forest).** Ultra at the river 232 ms a picture, trees 215 of them; at the junction
  166 and 132. Without trees the chip still needs some 46 ms on Ultra and 30 on High: next are shadows (7 to 16 ms), grass (7 to 16), the mirror (8), bloom (4 to 6). Compare with his next
  files, made on High at the same two places. **Read those first:** a phone lowers the chip's clock while it waits for the processor, and in these files it waited for the trees all the time (even Extra
  Low, a sixth of the points, is said to take the chip 25 ms). The chip's times are therefore too long by an unknown share. Done without waiting: shadows of the two lowest levels from a
  picture a quarter the size (`ShadowPoints`).
- [ ] **N34 The game runs well on phones (owner, 2026-12-31: "At least High should work" on an iQOO Neo7 Pro).** Done: trees in groups, levels
  for phones, Auto, simpler people and vehicles, one shadow shape a house, "Measure this device". Next, in the order his phone's own
  table says (near houses are one draw each further off since 2026-12-31): smooth leaf edges with the chip's samples;
  garbage a picture; what stands behind a hill or a wall not drawn. The table of what other games do: docs/briefs/phone-pictures.md.
- [ ] **N21 Mixamo animations (owner, 2026-12-30 13:11: "Mixamo has lot of free animations", with github.com/drhema/mixamo-mcp).** What stands: (1) Adobe allows them in a game, royalty-free, and forbids handing out the raw files; this repository is public, so **no Mixamo file is ever committed here** (the movement brief already says so). They need a private home that the GitHub build fetches from (a small private repository with a read key in the secrets, or his Drive), decided by the owner before any is used in a build. (2) The mixamo-mcp tool was read (MIT, talks only to mixamo.com and to its own PC) and is not used here: it needs the login token copied out of a signed-in browser, which the assistant does not handle. (3) Instead the owner signed in himself in the cloud browser (13:30); there the site works without WebGL as far as searching, picking an animation and its sliders (the 3D preview does not load). **Tried 13:54: a test download ("Treading Water") succeeded in the cloud browser and stayed on that browser's server; nothing there can hand a file to the workspace.** The workspace itself reaches mixamo.com, but only a signed-in session can export, and the assistant neither signs in nor carries a login token. So the files come through the owner: he downloads on his PC (FBX for Unity, With Skin, 30 fps, no keyframe reduction) and attaches them in the chat or puts them in a private Drive folder "Idukki Mixamo" (the `google-drive-youtube` skill reads it). Mixamo's swimming is three clips only: Swimming (under water), Swimming To Edge (breast stroke), Treading Water. Then: try walk, run, turn, sit on our man through Unity's humanoid retargeting, score against what he has now, show him both. **2026-12-30 14:16: it works with a session the owner exports himself** (he attached his browser's cookie file; only its Adobe and Mixamo lines are kept, outside the repository): `Tools/dev/mixamo_fetch.py` in an ordinary headless Chrome here. He asked for the files to be pushed to the public repository; they are pushed locked instead (decision 0010) and the build unlocks them with the secret `LICENSED_ASSETS_KEY`, which he has to save once. Next from Mixamo, with the characters: turns, starts and stops, sitting down and standing up, climbing, getting into a vehicle, each looked at beside our own before it is taken.
- [ ] **N20 Before release: turn the log down.** The owner (2026-12-30 12:59): "keep verbose logging for now, and later we will reduce the logging ... when we are pushing to production". `Rules/Diagnostics/LogDetail.Usual` is `Full`; for release make it `Normal` (no pulse, no screen report unless F8 or `-idukki-log full`), decide whether the file beside the game stays or moves to the data folder, and say in the game's privacy note what the log holds.
- [ ] **N19 On the owner's PC the HUD is "completely broken": text on the screen from the start, and worse after Esc (his report, 2026-12-30 10:44 IST, from a build of that morning).** Not seen here: the game built on Linux from the same code shows the HUD, the Esc menu and every settings page as they should be (`Tools/dev/shots.sh`, 24 pictures, no exception in its log). So it is something of the Windows build, his screen or his saved settings. Asked him for a picture of it at the start and after Esc, the run's number, and `%USERPROFILE%\AppData\LocalLow\Tony Sebastian\Idukki Open World\Player.log`. Until then nothing in the HUD is changed blind. **2026-12-30, 13:40 IST: the game now keeps a log that can answer this** (`docs/BUILD.md`, "The game's log"): ask him for the newest file in the `Logs` folder beside the `.exe` from the next build, with F8 pressed while the screen is wrong. Read first: `start:` (which build, which chip and driver), `screen:` and the two `saved:` lines (a window size or level kept from an older build; our checks start with `-screen-fullscreen 0`, so `DisplayMode.Apply` at full screen is the one path never run here), then the `ui:` report: a style sheet marked WITH ERRORS or with another number than in `Builds/Linux/Logs`, a panel that should be under `hidden:` and is drawn, a root that is not the size of the screen.
- [x] **N18 From the driver's seat one looks into his own shirt (found 2026-12-30 in the game's own pictures, `Builds/Shots/player_driver.png`; in every build since the new man).** The eye of the driver's view is a fixed point of each cabin, set for the old body; the new man's chest is there. To do: put the eye where his eyes are (measure head and eye bones seated, with the animator made to run: a first probe read them while it was not, and is not to be trusted), for jeep, auto and bus; look at `player_driver.png` and `player_auto_driver.png` again. `shots.sh` is to be run and looked at before a build is named to the owner: it was not, that morning. **Done so far (same day):** it is the jeep only (in the auto the view is right, with the same body); the jeep's eye is moved from 10 cm behind his seat to 4 cm ahead of it, as in the auto; the test's picture `look_drivers_seat.png` shows the road, the bonnet and the dashboard. Still to do before it is called fixed: `shots.sh` and a look at `player_driver.png`. **Done 2026-12-30, 13:15 IST:** the jeep's eye moved from 20 cm to 6 cm behind the seat point (`VehicleFactory`, as the auto's); confirmed in the built game (`Tools/dev/shots.sh`, `player_driver.png`: road, bonnet, wiper and mirror, no shirt), picture sent to the owner.
- [x] **N17 A kingfisher flew 4.1 m over the ground where the test asks 5 (GitHub run 52679023789, `BirdsAreSeenInTheSkyAndHeardInTheTrees`; everything else in that round passed: 371 code tests, 75 of 76 play tests, the off-road test of N15 among them).** Birds were not touched that day; the same test was put right once before (7a9daf7), so a bird's path over rising ground is still not kept clear by its own rule. To do: find where `BirdLife` sets the height of a low flier over the ground ahead of it, and keep it by the ground under the whole of the next stretch, not under the bird. **Cause found 2026-12-30, 13:50 IST, and it is the test, not the bird:** the kingfisher is the one kind made to fly under 5 m (`BirdFactory`: 2.5 to 6 m, "follows the water in a straight line"), so about two in three of them cruise below the 5 m the test asked of every bird, and the test fails whenever one is in the air as it looks; 4.14 m was a cruising height both times, not a climb cut short. The test now asks each bird for 5 m or the least its own kind flies at, whichever is lower (only the kingfisher's changes), still scaled by its climb. **Still to check by eye (new, N22):** `BirdLife.Ground` is the terrain, which under a reservoir is the bed: a low bird over deep water may be under the surface.
- [x] **N16 People of different heights are all sat with their feet on the floor, so the tall float over the bench and the short sink into it (found and measured 2026-12-30, 10:40 IST).** `PeopleWalkTheRoadsTalkAndSitOnTheBenches` asks that the nearest sitter's hips be 3 to 20 cm over the seat; here it gives 20.3 cm. Measured on the four nearest sitters: every one stands with his feet 39 cm under the seat whatever his size, and the sitting clip puts his hips at 0.572 of his size above his feet. The nearest is the tallest (size 1.04, and he talks, so his hips move between 20.0 and 20.4 cm): the underside of him is 2.8 cm above the seat. The others (sizes 0.90 to 0.94) have their hips at 12 to 15 cm and are sunk 2 to 5 cm into the seat. So the test is right to complain and its limits stay; it passed on GitHub the night before only because the figure sways across 20.0. Not caused by the morning's change to the walkers (checked by taking the change out: the same 20.3). **To do:** sit each person by his own size: the underside of the pelvis on the seat (hips about 0.168 of his size over it, so his feet belong 0.404 of his size under the seat), as a rule first; and since the tall then have their feet 3 cm in the floor and the short 3 cm above it, plant the feet with the engine's foot IK (IK pass on in the people's animator, a small component of its own on sitters: `Person` may not grow). Check with the pictures `look_on_the_bench*.png` and passengers in vehicles, who are sat another way. **Done the same morning:** rule `Rules/People/Sitting` (two code tests); `PeopleFactory` sits each by his size; `FootPlacement` keeps a sitter's hips on the seat while his feet go to the floor. Measured after: hips 17.0 to 17.4 cm over the seat for the tall one (17.5 asked), 15.2, 15.6 and 15.7 for the others (15.0, 15.8, 15.7 asked); the test passes with its limits as they were.
- [x] **N15 The off-road track held the jeep from a standing start at 355 m (found and put right 2026-12-30; GitHub run 52640663905 was red for it).** `NothingOnTheOffRoadTrackHoldsTheJeepForGood` puts the jeep down every 115 m, half a metre beside the line, and drives on with the forward key alone. Its fourth start is on a climb of 31% with the front wheels at the foot of a ledge (`OffRoadTrail`, kind `Ledges`: 27 cm every 5.2 m). With full health and full power it stood there in first gear at 0.1 km/h: a probe of that start alone was held 10 times of 10, always in the same place. Cause: first gear's low range (`VehicleSpec.Crawl`) came in only by the slope the whole vehicle stands on, and that slope did not call for it; that leaves the pull at the edge of enough, and whether a run got over most likely turned on the centimetres the jeep rolls back while it is put down (they follow the gear and the engine's speed it arrives with; this part was reasoned, not measured), so it passed on some runs and not on others. Not caused by the night's rules work (the vehicle's figures and damage rule were compared line by line with what they replaced; the same test passed on the same code here once). **Fix, as a rule first:** `Rules/Vehicles/LowRangeLever`: held with the pedal down and the wheels gripping, the driver takes low range himself. After it: 0 of 5 held, the whole test passes, and gears, steepest roads, ordinary driving and the auto's test pass as before. The test is unchanged. Left to judge by hand: how it feels at the wheel when the low range comes in against a kerb or a wall.
- [x] N14 Seen while writing a test (2026-12-30): put down on the road in front of the jeep he was reported as falling and then landing with no key pressed. **Looked into the same night: nothing wrong.** The place the test put him was a metre above the road (the jeep's own height above it), so he dropped a metre, landed, and then stood still for the ten seconds watched, on a slope of 2 degrees.
- [x] **(Done 2026-12-31, 18:40: the list of components that hold rules is empty; decision 0009 says what that means and what it does not.) N13 HIGHEST PRIORITY after the push of the new man (owner, 2026-12-30): the game's rules in plain code, cleanly apart from MonoBehaviour glue.** His reasons, in his words: "we are only in the beginning... make sure the code is cleanly separated from MonoBehaviour glue so that in future, if I want to migrate to Unreal Engine [or Godot], I should be able to do it very easily... even if an entire rewrite is required right now... the test cases also will become faster... this is going to be a major rule... very standardized, very efficient, readable as well, and extremely optimized: that is the major point."
  **Settled with the owner the same night (03:00), and this replaces "extremely optimized" above:** not optimised everywhere. "Like how the experienced people write, they write clear code. Make sure it's proper. Measure it right and test it properly, and then optimize it later." So: clear code first; every system tested; every system's cost measured and written down; heavy optimisation only where the measurement shows it is slow. Moving to another engine becomes easier by this, not easy, and that is accepted.
  Where it stands: 82 of the runtime's classes are MonoBehaviours and the largest (`PlayerWalker`, `Person`, `PlayerBody`, `VehicleController`, `Weather`, `BirdLife`) hold the rules themselves; so most behaviour can only be tested by playing (78 play tests, 32 minutes, against 122 code tests, 2 minutes).
  What is to be built:
  1. An assembly of its own for the rules (`Idukki.Rules`; the plan is decision 0009, and `Idukki.Core` already names the saved settings) that **cannot** see the engine (`noEngineReferences`), so the separation is enforced by the compiler and not by good intentions: movement on foot, swimming, vehicles' physics figures, weather and wind, what people do, what he wears, health and damage, the economy, save data. Its vectors are `System.Numerics`; it allocates nothing per frame.
  2. Thin components in the Unity assembly that read input and the scene, call the core, and apply the result. Nothing else in them.
  3. Every rule covered by code tests that run in milliseconds; play tests kept only for what truly needs the engine (rendering, physics contacts, animation).
  4. One plan first, written down as a decision record with the order of systems and what "done" means for each, then system by system, each with its tests green before the next. Order to start: swimming and wading (the water bug N6 is fixed in the same step), what he wears (N4a), then `PlayerWalker`, vehicles, people, weather.
  5. Code that reads: one statement to a line, names that say what a thing is, no file that does five things. Much of today's code is packed many statements to a line; it is unpacked as each system moves.
  6. Speed measured, not assumed: each moved system keeps or betters its frame cost, with the number written down.
  **Done 2026-12-30, morning:** `Home` (`Doorstep`, `HomeWords`, `Notice`, `Darkness`, `Yard`; `HomeLife` asks them, 51 decisions down to 35; its five play tests green) and, as a new rule, `Vehicles/LowRangeLever` (N15); then the weather (`World/WeatherCourse`, `Lightning`, `RainFall`, `Overcast`; `Weather` 89 down to 71; its play tests green). 40 components, 3,045 decisions, 285 code tests. What is left in `Weather` is the roof over the listener, the light and the drawing of the rain: the engine's. Then the light of each hour (`World/HourLight`; `Daylight` 38 down to 28; the approved pictures still match), a vehicle's lamps (`Vehicles/Lamps`; `Headlamps` 39 down to 26), the evening's lamps (`World/EveningLamps`; `NightLights` 47 down to 44) and the walkers on the roads (`People/RoadWalkers`; `Passersby` 57 down to 46): 40 components, 3,008 decisions, 305 code tests.
  **Done so far (2026-12-30, night):** decision 0009 written; the rule in every instruction file and enforced by `ArchitectureTests`; assembly `Idukki.Rules` (`Game/Assets/_Project/Scripts/Rules`). Rules moved, each with code tests and its play tests green: `Water` (wading, lungs, swimming; N6 fixed there), `Dress` (what he wears), `Body` (health), `Vehicles` (`VehicleSpec`, `Condition` of a vehicle), `Work` (fares and loads, the course of a ride and of a delivery), `OnFoot` (pace, jump, fall, landing, climbing, acrobatics), `World` (clock of the day, sun and moon, festival calendar, drum beats), `Features` (the police switch, N7). Components that are glue now: `Mundu`, `PlayerHealth`, `Festival`. Shrunk but still holding the order of things: `PlayerWalker`, `VehicleDamage`, `Daylight`, `FareWork`, `GoodsWork`. **Next, in this order:** (1) `PlayerWalker`'s order of things as one rule stepped before and after the engine moves him; (2) the home: sleeping, buying a house, shops (`HomeLife`); (3) what `VehicleController` decides (gears, clutch, stall); (4) `Person`, `Passersby`, `Fighter`, `TrafficDriver`; (5) `Weather` and the light of each hour; (6) birds, fish, crocodile, urumi. Measured by what components decide (see decision 0009): 41 components and 3,186 decisions at the start, 40 and 3,079 after the first night.
  **How others do it (read 2026-12-30; the owner asked for the research before the plan is written):**
  - Unity's own guidance: take all logic that does not use the Unity API out of the component into a separate, decoupled class and let the component refer to it (the "humble object" pattern); plain C# classes break code into small parts better than Unity's objects do and can be shared with .NET code outside Unity. https://unity.com/blog/technology/unit-testing-part-2-unit-testing-monobehaviours , https://unity.com/how-to/how-architect-code-your-project-scales
  - The boundary is enforced with an assembly definition whose `noEngineReferences` is true: no reference to UnityEngine or UnityEditor is added to that assembly. https://docs.unity3d.com/Manual/assembly-definition-file-format.html
  - A studio that did exactly this (gameplay as its own library with no reference to Unity): tests became simpler and coverage higher, ownership clearer, threading easier, and on one large project speed of work rose after a painful split. Its costs: data kept twice (transforms copied into gameplay structures, with memory and conversion time), engine features such as triggers and coroutines not reachable from gameplay and so written again, and an interface for every engine call was too heavy to keep up. Plan the split early. https://gamedeveloper.com/programming/separation-of-gameplay
  - How the two sides talk (a write-up with a Tetris proof in two hosts): the engine **polls** the simulation's state each frame and shows it, which is quick and changes nothing; the simulation asks the host only for a few services (input, logging). Costs: state held twice, slower iteration, some engine tooling lost. https://bootrako.github.io/decouple-game-from-engine/
  - Moving engines does happen: Slay the Spire 2 left Unity for Godot after more than two years of work on it. https://www.pcgamer.com/games/card-games/slay-the-spire-2-ditched-unity-for-open-source-engine-godot-after-2-years-of-development ; a developer whose maps and logic lived outside the engine's scenes, behind his own thin layer, ported a game to Godot in a weekend. https://www.gamedeveloper.com/programming/from-unity-to-godot-in-a-weekend
  **What follows for us (to go into the plan):**
  a. `Idukki.Core` with `noEngineReferences`; the Unity side references it, never the other way.
  b. The core is stepped with a time step and plain inputs (keys held, ground height, water depth and current, obstacles as numbers) and holds the state; the Unity side polls that state and applies it to transforms, animator and sound. No interface per engine call: only the few queries the core cannot do without (ground and obstacles), handed in as data each step or through two or three small interfaces.
  c. State is not kept twice where it need not be: the core owns what is a rule (where he is, what he is doing, what he wears, health, money, time of day); the engine owns what is its strength (physics contacts, animation, cloth, rendering) and gives the core numbers.
  d. Triggers and coroutines are not used for rules; the core has its own timers and its own "is inside this region" tests.
  e. Each system moved gets code tests first (the play tests of today say what it must do), then the move, then the play tests cut down to what needs the engine.
  f. Honest limits, to be said again in the plan: this helps a move to another engine but does not make it easy (to Godot the core carries over as C#; to Unreal it is rewritten in C++), and it costs some duplicated state and some lost editor convenience.

## The people's body (owner, 2026-12-29; decision 0007)

- [ ] B1 The man rebuilt on the same generator: skin with photographed detail and relief, head on its own sheet, real proportions, hands at rest, natural standing pose. Shown only when it beats the Rocketbox man in the same picture.
- [x] B2 Shirt and mundu made as cloth; the mundu folded up (madakki kuthu) by default, over the shirt; chappals.
- [x] B3 A key (G) to let the mundu down and fold it up again; let down it is under the shirt.
- [x] B6 Clothes that move (owner, 2026-12-29: "not rigid"): shirt tail, sleeve ends and the hanging mundu are Unity Cloth on the player, pushed by the game's wind; waist, collar and shoulders held.
- [ ] B6a Cloth, further: seen on a real PC by the owner (how free it should be); the other people (cost first); the mundu on steps and in a long stride, where skinned cloth stretches like a tent.
- [x] **(Done 2026-12-31, 14:10: all six in the game, no innerwear in any of 1,584 test pictures; the owner has still to judge them.) B7 The women's clothes made real (owner, 2026-12-30 17:41 IST; `docs/briefs/womens-dress.md`): NOW, before the refactor.** Saree as one single long cloth over blouse and pavada, draped as it is worn (tuck at the right, once round, five to seven pleats at the navel, round the back, under the right arm, over the left shoulder, pallu down the back); set-mundu as its two cloths; churidar as kameez with open side seams, gathered legs and dupatta; nightie. All as cloth in `garments.py`, like the mundu. **Saree done 2026-12-30 evening as one cloth laid as it is worn** (`womens_wear.py`, on `Woman_Saree` and `Woman_Stout`). The set-mundu follows as its two cloths (`Woman_SetMundu`). **Next:** let them fall with the cloth solver for real folds; the blouse cut as a blouse (neck, hem, sleeve ends); the churidar (kameez with open side seams, gathered legs, dupatta); the nightie. The men's side of B7 (mundu let down on passers-by) is done with N9's first part. **All six done 2026-12-31 morning:** sarees, set-mundu, churidar with kameez and dupatta, nightie, each cut from a form drawn tight over what is under it (`saree.py`, `gown.py`; the cloth solver was tried and dropped, P-0048). **Left:** the layers test in Unity in every movement she makes there, and the owner's eye.
- [ ] **N29 Twist joints (owner, 2026-12-30 19:19, the rigging post: "not every deformation problem is a skinning problem").** Our skeleton has none: a forearm or thigh that turns along its length turns at one joint only, and the wrist or the top of the leg pinches; tight clothes are dragged with it. Twist joints on forearm, upper arm and thigh, the turn shared along the limb, skin and tight garments weighted to them; a rule that works the twist out and glue that applies it. After the women's three pieces; part of "every character put right, hands and all".
- [ ] **N28b Cloth is drawn on both sides, and every hem has an inner face (found 2026-12-30 while answering the owner's question on draw order).** `MaterialLibrary.Character` draws cloth on one side: from inside (under a skirt or mundu, into a sleeve, under water) the near wall is not drawn and one looks through. Part of the see-through work.
- [ ] **N28 Skin seen through clothes, on everybody (owner, 2026-12-30 18:09: "skin can be seen through the dress in some places; with the mundu and shirt too").** A check that puts each person through standing, walking, running and sitting and counts skin that comes outside cloth; each place fixed (skin under cloth removed where it can never be seen, cloth let out where it must stay); the check kept as a test. The man's shirt and mundu first, then the women.
- [ ] **N9 (a) Faces changed a little from one character to the next (owner agreed, 2026-12-30 17:41 IST):** the shape of jaw, nose, cheeks and brow, with hair, moustache and age, for the eight men and six women.
- [ ] B8 The folded mundu: the tuck itself at the waist, and the front where the two lifted corners meet.
- [x] B10 The 31 action clips (jump, climb, swim, fight, sit, talk ...) made again on the new skeleton with the new hands (`make_action_clips.py`). Sweep is still the old capture (its file is not in the workspace).
- [ ] B9 Hands seen close up in the game (the first-person scene shows none), fingers judged in the walk; steps; getting into the jeep and auto; face and hair (MF).
- [ ] B4 Rocketbox animations (MIT) read in as a motion source: turns, sitting down, standing up, talking with the hands, waiting.
- [ ] B5 Rocketbox animals (MIT) for item 10d: cow, bull, goat, dog, hen, rooster, duck.
