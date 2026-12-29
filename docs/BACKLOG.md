# Backlog

The next tasks, in order and each with a check that says when it is done, are in `docs/HANDOVER.md`.

What the owner has asked for and is not built yet, in the order it will be done. Move an item to `CHANGELOG.md` when it ships.

1. Tune graphics levels on the owner's laptop (Intel UHD, 1920 x 1080) from the level and frame rate he reports.
2. Mouse camera: built (see changelog), not yet tried on a real PC. Tune sensitivity and settle time from the owner's feedback.
3. Driver's seat: the steering wheel, the driver's body, closed hands on the rim and a working speedometer are built.
   Still to do: numbers on the dials, fuel and temperature gauges, a hand that turns to lie along the rim (the wrist keeps
   the animation's angle), the thumb, mirrors that reflect, the driver's head looking where the camera looks.
4. The player's body is built (`docs/CHARACTERS.md`): walking, running, third person on foot, seated at the wheel.
   Still to do: Kerala clothes modelled in Blender (mundu, lungi, sari, churidar; the CC0 pack has none), more faces and
   builds so that no two people look alike, blinking and expressions, doors that open with a getting-in and getting-out
   movement, the body seen in first person on foot, and then other people in the world (item 11).
4a. Settings menu is built (see changelog). Still to do: gamepad button remapping, a resolution list, Malayalam text.
5. HUD is built (minimap, health, place, speed, gear, revs). Still to do: place names on the map, a full-screen map,
   a waypoint, vehicle damage shown separately from the player's health.
6. Tests: code, world rules, picture check and play tests are built and gate the GitHub build. Add a play test with
   every new thing the player can do.
7a. Jeep speed: built from the Mahindra Major's published figures (`docs/VEHICLES.md`). To confirm with the owner: that
   the Major is the jeep he means, and how it feels. Low range, fifth-gear ratio and a measured 0-60 time are unknowns.
7. Driving physics and sound, researched: suspension, tyres, gears, engine braking, weight transfer, engine and tyre audio.
8. Auto rickshaws are built (see changelog): drivable, one near the start, stands of three at the four busiest junctions.
   Still to do: its own horn and a sound checked by ear, the hand gear change, passengers and fares, drivers waiting at
   the stands, a stand at every named town once the towns are built, the colour scheme confirmed by the owner, dents and dirt.
9. Town junctions that differ from place to place: tea shop, stationery shop, barber, bakery, signboards. Places named by
   the owner (decision 0003): Perinjamkutty, Bethel, Melechinnar, Manjappara, Panickankudy, Mullarikudy, Parathodu,
   Murickassery. Sources: the owner's photos, Mapillary, Wikimedia Commons. Google imagery is never downloaded or copied.
10. Review of existing code against the external skills: done on 2026-12-27, four changes made, the rest recorded with
   reasons in `docs/decisions/0005-review-against-external-skills.md`. Repeat when a skill repository changes a lot.
10b. Roads, what is built: bridges and culverts, cut and fill slopes beside roads, paint on the main road, junctions
   built as one surface (54 surfaces for 59 of 69 junctions; the 10 beside a bridge or culvert keep a round patch that
   follows its own roads), no step where a bridge approach meets the next road.
   Roads, still wrong: (1) steps of more than 15 cm where road surfaces overlap: none where the game starts (it was 5), 31 of 2,211 sampled points in
   Kattappana (worst 0.69 m), 8 of 529 in Nedumkandam (worst 0.70 m), 1 in Thankamani; most are side roads that leave a junction steeply beside a
   wider road, and round patches of junctions beside a culvert. The cure for the second is to build those junctions as surfaces too, stopping at the deck. The step test prints every such place
   in the edit-test log (`IDUKKI_ROAD_STEPS`). Its limit is 8; lower it as these are cured.
   Cured on 2026-12-27: a side road that ends on another now stays level until it is off that road's tarmac
   (`RoadNetwork.LevelEndsOnTheRoadTheyJoin`); before, the road at east 1763, north 98 stood 0.24 to 0.43 m proud of the
   main road it leaves, because it was already climbing to its culvert from the main road's centre line.
   Tried on the way and measured: one fan through the cut road ends only (59 built, 21 of 209 points stepped, holes
   suspected); a fan to the far side of every arm (59 built, 42 of 813 stepped, 3 centre-line points unpaved where two
   junctions 6 m apart each left the link between them to the other); joining junctions closer than 16 m into one
   surface (no holes, 39 of 738); round patches and the hub's edge following their own roads (10 of about 730).
   Also still wrong at junctions: where the ground falls away beside a junction, the face under its edge is a flat
   sheet with a stone texture, not a built wall with a coping and weep holes. A junction's tarmac runs a few metres up
   an earth track that joins it, with a straight edge. Where one road's strip lies exactly on another's (a side road
   on the main road's tarmac) the two surfaces are at one height and may shimmer against each other at a distance.
   (2) Hairpin legs overlap in plan (walls on the hill side are built since 2026-12-29: `Roadside`). (3) The river is drawn too wide under its bridge. (4) No
   expansion joints or railings detail on bridges. (5) A heap of earth remains beside the shop at the main
   junction (inside its building pad).
10c. Jeep sound: recorded loops mixed by engine speed (the generated engine was marked 1 out of 100 by the owner, the birds 0).
   He judged the gear-change method "okay". Auto (real Bajaj recordings), birds, breeze and crickets are done the same
   day and wait for his verdict. Next: rain, river, and a credits screen naming the CC BY recordists. Later: crash sounds, tyre noise by surface.
10d. Birds are built (see changelog): 26 kinds heard, 6 kinds seen flying. Still to do: the owner's ears on every call
   (`Builds/Previews/bird_calls.wav`; the recipes are from written descriptions and some will be wrong), real recordings
   under a free licence as the better end state (xeno-canto cannot be reached from the cloud workspace), calls by place
   (water birds by the river, forest birds in forest) and by time of day once there is one, perched birds, birds that take
   off when the player comes near, more kinds seen (swifts, bee-eaters, a kingfisher over the river).
   Animals (cow, goat, dog, hens, then forest animals): not started, on purpose. A four-legged animal built from simple
   shapes with a hand-made walk looks like a toy, which is the cartoon look the owner has ruled out, and the free realistic
   sources reachable from the cloud workspace are stylised low-poly sets. It needs one of: models from the owner's friends
   who model, a CC0 or bought realistic set the owner picks, or a session spent sculpting and rigging one animal properly
   in Blender and judging it by eye. Decision for the owner.
10e. People are built (see changelog). Still to do, in order of how much it shows: other faces, builds and ages, and
   women and children (everyone is the one man in a different shirt); Kerala clothes (mundu, lungi, sari, churidar);
   Malayalam script in subtitles (needs a font and text shaping that draws conjuncts correctly; until then it is written
   in Latin letters) and the owner's correction of every line in `People/Lines`; voices; people who do things (drink tea,
   sweep, wait for a bus, ride as passengers); a lighter model for people far away (each is 30,000 triangles and they are
   simply switched off beyond 110 m); stepping out of the way of a vehicle.
11. Later: traffic and pedestrians, missions, festivals, weather, online play (see `ROADMAP.md`).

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
