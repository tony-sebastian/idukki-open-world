# Changelog

All notable changes are recorded here. Format: [Keep a Changelog](https://keepachangelog.com/en/1.1.0/).
Versions follow [Semantic Versioning](https://semver.org/); before 1.0 the minor number is the milestone.

## [Unreleased]

### Changed (2027-01-02, after the owner's ride of 12:25)
- **A dive, always** (N63 a): standing or running, when the water begins within about a metre and a half before him and is deep enough further out; he leaps as far as it takes. In shallow water a jump stays a jump.
- **Out of the water without a break** (N63 b): the shallower it gets, the more he comes upright; he treads water, his feet find the ground, and when they bear him he walks. Going in it is the same the other way round.
- **Auto eases** from one level of graphics to another over six seconds (N63 c), and one picture that hung no longer counts as a slow device (P-0149). A level he chose himself stays.
- **The saved game comes through every update** (N65, 1): steps from each form to the next, what an older game does not know is kept, a newer file is left alone, a broken one gives way to the one before. Fines and what is bought at a counter are saved at
  once. `docs/SAVES.md`.
- **The rules of the game are tested without Unity** (N65, 4a): `dotnet test Tools/quick`, 660 tests in 5 seconds, in every check before a push.
- **Nothing in the code is too long any more** (N65, 3): the play tests read as steps with names, the Three.js buses and the motorcycle as parts; the same tests, the same models to the byte.
- **A test round is shared by four machines** (N65, 4b): one the code tests, three the play tests, each with the same work. The log names the files for which a world is built anew.
- **The parts of the game stand on one another** (N65, 6): none uses what lies above it any more (88 places did). Traffic, police, passers-by and festivals are `Life`; what the lower parts may know of the player, the picture and the weather is in
  `Him`, `Drawn`, `Outside`. A test holds the order. Nothing in the game is meant to be different.
- **The plan of the world stands apart from its building** (N65, 5; decision 0012): about 10,000 lines that decide where roads, water, ground, houses, plants, shops and signs go are an assembly of their own, `Idukki.Planning`, which builds nothing and is tested in
  seconds without starting Unity. A small world that exists nowhere is planned in a test from beginning to end.
  The world itself comes out the same.
- **The core for the next game is a package of its own** (N65, 8; decision 0013): driving, walking, swimming, weather, people, cameras, levels of graphics, touch, two thirds of the code, in `Packages/com.tonysebastian.openworld`, which cannot
  name this game. Settings and saved games are kept as they were.
- **Who is hooted at makes room** (P-0152): somebody who stood in the road before a waiting vehicle stayed there for minutes.
- A build on GitHub no longer builds the world again for another platform (P-0153).
- Quick tests for what the map importer, the sound cutter and the version check work out (N65, 7).
- Shell scripts and Three.js models are checked before every push too (N65, 2). Found on the way: with `pipefail`, `... | grep -q` could fail on what it had found (licence, iPhone build); mended.
- **Every push is searched for secrets** (N65, 0), by the hook and by a job of its own on GitHub; scripts that fetch with the owner's logins are out of the repository.
- **Cardamom as it stands on the hills** (N63 e): 42 canes from one foot, leaning outwards, long leaves left and right, and at the foot the long runners with the pods. Every leaf by itself to about 7 m (6,944 triangles), 1,084 to 11 m, 62
  beyond. In the estates the clumps stand 2.4 to 2.7 m apart. Its picture is painted by `make_cardamom_sheet.py`.
- **Pepper on some of the palms** (N63 d): one coconut palm in three and three arecanut palms in eight, below 950 m.
- **The pepper vine of his own place** (N60, from his photographs): old jointed stems up the trunk, side branches, hanging leaves, spikes of green berries. Any tree can carry it (`pepper=` metres in `make_trees.py`);
  the jackfruit, the silver oak and the murikku do. A tree with a vine has a fourth, finest shape within about 12 m, with every leaf by itself up to 3.4 m; farther off bunches on a few cards. No new material.
- **Drivers see him** (N56): along their road and round its bend. Before somebody on foot they stop, hoot, and wait; they do not drive off while he stands at the door; then they back off at a walk and go past slowly when the
  other side is free. One in six loses patience after 20 to 40 seconds and shoves the **vehicle** in his way, at a walk; never a person, never a vehicle somebody stands beside, never a bus, and no bus does it.
- **A vehicle that strikes him on foot** throws him along its way and hurts him by its speed (30 km/h about a quarter of his health, 50 about six tenths); at a walk it only pushes him.
- **With the pedal up it rolls on** (P-0145): after the hand brake a wheel stayed locked and the vehicle slid to a stop.
- A step on a long tar road sounds like tar again (P-0146).
- **The start** (N51 a): the game's name stands alone on the screen and nothing is heard. Behind it the world comes, the eye goes once round his yard so that everything has been drawn before it is seen, and
  Auto finds the level of graphics, quickly and with what stands outside, not in his room. Then picture and sound come together. Never longer than 40 seconds after the world is there (`StartUp`).
- **The name** (N51 b): a working title, "Monsoon Road", in one place (`GameName`). Nothing the player reads says Idukki. Saved games of a computer come along; its settings begin anew.
- **His door opens though he stands behind it**, and he stays where he is (N51 c, P-0142).
- **What one feels of a vehicle is what one sees of it** (N51 d, P-0144): close shells round the bodywork of jeep, auto and buses in place of two boxes; the motorcycle reaches as far as its wheels do, its bar is
  round at the ends. Metal slides along metal with little grip, and throws a few sparks. Weight and turning as before, so they drive as before.
- **Gears as a driver changes them** (N51 e, `Gearbox`): early when driven gently, late with the foot down, a lower one when it is put down, straight to the right one after braking, kept downhill so that the
  engine holds back. The pull goes and comes back softly, the revs fall into the next gear; each vehicle takes its own time (motorcycle 0.30 s, auto 0.35, jeep 0.45, Minnal 0.60, bus 0.75).
- **Roads, shoulders, paint and rivers are drawn in pieces of 130 m**, and no forest straight behind him (P-0141).
- **Out of a vehicle at any moment** (P-0140): flying, going (the key held for a third of a second), sinking, on the bed of the river. He takes its speed with him, tumbles on the road and is hurt by the
  speed; in the water he comes out as deep as it lies. Sitting under water his breath goes. What he leaps off rolls on; a motorcycle falls over.
- **The water no longer flickers** while the view from above is open (P-0136).
- **A vehicle in deep water goes down at once** (P-0139), a motorcycle quickest, a bus slowest.
- **He swims with both legs alike and his head out of the water** (P-0137).
- **Vehicles bear about twice as much.** Smoke comes near the end; then the first, second or third blow sets it on fire, by its force and by chance, the third in any case.
- **Fewer people on the roads:** four in a village, one outside.
- **The Super Fast by day, the Minnal by night** (P-0138), one at a time.
- **Everything is a little quicker:** the Minnal pulls hardest (about 70 km/h in traffic), the Super Fast 60, jeeps 45 to 53, autos 33 to 38. Each vehicle's papers say how much livelier it is than
  the real one (`VehicleSpec.Livelier`); gears and top speeds stay the real ones but for the Minnal's final drive.

### Changed (2026-12-31, after the owner's first game on his phone)
- **A fifth build: iPhone** (the owner, 01:21: "iPhone, okay"). Unity makes the Xcode project, a Mac on GitHub builds the app from it, unsigned: that proves it compiles. To play it on an iPhone
  it has to be signed with an Apple ID first (`docs/BUILD.md`).
- **The controls on a phone are made anew** (the owner, 01:24: "a complete redesign ... very easy to play"): signs instead of words in circles, the hit button under the right thumb and the
  others in a bow round it, upright pedals, speed at the foot of the picture. What can be done here ("Get in", "Talk", "Take passengers", "Sleep") is one green button that comes and goes, and what
  a house offers has a button for the first time. Each button says its word until it has been used three times. The small map is tapped for the large one. No name of a key anywhere.
- **Leaves of their real size** (P-0085): the sprays of every tree and shrub are drawn anew, with branching twigs, tufts in light and shade and air between them; waxed leaves shine in the sun. The sky
  is the paler blue of damp hill air.
- **Birds fly up when he comes near one of them** (P-0089), wherever the camera is.
- **The school children are dressed properly** (P-0088): his shirt hangs over his trousers with a level hem, her skirt goes round her shirt.
- **Clothes look worn** (N39 b): soft creases and threads on the clothes of women, children and police, and on the bed at home, as large on every garment as they really are. One picture look-up.
- **The waiting shed, the seat round the tree and the well have stood in the rain** (N39 b, shader `Idukki/Stands`): plaster, pale paint, streaks, earth at the foot, where there were flat colours; and the board over the shed says what it is, in Malayalam and English.
- **A quarter fewer triangles on phones** (P-0091): the men of the village get simpler shapes further off, as women and children did. High at the start: 1,669,000 to 1,259,000.
- **The game opens at another part of the day every time**, nights too, and now and then in rain; a day lasts 75 minutes, 50 of them light (`Opening`, `DayClock`). Rain is likelier and lasts from a minute and a
  half to twelve. `-idukki-hour` opens at a fixed hour.
- **He begins in his room and opens the door himself**, from inside and from outside; nobody walks him out. The camera no longer looks through walls and roof (P-0108).
- **Extreme, a level above Ultra** for strong cards (RTX 4080 and up); Auto may now go to Ultra or Extreme where the card has the memory and the speed.
- The schoolboy's shirt has a whole hem (P-0111).
- **Two state buses, the Minnal and the Super Fast, in place of the private bus** (N43): made by the owner in Three.js, with their names (decision 0011), folding doors, steps, pedals, gear lever,
  rails to hold on to, lamps under the roof in the evening. Mud now lies on painted pictures too.
- **A motorcycle stands in his yard** (N46): the black 350 of 2010 to 2015, written in Three.js, without the maker's name. It rides, leans into bends and rests on its stand.
- **The view from above** (N45a): Settings, Graphics, "View from above while playing". A window that floats over the game, is slid, pulled larger, filled and closed, on a phone and on a computer (there Alt frees the pointer). In colour what
  is drawn in his view, grey what is not drawn, red what is drawn though he does not look there; a dot for each near tree, its colour its shape. While it is open the ride is recorded, and every second says which way he looked, the trees by
  shape, how many changed it (and how many at once), and how much is drawn outside his view.
- The motorcycle parks on its side stand, which really bears it, and falls without it; it has the weight of a real one against turning; and is kept clean.
- Trees go over to their far picture one by one and softly, no longer in blocks of 128 metres (P-0121).
- On the motorcycle his hands hold the grips: he sits further forward, bows to the bar, and his knees are beside the tank (P-0123).
- With his mundu let down he folds it up before he gets on a motorcycle, and wears it folded when he gets off (the owner: "first he folds it, and then he sits").
- **His mundu rides up on the motorcycle** (N46 e): tank and seat push it up over his thighs and it lies across the tank, worked out by cloth physics with body and machine as solids.
- **What lies under his clothes is drawn only where it can be seen** (the owner: "conditional drawing"): on a seat no boxer and no skin under shirt or mundu; looked at from below, and while he swims, climbs or rolls, legs and boxer
  are whole (P-0124). Cloth nobody sees is not worked out.
- **Current for the villages (N44)**: concrete posts of the electricity board along the roads, three wires of 11,000 volts on top and five below, transformers behind their fence, and a wire to shops and houses. The street lamps hang on the posts.
- No dark patch in the sky by day any more (P-0135).
- **His shirt is as it was again**: there from the first picture on, its collar closed, nothing through it as he walks; and nothing comes through mundu or shirt while he folds (P-0134).
- Models of the electricity board's posts and a village transformer, made in Three.js; not yet in the world (N44).
- When Auto changes the level the picture no longer stands still because of the shadows: all levels have two steps of them (P-0132).
- The far forest is drawn by cells of 128 metres in place of stretches of 512: what lies beside his view or behind a hill is left out (N45 b, c). The view from above shows far less red.
- The trees near him are drawn all of a kind in one go, not cell by cell: 35 to 60 % fewer draws for them, and the same picture (N48 a).
- Getting off hurt he walks as always: the player no longer limps (P-0127). When a motorcycle goes down he comes off it, rolls clear and stands up.
- In every vehicle his arms keep their bend while he drives (P-0126).
- His shirt and his hands are right from the first picture after he was out of sight (P-0125).
- **`docs/TWO_WHEELERS.md`:** how the next motorcycle, scooter or bicycle is made, with the numbers, the order, the checks and every mistake of the first.
- The credits name the team: Tony Sebastian, Game Developer; Caleb Thomas, 3D Modeler and Animator.
- **New models are written in Three.js first** (rule 16, skill `threejs-models`, decision 0011).
- **Settings has the time of day:** eight buttons, three hours apart. The night is lighter: moon and sky give about twice the light (P-0117).
- **Lamps hang in the shops:** old bulbs, CFLs, tube lights and LEDs, each with the colour of its light; more old bulbs in villages, more LEDs in towns. The petty shop has an old bulb.
- The two lamps of the vehicle he drives each throw their own light (P-0116).
- A level he chose himself keeps its pace too: fewer points for a moment rather than every second picture lost (P-0115).
- On screens finer than full HD each level of a computer draws a set number of lines at most (P-0113): made for laptops with very fine screens.
- **Extra Low on computers is much lighter** (P-0112), for laptops without a graphics card. The other levels are as they were.
- **Record while I play** (Settings > Graphics): started and stopped by the player, it writes down a whole ride, second by second, with every event, the worst moments and what each part of the picture
  costs. "Measure this device" no longer tries Extreme on a phone.
- Auto says which level it has found; the frame rate and the level stand in the corner (can be switched off); a device that cannot hold the lowest level is told so once.
- Grass dissolves in at full size, half as far again as before, and trees go softly from shape to shape on phones too (P-0109). Buses stay whole far off (P-0107).
- One plain shape casts the shadow of a whole vehicle (P-0106).
- Birds, broom, chenda, ilathalam, dials and plates have folders of their own; a test keeps it so.
- **The petty shop as it is built:** upright painted planks (scanned, CC0), battens, a frame on legs, a shutter propped up over the counter, corrugated iron, glass jars with sixteen kinds of sweets in them. All shops have the
  scanned wood, the jars, and bananas that are bananas.
- **Umbrellas as they are, and what people do with them:** two kinds (kaalan kuda, and the one that slides together), ribs, stretchers, eleven cloths, children's too. Everybody puts his
  up in his own time, folds it under a roof and in a vehicle, carries it a while after the rain. Far off a simpler shape; none left hanging in the air where its owner is not drawn.
- A fixed list of what every new model gets (`docs/standards/ART.md`).
- A hand that really closes round what it holds (P-0105): umbrella, steering wheel, the auto's bars, broom, stick, drumsticks.
- Simpler shapes for far off are made for every model at import, without naming its folder.
- **Nobody walks like the next one (N41, video 3, first part):** each has steps of his own number and length, his own swing of each arm, posture, head and feet, from measured studies of people
  walking; somebody small takes more steps, the old are bent and slower.
- The back of a villager's kaili no longer comes through its front at a full step (P-0103).
- The inside of a mundu, kaili or saree is cloth and no longer a grey film (P-0103).
- **Feet no longer slide at an easy walk** (P-0101), the player's neither.
- **Smooth leaf edges on phones:** leaves, far trees and grass give their edge to the chip's samples (`IdukkiLeafEdge.hlsl`); "Measure this device" says what it costs.
- After the water had been mirrored, grass was on where it should be off (P-0100).
- **A police jeep or any vehicle that cannot get on is replaced** (P-0099): one that kept backing off and trying again at the same place stood there for good.
- **Grass follows the graphics level** (P-0098: until now every device drew all of it, whatever its level): fewer clumps on lower levels and on phones, each wider, so that the ground is as green. High and Ultra on a computer keep every clump.
- **Traffic is light from afar** (his phone at the junction, P-0097): jeeps, autos, their drivers and the people in the buses go over to simpler shapes with distance; near him nothing changes.
- **The mirror on the water costs half** (his phone by the river): in it grass is left out and trees and houses are drawn in simpler shapes; 364,000 triangles instead of 722,000 on the phone's High at a pool, and nobody sees it in moving water.
- **Pools to swim in, from the source on** (the owner, 10:07: "I went to the origin of one river ... I couldn't swim there"): every stream has one near its source, 10 m wide and 2.5 m deep, where the hillside is flattest, and more on its way down; between them it stays a small stream.
- **The Move ring stays at its place** (the owner, 10:24: "the entire round also moving"): only the knob goes with the thumb, as far as the rim. Slid on up to Run he still runs, and runs on when let go there.
- **Teleport from the map** (the owner, 10:07): press a place on the large map and a button "Teleport" stands beside the mark; it sets him down on the ground there, with the vehicle he drives, on phone and computer. Never on a roof or in a tree: at the nearest free spot; in a river he swims.
- **A measurement says which build it is from** (the owner, 09:45): commit and build date (also in the file's name), device and screen, how warm the phone is before and after and whether it is slowed by heat or the battery saver, the settings, how large each level is drawn, and where he stood, which way he looked, the hour and the weather.
- **Rings on the water, foam in threads** (the owner's videos 4 and 5, N41): whoever wades, swims or drives through water, and the crocodile, sends out rings that run, drift with the current and bend the mirror; worked out on the graphics card, asleep while nothing stirs, not on the two lowest levels. Where a river runs fast its foam is drawn out into long threads that follow the bends.
- **No two trees alike** (the owner's video, N41): where a tree stands decides how its trunk bends, how each of its limbs turns, droops and how long it is, and which it has lost; its shadow with it. Still one model for each kind and not a draw more (`IdukkiTreeShape.hlsl`; the joints are written into the models by `make_trees.py`).
- **Rain wets what it falls on** (the owner's video, N41): what looks up, the foot of a wall where it splashes, and the streaks where it runs down. Under roofs, awnings and standing vehicles it stays dry, and no drop is seen falling there (a small map of what is overhead, `RoofsAround`). High spots dry first, then the road; the puddles last, some ten minutes after the rain.
- **His house and the wall round its yard have lived through some monsoons**, and so have the houses for sale: plaster, pale patches, earth at the foot, streaks under the coping (`Idukki/Stands`).
- **Hoods and seats of jeep, auto and bus are cloth:** faint creases, bleached in patches, where they were black plastic.
- **Rain streaks on walls are tongues, not planks:** they taper, end at different heights and come in clusters, near and far.
- **On a phone the button for rolling says "Roll"**; into deep water any jump is a dive, and under water it says "Under" as before.
- **Signs and goods of shops stay whole across the street** on computers (P-0087): from 30 m on two shapes of each house were drawn in one another. That is over, and so is its cost.
- **Houses further off keep their years of rain**: streaks and a green foot on their walls too, where they were flat boxes from 60 m on (one more picture read, no more draws).
- **A rainy morning is dim, not dusk**: under dark cloud the picture opens up by about a stop, by day only, as eyes and cameras do.
- **Cardamom looks like cardamom**: clumps of leafy canes that lean outwards, in place of dark flat straps. **Steep banks are green**: ferns and tufts grow on cuts and stream banks up to 68 degrees, and
  the bare earth there is broken by moss.
- **Water mirrors what stands by it, everywhere** (N39 a): after rain the roads darken and puddles gather where they lie flat, clear on tar and brown on earth, with rings of drops, and the shops,
  people and trees beside them are seen in them (Unity's own screen reflections, drawn only while the roads are wet; Medium and up on computers, the sky alone on phones). Brooks, small ponds and the
  river on the lower levels mirror their banks from the picture that is there already, on phones from Medium up. On a phone water further off than 90 m no longer shows an empty picture as its bed.
- **Light in the air** (N39 e): sunbeams between trees and roofs when the sun is low, in haze and after rain, made at a quarter of the size; Medium and up on computers.
- **Skin like skin** (N39 d): light goes into it and comes out again, red the furthest, so the edge between light and shade on a face is soft and warm, not grey and hard as on clay (shader
  `Idukki/Skin`, for everybody, on every level and on phones; done with sums, it costs no more than before).
- **What moves fast is blurred a little** (N39 f), as a film camera sees it: High and Ultra on computers, with a switch under Settings, Graphics. The shutter has a time of its own, so slow pictures are not blurred more.
- **Towards a real look** (the owner, 00:07: "currently I feel it like cartoonish"): walls, concrete, stone, roads, roofs and earth give back as much light as real ones (P-0083), walls and iron
  show years of rain and red earth, and only the front of a shop is painted.
- Models are made with Blender 5.3.1 (Python 3.13), fetched by `Tools/dev/blender.sh`; what it makes was held against 4.1.1 (`docs/UPGRADE.md`).
- **The forest costs the processor next to nothing** (the owner's phone spent 38 of 66 ms a picture going through trees): only trees in cells near the player are drawn one by one,
  all others are cards of a far forest, one shape for half a kilometre (P-0074).
- **Auto holds at least 30 pictures a second wherever the device can** (the owner, 00:07): below that it goes down a whole level at once; "Measure this device" says which levels
  hold 30. Pictures come evenly on Android (P-0082).
- **A new person is a small job** (the owner, 22:51: "it should not be a very large change ... new characters should be able to wear that dress also"): `Tools/characters/new-person.sh`
  takes a model from anywhere with any skeleton, puts our clothes on it and tries it as the player; `Art/Characters/cast.json` says who the player is. No tool knows anybody by
  name any more (`CastTests`). `docs/CHARACTERS.md`, "A new person".
- **No long methods and files in the game and its tools** (the owner, 20:18: "I want this first"): 180 methods of over 60 lines (the longest had 700) and the files over 400 are divided
  into parts with names, in C# and Python. The world, the trees, vehicles, shops, animals and clothes made with them were held against those made before: the same.
  Scripts nobody used any more are gone (the first man, painted hair, the first shirt). Quick tests for the Python calculations; `Tools/dev/same-models.sh`.
- **No warnings** (the owner, 20:13 to 20:26): all C# and Python in one form, one step to a line; Microsoft's and Unity's analysers, patterns of our own, Ruff and ty
  look at everything before a push and first of all on GitHub (`Tools/lint/lint.sh`, `docs/standards/CHECKS.md`). 931 warnings in C# and some 7,900 in Python were mended,
  none silenced in the code. Text and numbers are compared and read the same in every language of the phone. No public fields but those Unity fills in.
- The editor keeps the program between two games, as Unity 7 always will: every shared value says whether it starts anew. `Tools/dev/versions.py` and the workflow
  "Versions" say each day what is newer and whether it fits (`docs/UPGRADE.md`).
- He no longer dives at a bridge's railing: what can be climbed is climbed first (P-0077). Settings Unity stores can be stored again (P-0079).
- **The river is a river** (the owner, 19:58): some 45 m broad and 3.6 to 6 m deep where it was 14 m and knee to chest deep; one has to swim it. From its bank he dives in
  head first: jump while going towards it, or the key or button for diving (`Rules/Water/RiverSize`, `HeadFirst`; P-0075).
- **And it is seen where he is hit** (the owner, 19:01: "based on the injury, the animations are required ... use Mixamo"): 25 movements, chosen by the part, the
  side it came from and what did it (`Rules/People/ShownHarm`): his head snaps back or to the side, he doubles over, goes on his knees with a cut in the belly, falls on his
  back or his face and gets up from there; a vehicle throws him. Whoever was cut in the leg or run into limps from then on, and with a cut arm he holds it.
- The player's own hurts are seen too: he takes a blow by where it met him, goes down when he can bear no more.
- **A new jump** (the owner, 19:39: "you need to find a good jump animation"): from both feet where he stands, with the knees taking up the landing, and a long stride through the
  air at a run (Mixamo; `Rules/Body/ShownJump`). The second half of a jump no longer turns into the arms of a fall.
- Houses from some sixty metres on are one draw each instead of six to nine (`FarHouse`): about a tenth of all draws less on every level.
- **Where somebody is hit decides what it does** (the owner's wish): head, neck, chest, belly, arms and legs have a capsule each that goes with the bones
  (`BodyShape`), for the urumi and for fists. A cut at the neck or head kills, one in the chest or belly wounds badly, one in the leg brings him down; a blow to
  the head counts more. A vehicle counts by how straight and how high up it meets him: a graze pushes him aside (`Rules/People/BodyPart`). Children: never.
- Seven more components are glue: roads (`RoadNet`), the camera behind a vehicle (`EyesOnTheRoad`), crocodile waters, drummers, fighters, goods, the urumi;
  what is done to a villager is a part of its own (`PersonHarm`): `Person` 75 decisions became 59 (N13).
- And seven more: the traffic and the drivers' eyes, the people on the roads, getting in and out, the menu, the squares of the world, a vehicle's harm; then flying about freely (F1), passengers, the player's houses.
- **The refactor is finished (N13)**: no component holds rules of the game any more. The last were the man on foot (74 decisions became 18; his parts are in
  `WalkParts`), his body, the villagers (59 became 25), the crocodile and the round a build check makes (`ShotParts`). 707 code tests (decision 0009).
- No leg comes through the mundu any more and no mundu through the shirt, walking, jogging or running (P-0070); the folded mundu and the hem of the shirt
  no longer flicker (P-0071). No thigh shows at the hem of the folded one.
- The mundu is let down unless the player folds it with its own key or button; nothing folds it by itself. Let down he runs slower, folded at full pace.
- Letting the mundu down is seen now, as folding is, also when he was walking: he stands for it.
- Phone: the stick walks him; a button "Sprint" above it makes him run (tap it, or slide the thumb up to it; let go up there and he runs on). It works
  in water too, as Shift does. The button for the mundu lies at the right, clear of the stick.
- A dashboard's instruments are a few shapes and are drawn only from close by; every one of a jeep's 60 pieces was a draw of its own, from across the street
  too (a jeep 100 draws became 58, the parked autos 101 became 64; High 1,715 became about 1,450).
- "Measure this device" works on a PC as on a phone: it reads the time of the graphics chip there too, runs without a frame limit, writes its table into the
  `Logs` folder beside the game and opens that folder (the owner's wish).
- What follows from what on foot (jump, fall, landing, roll, slide, flip, along a wall, climb, water) is a rule with tests (`Rules/OnFoot/Afoot`):
  `PlayerWalker` 95 decisions became 74. What a villager turns to first is one too (`PersonNow`): `Person` 82 became 75 (N13).
- The cardamom trader, the pepper and coffee shop, the rice mill, the provision store and the fish stall sell something; on a phone the button at a counter says "Buy".

### Changed (2026-12-31, women's clothes and the refactor)
- Much faster, on phones above all: trees and shrubs are drawn in groups (27,782 draws a picture became 1,610), people and vehicles have
  simpler shapes for further off, phones have graphics levels of their own, and Auto no longer judges while the world loads (P-0061).
- One plain shape casts the shadow of a whole house.
- The glow round bright things is made from a quarter of the picture on a phone and left out on its lowest levels; houses have simpler shapes
  for further off.
- A vehicle's sound fades out with the distance and none is made beyond its reach; before, every engine on the map was worked out all the time
  and heard faintly everywhere (P-0062).
- **High on a phone: 43,000 trees were still drawn one by one there** (the owner's own measurement: 480 of 513 ms); now in groups (P-0067).
- "Measure this device" keeps its table as a text file in the phone's Downloads (the owner's wish) and no longer covers the screen with it.
- The large map can be closed and pinched on a phone; it had neither a button to close it nor a way to zoom. Its rules are apart and tested (N13:
  `WorldMap` 101 decisions became 21).
- The menu has a layout for phones: rows for fingers, larger words, the levels told in a phone's terms, and nothing that only a computer has (its
  window, its keys). It is made of small parts now (N13: `PauseMenu` 83 decisions became 32).
- A villager is made of small parts (body, look-out, pastime, wounds: `Person` 128 decisions became 82), and so is the player's session (his vehicle,
  the way out, the pushing upright, the last safe place: 69 became 36); who is switched on is a rule with tests (N13).
- How a vehicle drives is written as rules with tests (engine, gears, hands, tank, ground, shaking): `VehicleController` 74 decisions became 11. It
  drives exactly as before: old and new sums ran side by side over a million steps with jeep, auto and bus, and never differed (N13).
- How a crocodile gets about and which places suit it are rules with tests: `Crocodile` 62 decisions became 41 (N13).
- What is said and written about passengers and loads is a rule with tests, and both look for places in one way: `FareWork` 57 decisions became 46,
  `GoodsWork` 42 became 30 (N13).
- Passers-by who fall behind are set on the road again and not made anew (a hitch less on a phone); `Passersby` 46 decisions became 36, the boulders'
  `StoneField` 45 became 6 (N13).
- What water does to a vehicle (floating, drag, filling, the drowned engine, the splash) is written as rules with tests; the daylight is made of parts
  (sky, mirrored sky, ridge before the sun): `Daylight` 28 decisions became 10 (N13).
- Who is heard in the hills when, how a drummer's hand goes and when fish flee are rules with tests: `NatureSound` 37 decisions became 9, `FishSchools`
  34 became 16, `Drummer` 32 became 28 (N13).
- The urumi's blade and the form it is swung by are plain rules with tests, free of Unity: the same blade to 0.002 mm, old and new side by side over
  2,700 pictures; one way of bringing an arm to a place for drummer and swordsman (N13).
- A living face and setting a vehicle upright are rules with tests; `Face` 28 decisions became 10, `Headlamps` 26 became 17 (N13).
- Where water is, how high it lies and how fast it runs is a rule with tests, the same at 200,000 places as before, and a question throws no memory
  away any more: `WaterMap` 28 decisions became 5 (N13).
- The player's body is made of parts (head, way into a seat, movements, what is in his hands): 68 became 39 (N13).
- The police: jeeps, constables, sight and station are parts of their own (N13: `Law` 71 decisions became 19).
- The weather is made of parts (light, wet roads, rain, its sound, the roof over one's head) and its colours are rules with tests (N13: `Weather` 71
  decisions became 16).
- Houses on a phone go over to their simpler shapes in one step, not in dots.
- A skirt is closed inside: who lies on the ground shows petticoat and not innerwear from her feet's end.
- What lies over the picture has a layout for phones: the small map and his health at the top left, the speed at the right over the pedals; it lay
  under his thumbs. No key is named on a phone, and the computer's gear and "Esc" are gone from there (P-0065).
- Trees on a phone go over from one shape to the next in one step; they stayed speckled (P-0066).
- The HUD is seven small parts with their rules apart and tested (`Rules/Display`, `Runtime/UI/HudParts`): 102 decisions became 7 (N13).
- The six women's clothes are in the game with the hidden parts under them left out; nothing of her innerwear is seen as she stands, walks and sits.
- The men of the village have simpler shapes for further off again: they wear the player's body, which had been left out.
- Twelve times less memory is thrown away in every picture (13.9 KB, now 1.1), so the game stops less often to clear it up (P-0064). What throws it away
  is listed with `-idukki-garbage` (`Editor/Build/GarbageList`).
- The hanging end of a saree flows over the shoulder and down the back in one piece (P-0063).
- On the screen of a phone: push the stick far ahead and let go, and he runs on by himself until it is touched again; the thumb that strikes
  also turns him.
- "Measure this device" (Settings > Graphics) and `-idukki-cost`: what each part of the picture costs.
- Before he runs he folds his mundu with his hands, quickly, and then goes; with the police after him it is folded at once, as before.
- The Android game is downloaded from GitHub as the `.apk` itself, no longer in a zip (P-0058).
- Traffic: how others drive is a rule with tests (`Rules/Vehicles/AtTheWheel`, `Patience`); two who meet in a turning each keep to their own
  edge of the road (P-0060). `TrafficDriver` went from 101 decisions to 33.
- The foot of the road's shoulder lies in the ground also where the ground dips between two points of the road (P-0053).
- Birds: how they fly, soar, stand about and are startled is a rule with tests (`Rules/Nature`); `BirdLife` went from 119 decisions to 20.
- A crash: how deep a dent goes, how it sounds, and what smoke and flames show are rules with tests (`Rules/Vehicles/Dent`); the metal
  (`Bodywork`) and the fire (`VehicleFire`) are apart from `VehicleDamage`.
- **The six women of the village wear real clothes.** Sarees with pleats and pallu, set-mundu, churidar with kameez and dupatta, and the
  long house gown: every garment is cut from a form drawn tight over all she already has on, over her inners (`docs/briefs/womens-dress.md`).
- Rules out of the components (N13): the police (`Rules/People/Pursuit`), the traffic (`Rules/Vehicles/RoadTraffic`), bare fists
  (`Rules/Combat/Blows`), the crocodiles' waters (`Rules/Water/CrocodileWaters`), the lights of the evening (`Rules/World/LightRound`), each with code tests; and
  getting in and out, the doors and the last safe place (`Rules/Vehicles/Boarding`, `Rules/Home/SafeGround`), which leaves `PlayerSession` clean.
- And next (N13): which squares of the world are there (`Rules/World/Squares`), who hits back and how (`Rules/Combat/Brawler`), the mind of a
  crocodile (`Rules/Water/CrocodileMind`; its body is `CrocodileBody`), the strokes of the urumi (`Rules/Combat/Strokes`),
  and people: what harms them and how they take it, when they jump aside, what they pass the time with (`Rules/People`). That a child is
  never harmed is now one rule with its own tests, apart from everything that is drawn.
- A driver's distance from his line is measured to the nearest piece of it (`Rules/Vehicles/LineKeeping`).

- The builds no longer fetch the virtual display anew each time (three to five minutes of every build).
- The player's body: the way he faces, how his movements begin and the way into a seat are rules (`Rules/Body`).

### Fixed (2026-12-31)
- The shoulder of the road meets the ground on steep banks too.
- A parked vehicle takes no harm from the player standing against it or in it; it could catch fire.

### Changed (2026-12-31, the small map)
- Fixed, found by the test round on the small map: the jeeps of the traffic and the police were pink (no material); a lamp post stood in his gateway; no village had a bus shelter; loads could be taken nowhere, because the
  hamlets did not count as places to bring them; the words on the touch buttons threw an exception every picture; the water's mirror failed for a swimmer; the house in Elathottam can be afforded.
- The rock beside the waterfall darkens softly where the water keeps it wet (`Idukki/WetRock`), instead of a strip of other rock with a jagged edge.
- Fixed: people sitting in buses and driving threw an exception every picture; fish could swim into the bed on a slow machine (rule `FishDepth`); the driver's mundu touched the back of the jeep's seat.
- The see-through test looks between the points of cloth too; hands are never pressed in by cloth; no face of a skin may turn over; the layers test runs straight from Blender (`Tools/dev/layers_islands.py`).
- Women: the pavada cut anew from one smooth form, with the string's gathers; a real blouse (hook band, darts, set-in sleeves, piped neck). Not in the game yet: saree first.
- **The road blends into its side.** From the edge of the tar, and round every junction, beaten earth now slopes down to the ground (which lies 12 cm lower), with a collider: a jeep that has slipped off rolls
  back up; before, its wheels stood against a step. The earth painted on the ground reaches past the foot of the slope, so no line shows between them.
- **A new world, a place of our own:** hills and valleys of Idukki's kind, about four kilometres out from the middle, 48 square kilometres inside an uneven edge on the ridges, one small town
  (Kunnimanikkavu), two hamlets, 35 km of good roads and hardly a lane, one river with two bridges. No real name, road or house is left in the game (`docs/briefs/small-map.md`,
  `Tools/geo/make_small_world.py`). The old world of 530 square kilometres stays in the history of this repository.
- One cannot walk, drive or swim out of it.
- The off-road track is the only way up to the grass hill of Kattumadam. It no longer comes back to a road.
- The checking teleport is gone. The map shows the places; one marks one and goes there.

### Added (2026-12-31, four platforms)
- GitHub builds the game for Windows, Linux, macOS and Android side by side, starts each on a machine of its own kind and looks the Android package over.
- Controls on the glass for phones: a stick that lies where the thumb comes down (pushed to its rim he runs), the other thumb looks about, buttons only while they mean something, steering by arrows, wheel or
  tilt, and a page (Settings, Controls) where every button is moved, made larger, smaller or fainter. On a computer: start option `-idukki-touch`.

### Added (2026-12-31, the small map)
- A waterfall of 46 metres (Mazhavilchattam): a wall of ledged rock, water that tears as it falls, spray, mist and a pool one can swim in.
- The water mirrors what really stands round it, from the medium quality level up.
- Behind two houses of three a holding of its own, pepper on its trees or cardamom; a cardamom estate under shade trees at Elathottam and a pepper garden at Vadakkumala.
- An open rest house on the hill of Kattumadam, and a stone tank at the spring the river begins from.
- More grass, tall and thick on slopes, verges and banks; it bends in the wind as before. Bare grass hills on the ridges.

### Changed (2026-12-31, the seated mundu)
- Folded up, the mundu lies on his lap at the wheel as the cloth solver lets it down, and no longer stands out before him.

### Added
- **`docs/ANIMATION.md`** (the owner, 2026-12-31): how a hard movement is made, the list it passes before he sees it, the tools, and an entry for every hard
  movement made so far. Rule 12 of `CLAUDE.md` and `AGENTS.md`; `Tools/dev/study_video.sh` takes `FPS=5`.
- **He folds his mundu and lets it down in the game** (`People/MunduMovement`, one recording of body, fingers and cloth played by one clock; `Rules/Dress/Folding`,
  `Wearing`, `Shown`). Over his shirt there are always three layers: the first part under it, the shirt, and only what is folded up over it.
- **Men of the village in eight kailis** (`Tools/blender/kaili.py`): some folded, some let down; now and then one stops and folds it, and some let it down out of respect as
  the player passes (`Rules/Dress/MunduHabit`, `People/VillageMundu`).
- His chappal has a sole with a tread.
- **The layers test** (the owner, 2026-12-31): every layer of clothes in a flat test colour, eight sides, all moments, in Unity (`LayersPreview.Run`,
  `Tools/dev/layers_check.py`); mandatory for all layered clothes. One check holds every wish of his for a movement (`docs/ANIMATION.md` steps 6a, 6b).

### Fixed
- The man's clothes over a whole body (being fitted, not in the game yet): his boxer is a garment of its own, on the hip; nothing of his body is
  hidden any more under shirt or mundu, it is pressed in by the shape that belongs to each of the five ways he can be dressed.
- Women's inners (brassiere, brief) cut from an even stretch form, knitted cotton, lined at every edge; nothing of her comes through in eight test moves. The rule against skin showing through clothes, for every garment, with its proved check (P-0031). Not in the game yet.
- **A failed test no longer hides the others** (the owner, 2026-12-30). GitHub ran the code tests, then the play tests, and
  stopped at the first kind with a failure. Both kinds are now always run to the end and every failure is listed together.
- **Swimming forward, he dives when he looks steeply down** (the owner, 2026-12-30: "if I point my mouse downwards and try to
  swim, it should dive"). More than about 25 degrees below level takes him under and on where he looks; the dive key still works.
  In the rule `Rules/Water/Swimming` (`LooksDownPast`), one code test.
- **He can get out of a vehicle that is in the river** (the owner, playing, 2026-12-30: locked in until it lay on the bed). In
  water deep enough to swim in he gets out at once, at any speed, and swims beside the door. On land nothing changes. Rule first:
  `Rules/Vehicles/Alighting` with four code tests; `PlayerSession` asks it and has one decision fewer (100).

### Changed
- `Tools/blender/skin_tone.py` can make fair hair black (`"fair": 1` in the tone file): the library's woman is blonde, and fair
  hair is not darker than skin, so it is found by its colour. First step of the women's move to the library's body (N9).
- **A push no longer cancels the test round before it** (the build workflow): the newest push still stops an older build, but a
  test round that is running is finished, so every day has full rounds. Play tests are from now on written in the workspace and
  run by GitHub only (the owner, 2026-12-30); the code tests and a picture of the change are still made before a push.
- **The saree is one single cloth, worn as a saree is worn** (the owner, 2026-12-30: "Sari is a single cloth, long cloth ...
  there will be blouse, there will be pavada"; brief in `docs/briefs/womens-dress.md`). 5.3 m of cloth laid round her over
  blouse and pavada: tucked in at the right of the waist and once round, six pleats at the navel, round the back, up across the
  chest to the left shoulder, the pallu down her back; the border runs along its lower edge the whole way
  (`Tools/blender/womens_wear.py`). On the two women in sarees. The set-mundu is laid the same way as its two cloths, mundu
  and neriyathu. Churidar and nightie are still to be made this way.
- **Six women of the village stand on the library's body** (N9, second part): the women in saree, set-mundu, churidar and nightie
  were MakeHuman bodies; they are now the library's woman, repainted to a Kerala brown with black hair, with her hands, in the same
  kinds of clothes (tailored by `make_people.py`, whose tailoring can now be used on any body with our skeleton: `make_man.py`,
  stage `person`). Each has her height, her own tone of brown and, two of them, grey in the hair; face and build are still one for
  all six. `CharacterPreview.Women` shows them.
- **Eight men of the village stand on the new body** (backlog N9, first part; the owner: "every character had to be fixed, the
  hands and all"). The men in mundu and lungi, the old man and the drummers were MakeHuman bodies with poorer hands and clothes;
  each is now the player's body with its hands and his clothes, and his own man by height, girth, skin, grey hair, a shirt in his
  colour or a bare chest, the mundu let down or folded up, or a checked lungi. Still one face for all of them, and an athlete's
  body under every bare chest: see `docs/CHARACTERS.md`, "Other people". The police, the women and the children have not moved yet.

### Added
- **A record of every problem met** (the owner, 2026-12-30: "what was the issue, what was the root cause, how it was fixed ... so
  that next time in the beginning itself we will know"): `docs/PROBLEMS.md`, with a short "Know before you start" list by area and
  an entry for each fault (seen, root cause, fix, guard). Reading it before starting, searching it when something breaks and adding
  to it with every fix is rule 9 of `CLAUDE.md` and `AGENTS.md`, and part of the project skill, the coding standard and the
  hand-over. Begun with the twenty faults of 2026-12-30; older ones are to be carried in from this changelog and the skill
  (backlog N26).
- **He dives, and he gets to his feet where the river is shallow** (the owner, 2026-12-30: "diving into the water when we reach the
  river and try to jump", "reaching the bank of the river and getting up"). Running and jumping where the water ahead is at least
  1.8 m deep, the jump becomes a dive: stretched out with his arms before him, leaning forward as he leaves the bank, level at the
  top, head down as he drops, and still turned so as he goes under. Over a jetty or a bridge, over shallow water, from a stand or out
  of a flip, a jump stays a jump. Swimming into water where he can stand, he brings his feet under him and rises. Both are rules
  first (`Rules/Water/HeadFirst`, `Rules/Water/Landfall`; five code tests), the depth is read by `WaterAround`, and the body
  component only passes the numbers (one decision fewer than before). Mixamo's "Run To Dive" and the second half of "Swimming To
  Edge", locked like the swims (decision 0010). A film scene `dive` in `FilmOfHowHeMoves`.
- **He swims with Mixamo's movements** (the owner, 2026-12-30): a breast stroke along the surface, a swim with the whole body under once
  his head is under, and treading water where he stays; before, a stiff plank with paddling arms and a man standing. Which of the three
  he makes is a rule (`Rules/Water/Strokes`, one code test). Each was set to our water line by measuring his head against it.
- **Movements under a licence that forbids handing out the files are kept locked** (decision 0010): Mixamo's files lie in
  `LicensedAssets/` as AES-256 copies, the GitHub build unlocks them with the secret `LICENSED_ASSETS_KEY`, and without the key the
  game is built with our own movements of the same names. `Tools/dev/mixamo_fetch.py` fetches them, `Tools/dev/licensed.sh` locks and
  unlocks.
- **The game keeps a log of every run, beside itself** (the owner, 2026-12-30: "heavy logging ... so that when I get the log and
  share it, it has all the details"). A new file for each run in a `Logs` folder next to the `.exe` (the newest ten are kept; if the
  folder cannot be written, the game's own data folder). It holds: which build (the commit, stamped in at build time), the PC, the
  graphics chip and its driver, the screen, the graphics settings in force and every choice saved on that PC; a line every five
  seconds with frames a second, the worst frame, memory, where he is, the weather and the hour; a line for every event (menu pages,
  settings, graphics level, window size, getting in and out, hurt, saved, teleport, parts of the world arriving); every warning and
  error with where it happened; and **what is on the screen** (every UI document with its panel, scale and style sheets, every text
  and named panel drawn with its place and size, and what is hidden) in the first frames, once the ground is there, at every menu
  and whenever the window changes. **F8** writes the whole report at once. Full detail is the rule until release;
  `-idukki-log quiet|normal|full` chooses. Rules first (`Rules/Diagnostics`: `Detail`, `LogLine`, `FrameTally`, `Countdown`,
  `LogFiles`, 12 code tests), glue in `Runtime/Diagnostics` (`GameLog`, `Diary`, `StartReport`, `Pulse`, `UiReport`), and a play
  test that opens the menu and reads the file. See `docs/BUILD.md`, "The game's log".
- **Shirt and mundu come off and go on by key** (backlog N4a, the owner: "shirt removable, body seen; mundu removable, boxer and
  full legs seen"): on foot H is the shirt, J the mundu, G still folds it. Written as a rule first (`Rules/Dress`), so the keys only
  work standing or at a walk and a mundu put on again is let down. Both keys are in the settings and can be changed.
- **Rules and glue** (decision 0009, the owner's major rule): a new assembly `Idukki.Rules` that cannot see the engine holds what
  the game decides; components pass numbers in and apply what comes back. First system moved: a person in water
  (`Rules/Water`: `Wading`, `Lungs`, `Swimming`), with 15 code tests that need no engine; `PlayerWalker`'s water part is glue now and
  behaves as before. `ArchitectureTests` keep the rule: the rules cannot name the engine, are written one statement to a line, and
  no new component may hold rules (the old ones are listed in `docs/standards/components-holding-rules.txt` with the number of
  things each decides, and may only shrink).
  The rule is written into `CLAUDE.md`, `AGENTS.md`, `docs/standards/CODING.md`, `CONTRIBUTING.md`, `docs/ARCHITECTURE.md` and the
  project skill.
- Rules moved, the same morning: the people who walk the roads (`Rules/People/RoadWalkers`: how many by place, graphics level, dusk and
  night; who is taken away and when; where they may appear; pairs and the side they keep), five code tests; `Passersby` finds the road
  and makes them (57 decisions down to 46).
- Rules moved, the same morning: the lamps of the evening that give real light (`Rules/World/EveningLamps`: how many burn on each
  graphics level, which count as nearest, how bright each is), four code tests; `NightLights` keeps the lights themselves (47
  decisions down to 44).
- Rules moved, the same morning: a vehicle's lamps (`Rules/Vehicles/Lamps`), with five code tests: on at dusk with somebody in it,
  off in the morning, the driver's switch holding until dusk or dawn comes round, tail and brake lamps, how many beams are lit at
  once. `Headlamps` lights the glass and makes the beam (39 decisions down to 26). Nothing changes in the game.
- Rules moved, the same morning: the light of each hour (`Rules/World/HourLight`), with six code tests: the colours of sky, horizon,
  ground, haze and sun by the height of the sun, moonlight, when lamps and stars come, the morning's mist, the sun going behind the
  ridge. `Daylight` asks it (38 decisions down to 28). The colour tables are carried over number for number; the approved pictures
  still match.
- Rules moved, the same morning: the weather (`Rules/World`: `WeatherCourse`, `Lightning`, `RainFall`, `Overcast`), with eight code
  tests: which weather follows which and for how long, the air between two weathers, how wet the ground is and what a wheel holds on
  it, the wind, when lightning strikes and thunder follows, how loud rain is in the open and under a roof, what cloud takes from the
  light. `Weather` shows and sounds it (89 decisions down to 71). Nothing changes in the game.
- Rules moved, the morning after: his home (`Rules/Home`: what a bed, a door for sale and a shop's counter offer, what the key does
  there, what is said, the notice that goes away by itself, the dark of sleep, his vehicle in the yard), with six code tests;
  `HomeLife` only finds the houses and does it (51 decisions down to 35). Nothing changes in the game.
- Rules moved next: what a man has on (`Rules/Dress`: `Wearing`, `Shown`; the `Mundu` component only draws it) and a person's
  health (`Rules/Body`: `Health`, `HealthSpec`; `PlayerHealth` gives it time and figures), with 16 more code tests. Then the
  vehicles' figures (`Rules/Vehicles`: `VehicleSpec`, `TorquePoint`, unpacked to one statement a line, same numbers) and what work
  pays (`Rules/Work/Fares`). Then the figures of moving on foot (`Rules/OnFoot`: pace, the jump and the leap, what counts as a
  fall, landing lightly, heavily or rolling, what can be climbed and the path over it, flip, slide and wall run).
  Then the clock of the day and where sun and moon stand (`Rules/World`: `DayClock`, `SunAndMoon`), which town has its festival
  and the drummers' beats (`FestivalCalendar`, `DrumBeats`).
  Then the state a vehicle is in (`Rules/Vehicles/Condition`: what a blow costs, smoking, failing, fire, explosion, the blast).
  Then the course of a ride with a passenger (`Rules/Work/Ride`, asking the world through one small interface, `IRideWorld`):
  12 code tests where there was one long play test. The course of a delivery likewise (`Rules/Work/Delivery`, `IDeliveryWorld`).
- His clothes move: the tail of his shirt, the ends of its sleeves and the hanging part of his mundu are cloth in the game, moved by his own movement and by the same gusts that bend the grass round him; held at collar, shoulders and waist. The jump, climb, swim, fight, sit and talk movements are made again on his new skeleton with the new hands.
- The mundu can be let down and folded up again (G on foot, D-pad left): let down it reaches the ankle with the kara along the hem and the shirt's tail outside; folded up, its lifted half lies over the shirt. He folds it up by himself before he runs, jumps, climbs or swims. Shirts in the textile shop are the new shirt in other colours.
- The player wears a half-sleeve checked shirt, a white mundu with a kara folded up (madakki kuthu) and rubber chappals, made as cloth on his body by `Tools/blender/garments.py`; his skin is a real brown with relief; he stands straight with his arms by his body, palms to his thighs and fingers at rest with thumbs.
- Decision 0007: the people keep the MakeHuman body; skin, proportions, clothes (shirt and a mundu folded up), hands and standing pose are rebuilt against a measured comparison with the Microsoft Rocketbox avatars. The owner's character-movement brief is saved in `docs/briefs/`.
- The jeep is a Mahindra Major, from the model by Aakash Damare (credited in the game): its own dashboard with five gauges that work, seats, mirrors, spare wheel, number plates of a series that is never given out, and a plainer body for far off.
- Wind that comes in gusts: three patterns at once, fast, over grass and trees; still in mist, strong in a downpour.
- Far trees with depth: each kind is photographed from 256 sides with the direction and depth of its leaves, so the light on a far hill follows the sun and nothing jumps as one goes round it.
- Every video the owner sends is studied in one way, written down and built from: `.claude/skills/idukki-game/references/owner-videos.md`, `Tools/dev/study_video.sh`.
- Checks for the eye that can be asked for by name: a hunt for flicker, a film of the wind, a film of a drive (`Tests/Play`); every tree beside its far picture (`Build/FarTreeView`); what the world weighs (`Build/WorldWeight`).
- For the people who build it: four more sources linked and brought up to date daily (a studio's way of working, NVIDIA's Audio2Face, the ACE-Step music model, the Sculta modeller), and `Tools/audio/face_from_voice.py`, which turns a spoken line into the
  movement of a mouth without a graphics card. Nothing of it is in the game yet.
- Time of day: the sun rises, crosses the sky and sets where it does over Idukki; gold mornings and evenings with long shadows, dusk, and a night with moon and stars. A day lasts an hour of play, forty minutes of it light. The time
  stands beside the name of the place; sleeping at home brings the morning. The sky, the haze, what water and paint mirror, birds, crickets, traffic and people on the road follow the hour; mist is thicker in the morning.
- Lamps at night: street lamps in every village and town, lit shops and boards, windows with people behind them (fewer the later it is), points of light on far hills. Head lamps that light the road come on by themselves (L switches
  them), tail and brake lamps on every vehicle.
- Vehicles get dirty: red earth gathers on the wheels, sills and panels from tracks and mud, slowly from wet roads; rain and deep water wash it off. Every other vehicle on the road has some.
- River bridges with the handrail they really have here: a kerb, concrete posts and three rails, and rubber joints across the tar over the piers.
- The town festival, ready but waiting for its recording: paper flags over the road, a troupe of chenda and cymbals who strike on the beats of the music, people who listen (`docs/WORLD_LIFE.md`).
- Two more dams near Adimali with their real figures: Lower Periyar (Pambla) and Sengulam, and the country round them: 7 more squares, 127 in all.
- Beside the hill roads: breast walls of rubble masonry with coping and weep holes, painted guard stones where the ground falls away, covered drains before the shops.
- Bare rock and crags in the gorge under the Idukki arch, which now stands its whole 165 metres.
- A second living: stop before a trader's shop and carry his cardamom, pepper, rice, manure or vegetables to another place (T). It pays more than passengers do; a crash spoils some of it.
- People who sweep their yards with the long broom.
- People who fight back: hit somebody with bare fists (left mouse button, blade away) and most run, a few hit back, with stagger, blocks and falls; who is knocked down gets up again. A child cannot be hit.
- The police: what somebody sees is reported, a patrol comes by jeep with its lamp turning and its siren on, constables get down and go for him. Out of sight long enough, they give up; caught, he pays a fine
  and is let go in the nearest town. Three levels, shown on the screen.
- Weather: clear, cloudy, mist, rain and downpours with thunder, one going over into the next. Rain is seen and heard, on leaves and on a roof; roads get wet, dark and slippery; nobody is rained on under a roof;
  people put up umbrellas; the dams open their gates.
- Private buses with painted bodies, a board in Malayalam and English that says where they go, and passengers; they stop at the shelters. They can be taken and driven.
- People about their day: walkers on the roads, as many women as men, alone or in twos; people who chat, telephone, stand with folded arms, drink tea, sit on benches and in bus shelters. They step out of the way
  of a vehicle. Four more kinds of people, of other builds and ages.
- Faces that live: they blink, speak when they speak, smile, frown.
- Getting in and out of a vehicle takes a moment and is seen; on foot in first person his own body is there when he looks down.
- The driver's seat: mirrors that show the road behind, gauges for fuel and heat, hands on the rim, a head that follows the look, the auto's gear change in the left grip.
- Clothes to buy and wear: six outfits at a dress shop, tried on before paying.
- Birds that settle, peck, and fly up when somebody comes near; bee-eaters, a kingfisher and swiftlets; calls that belong to the place they are heard in; none sing in the rain.
- Malayalam subtitles in Malayalam letters. The gamepad's buttons can be changed, and the size of the picture chosen from a list.
- The state of the vehicle beside its speed when it is damaged; tyres that sound of mud, gravel or wet tar; an auto stand in every named village; fans that turn.
- The trees of Idukki, and only those: jackfruit, mango, silver oak, dadap, teak, rubber, areca, coconut, wild jack, white cedar, fig, bamboo, gulmohar and more, with coffee, cocoa, cardamom and tea where they
  are grown. Leaves are pictures of whole sprays on bent cards, lit through and moved by the wind; far off a tree is its own picture from the side and from above.
- Grass in clumps of many leaning cards, eight kinds of it (short, wiry, broad, weeds, guinea grass, lemongrass, in seed, fern), whose feet fade into the ground.
- Levels of detail that are not seen to change: one fades into the next in scattered points, with a margin so that it does not flicker. Squares that are not loaded still show their houses. People far off think and
  move less often and are seen to 150 m; pictures come in the sharpness their distance needs.
- A plantation nobody is meant to find, deep in the forest, with a camp. It is not on the map.
- Important places stand out on the large map with a gold mark: towns, dams, his houses.
- FOR CHECKING ONLY, to be removed: on the large map, "Go there" sets the player down at any spot he has marked, at an important place or at the hidden plantation.
- Up steep roads every vehicle pulls 30% harder and goes 20% faster; at full throttle the jeep is never slower than 40 km/h and the auto never slower than 35 km/h.
- Shops that are shops: tea shop, bakery, barber, stationery, provisions, vegetables, meals, medicals, textiles, spices, hardware, fish, footwear, reading room, workshop, cool bar, vessels, furniture and more, each a room
  of its own behind an open front, with real things in it (CC0 scans), somebody at the counter and a board that says what it is. Closed ones have their shutters down.
- No two junctions are alike: every place has its own order of trades and something it has more of, and a bus shed, a shade tree with a round seat, a petty shop, a high-mast lamp or a well of its own.
  Where OpenStreetMap knows what a shop is, that is what stands there.
- Tea, meals, a haircut, first aid and more can be bought at the counter (E): paid from his money, and they do him good.
- Adimali, Kallarkutty and Ponmudi, and the country round the Idukki dams: 24 more squares, 120 in all.
- Six dams with their real heights, crests and gates: Kallarkutty, Ponmudi, the Idukki arch, Cheruthoni, Erattayar and Kallar. One gate of each spillway lets water down.
- Fish in schools in reservoirs and river pools; they scatter from a swimmer. Crocodiles in the reservoirs: they bask, drift, stalk a swimmer, bite and let go. They go for the player only.
- An off-road track near his house, 1.2 km over a real hillside, with ruts, mud, rock, ledges, roots, holes and slopes across; every kind of ground has its own grip. Mud and dust fly from the wheels.
- Boulders in rapids and steep streams.
- The mud on the off-road track is as deep as before but has no lip that holds a jeep for good; a test drives every part of the track from beside its line.
- Slip lanes that meet within a few metres are one sheet of tar, with no hole or dent between them; tar and earth meet along a clean line; steep lanes join a road over a longer crest.
- Water that behaves like water. Rivers are two to three times broader (up to 30 m), lie in long calm pools and drop over white rapids, and widen on their way down; streams fall into them as
  cascades. The bed is seen through the water, bent and dimmed by depth, with nets of sunlight on it; the sky is mirrored in it.
- Under water: looking up he sees the sky and the trees through a round, rippling window and the rest of the surface as a mirror; light dies with depth, sun shafts, dull sounds, bubbles.
  Half in and half out, both are seen. He dives (Left Ctrl), swims where he looks, comes up (Space), and has some fifty seconds of air, shown on the screen.
- The physics of it: a current that carries him and anything else along, a dive that goes as deep as the height he jumps from, lungs that lift him. The jeep and the auto ford shallows, float at first
  in deep water, drift, fill, drown and sink; the engine starts again once it has stood dry. Splashes, foam and wakes.
- A living: press T at the wheel to take passengers. Somebody nearby wants a ride, gets in, says where to, and pays an auto's fare by the kilometre; bumps on the way cost money.
- Rivers, streams and falls are heard where they run (real recordings), louder the wider and steeper they are.
- Tyres sound of tarmac or of gravel, from real recordings, by what is under the wheels.
- Numbers on the speedometers of the jeep and the auto.
- A credits page in the menu, made from the project's own attribution records.
- Test pictures only, nothing in the game yet: a Theyyam, a pookalam and a serpent kalam planted on the hillsides, by day and in a deeper "second state" (`Idukki > Build > Capture Art View`).
- Colour, the Kerala way: gulmohar, konna, jacaranda, tulip trees and copper-leaved trees among greens of five kinds, bananas and coconuts by the houses, bougainvillea and crotons in the
  gardens; houses painted in bold pairs of colours, a new two-storey concrete house with balcony; shops of up to three floors with painted Malayalam boards and goods on the shelves.
- People of the hills: ten new characters in mundu, lungi, saree, set-mundu, churidar, nightie and school uniform, at shops, on the road and at home.
- Acrobatics: a flip in the air, long running leaps, rolls and slides, short runs along walls with a kick off.
- The urumi: draw it from the waist with Q and strike with the left mouse button, three strokes in a row; blood and severed heads (18+, can be switched off). Children are never harmed.
- The world is 40 times larger: 16.4 km x 24.6 km with Kattappana, Nedumkandam, Erattayar, Santhigram, Eettithoppu, Melechinnar, Panickankudy, Muniyara, Parathode and all the
  other places asked for, joined by 1,599 km of real roads. It is loaded in squares round the player, so a weak computer carries only what is near.
- Lakes: the Idukki reservoir and seven others, with a level surface, a bed that falls away and water to swim in.
- Direction signs before junctions, in Malayalam and English: what lies ahead, left and right, and how far.
- Houses for sale in Nedumkandam and Kattappana.
- A large map of the whole world (`M`): names of places, roads and rivers, his house, houses for sale, his vehicle. Drag, zoom, and click to mark a spot:
  the way there by road is drawn on it and on the small map.
- Vehicle damage: bodywork is pushed in where it is hit, glass breaks, the engine smokes, loses power, catches fire and the tank explodes, throwing and
  hurting whatever is near. A burnt-out wreck cannot be used and is cleared away when nobody is near. Settings > Graphics > Game > Vehicle damage
  switches it off. If his own jeep is destroyed he wakes at home with it repaired in the yard; sleeping also brings it home.
- Real footsteps, ten recordings for each of seven grounds (tarmac, earth road, soil, dry leaves, grass, concrete, water), never the same one twice running;
  real splashes, swimming strokes, doors, crashes, breaking glass, fire and explosions.
- Fire, smoke and explosion pictures from a small gas simulation (`Tools/assets/make_fire_sheets.py`).
- The game starts in his own house in Perinjamkutty: a tiled hill-country house with a sit-out, three furnished rooms and a walled yard. The door
  opens, he walks out, and his jeep stands in the yard. At the bed he sleeps, which heals him and saves the game.
- A second house, by the arts and sports club, can be bought and lived in the same way.
- Other people drive about from the beginning: autos and jeeps with somebody at the controls, keeping left, slowing for bends, going round what
  stands in the way and sounding the horn. A stopped one can be taken; its driver gets out.
- Saved games (`save.json` in the player's folder), written safely; a damaged file is kept aside and never stops the game.
- On foot he jumps, climbs onto anything up to 2.1 m, goes over walls and railings, falls, lands heavily or rolls out of a running
  landing, and swims. Going over a bridge's side wall drops him into the river, which breaks the fall; he climbs out up the bank.
- Bridges have hip-height side walls.
- An overturned vehicle can be pushed back onto its wheels (F), with the person pushing it over.
- Steep roads hold no vehicle back: the jeep has its low range and the auto a slipped clutch for the last, steepest metres, and roads are
  no steeper than hill roads are built (20% on main roads, 30% on lanes, 35% on tracks).
- The driver's feet rest on the floor and work the pedals, and his eyes follow the road.
- The player looks like a man of the hills: a man's shoulders, chest and stance from every side, moustache, stubble, dark eyes.
- People move like people: new captured walk, jog, run and standing, relaxed hands, feet that stay in shape and on the ground, also on
  slopes and steps, and a body that turns to where it walks. The robotic look came from Unity guessing a different body for every clip.
- Birds are real: 119 recordings of 30 birds of these hills replace the generated calls, chosen by a schedule that keeps the
  outdoors mostly quiet, never repeats a recording within 8 minutes and never lets one bird go on and on.
- A breeze in the leaves that swells and falls, and crickets that drift in for under a minute every few minutes.
- The auto rickshaw sounds like a Bajaj: lever start, idle, pulling, coasting and switch-off are real recordings.
- Jeep sound from recordings instead of arithmetic: steady engine loops at idle, medium and hard-pulling speed, and one for
  coasting, mixed by the real engine speed and pedal, so every change up and down is heard. With it: a half-second start, a
  switch-off, gear lever, tyres, body rattle on bumps, a horn, and a duller sound from the driver's seat.
- Engines are started when the driver gets in (0.6 s of cranking, no power until then) and stop when the driver gets out.
- `Tools/audio/`: `moss_sfx.py` makes sound effects from written descriptions, `make_vehicle_sounds.py` cuts them for the game.
- Realism pass on Perinjamkutty: the playable area is now a 3.2 km x 2.9 km detailed region (`perinjamkutty`,
  1.55 m ground resolution) set inside the 11.0 km x 10.5 km `highrange` region, which is drawn as low-detail
  backdrop so every view ends in the real ridgelines.
- Satellite land cover (ESA WorldCover 2021) in the world data; it decides where forest, open land and settlement are.
- Photographed sky (HDRI) with the sun matched to it, three-colour sky light, aerial haze and film-style post-processing.
- Scanned PBR ground: leaf litter, wet earth with seedlings, grass and laterite, mixed by noise at several scales,
  with laterite road verges and cut slopes and wet-earth stream banks.
- Vegetation built in Blender from scanned leaves: three broadleaf trees, coconut palm and cardamom, each with
  two mesh LODs and a baked billboard; about 184,000 plants placed from land cover. Grass as terrain detail.
- A soft-top hill jeep modelled in Blender (right-hand drive, 15,500 triangles) replacing the placeholder box.
- Procedural houses with verandahs and shops with shutters on level pads along the roads (OpenStreetMap has only
  3 building footprints in this area, so positions are generated, not surveyed).
- Road junction pinning and junction surfaces, so roads meet at one height.
- Streams are held in by a low bank on both sides and the water surface is buried in it, so the shoreline is
  where ground meets water.
- First-person driver view and an improved third-person chase view (`V` to switch).
- Graphics settings (now in the menu, Settings > Graphics): Extra Low, Low, Medium, High, Ultra, or Auto. Auto starts from a level suited to the
  graphics chip, measures the frame rate and steps down until the game runs smoothly. The choice is remembered.
  Low and Extra Low use a lighter renderer without ambient occlusion.
- GPU instancing on all generated materials, so the terrain draws its trees in batches.
- `-idukki-shot <folder>` command-line switch: the game saves one screenshot per camera view and quits, for
  checking a build with nobody at the keyboard.
- Asset tools: `Tools/assets/fetch_polyhaven.py`, `make_foliage_textures.py`, `make_environment_data.py`,
  `Tools/blender/make_trees.py`, `make_jeep.py`, and `Tools/ci/build_windows.sh` for the GitHub build. Import rules by file name (`AssetImportRules`).
- Four public Unity skill repositories linked under the project skill as submodules, with `Tools/skills/update_skills.sh`
  and a rule in `CLAUDE.md` and `AGENTS.md` to update and load them before each day's work.
- Mouse (and right stick) camera: orbits the vehicle in third person, turns the driver's head in first person, the
  pointer is captured while driving, the camera settles back behind the vehicle when left alone, and it is pulled in
  front of anything between it and the vehicle.
- Roads: the ground beside a road is now shaped like earthworks, rising no steeper than 1 in 1 (a cutting) and
  falling no steeper than 1 in 1.5 (an embankment) from a verge's width beyond the tarmac, instead of whatever the
  blended terrain left there. The main road has paint: a broken white centre line and a solid line near each edge,
  stopping at junctions. Junction patches tilt to fit the roads arriving at them instead of lying level.
- Roads that meet: a road raised onto a bridge approach no longer leaves a step where the next road begins, and where
  two road surfaces overlap the lesser road takes the height of the greater.
- Junctions are built as one surface. Each road arriving at a junction is cut back to where its tarmac is clear of its
  neighbours', and the junction is the shape those road ends enclose, with its rim exactly on the end of every road
  strip, so there is nothing to overlap and nothing to step. Junctions a few metres apart on one road (a staggered
  crossroads) are one surface. 54 surfaces cover 59 of the 69 junctions; the 10 beside a bridge or culvert keep a round
  patch, which now takes its height from its own roads point by point instead of lying on one tilted plane. Points
  where overlapping road surfaces step by more than 15 cm: 103 of 386 before, 10 of about 730 now, at three places
  (see `docs/BACKLOG.md`). The rule is a test and is switched on (`RoadsThatMeetHaveNoStepBetweenThem`), with a second
  test that every road is paved along its whole length (`EveryRoadIsPavedAlongItsWholeLength`), so a junction can never
  leave a hole. A junction is tarmac if any road at it is, earth where two earth tracks meet.
- Code tests for the new road work, with no scene: a T-junction built as one surface meets every strip end and leaves
  nothing unpaved; fan heights; the round patch on its own roads; paint on a steep hairpin; exact ground cells; ground
  kept below a triangle of tarmac. 90 edit tests and 17 play tests in all.
- A side road that ends on another road stays level until it is off that road's tarmac, then takes its own slope
  (`RoadNetwork.LevelEndsOnTheRoadTheyJoin`). Before, it climbed from the main road's centre line and stood up to 43 cm
  proud of the main road's edge. Steps where road surfaces overlap: 10 of about 730 before, 5 of 749 now, at two places.
- The face under a junction's edge, where the ground falls away, is stone-textured instead of a sheet of tarmac.
- `docs/HANDOVER.md`: where the project stands, the next tasks with a check for each, and what goes wrong.
- `Tools/dev/shots.sh`: pictures from the real game (Linux player drawing on the CPU), with a time limit it can meet.
- `Idukki > World > List Scene`: writes every component of the generated scene with a sum of its settings to
  `Builds/scene-listing.txt`, so `diff` shows exactly what a change to the importer altered.
- `Tools/dev/check.sh`: one command for the whole check (import, edit tests, play tests) with a short summary, so every
  developer and agent checks a change the same way.
- `Idukki > Build > Capture Junctions`: pictures of the twelve largest junctions and every round patch, for review
  (`Builds/Previews/junction_NN.png`).
- Getting out and walking: `F` steps out beside the driver's door when the vehicle is nearly stopped and there is
  room, and gets back in when the door is within reach (a prompt shows the key). On foot the player walks at about
  5 km/h and runs at about 16 (`Shift`), jumps (`Space`), is stopped by slopes and steps a person could not climb, and
  is hurt by high falls but not by low ones. The view is first person, with a slight sway in step; footsteps are
  generated sound.
- The player has a body: a realistic adult built from the MakeHuman base (CC0) and moved by motion capture from the
  CMU database, not a cartoon figure. On foot the view is now over the shoulder by default (`V` switches to the
  player's own eyes) and the body walks and runs in step with the ground. At the wheel the driver sits on the
  right-hand seat holding the rim at nine and three, the hands go round with small steering corrections, and from the
  driver's own eyes the arms are on the wheel. How it is made, and the eleven mistakes that spoil such a figure,
  are in `docs/CHARACTERS.md`.
- Auto rickshaws. A three-wheeler built from the Bajaj RE's published figures (236 cc, 7.6 kW, 362 kg, 65 km/h; sources and
  every assumed number in `docs/VEHICLES.md`) and modelled in Blender: black body with the cream-yellow band, canvas hood,
  one steered wheel at the front, the driver in the middle behind a handlebar that turns with the wheel. One is parked a
  few steps up the road from the start and three wait at each of the four busiest junctions (13 in all).
- Any vehicle can be taken: walk up to its side and press `F`. The camera, the driver's body and hands, the sound, the
  speedometer and the gears all follow the vehicle the player is in; the one left behind stands with its engine off and its
  brakes on. Each vehicle describes its own cabin (`VehicleCabin`: seat, eyes, door side, what the hands hold).
- Speedometers with a working needle: on the jeep's dashboard and on the auto rickshaw's handlebar. They read the vehicle
  itself, as the HUD does.
- The driver's fingers close round the steering wheel's rim or the handlebar's grips, and open again on foot.
- Birds heard: 26 kinds of the hill country (koel, barbets, crows, myna, bulbuls, magpie-robin, Malabar whistling thrush,
  dove, coucal, tailorbird, sunbird, parakeet, kingfisher, cuckoos, babbler, drongo, lapwing, junglefowl, peafowl, hornbill,
  kite, serpent eagle) call from the trees and the sky around the player, one every few seconds, never the same bird twice
  running, on the Nature volume slider. Each call is a recipe played by arithmetic (`BirdCalls`), written from descriptions
  of the real call and checked by measurement; nobody has listened to them yet.
- Birds seen: Brahminy kites and a serpent eagle circle overhead on still wings; parties of crows, mynas, cattle egrets and
  parakeets cross the sky at tree-top height, each at its own speed and wing-beat (`BirdLife`). One bird model, built in
  Blender, sized and coloured per species.
- People. A driver waits beside the first auto of every stand, a man walks the road past each stand and back, and
  shopkeepers stand at the doors of the shops in the middle of the village (17 people). They turn to the player when he
  comes near on foot, and answer when spoken to (`E`): what they say appears as a subtitle, in Malayalam written in Latin
  letters with the meaning in English underneath. They are told apart by shirt, trousers, skin and height, dyed from the
  one character's clothes; faces and builds are still all the same.
- Character tests: in every animation the skin must stay on the skeleton and inside its culling box, and the figure
  must stay a person's size; play tests check the walking body's proportions and the driver's seat and hands.
- `-idukki-shot` also saves the driver seen through the windscreen and the player face on.
- Controls are grouped by situation (at the wheel, on foot, anywhere): only the right set is live, the same key may do
  different things in the two, and the Controls page lists them under those headings.
- Play tests (`Tests/Play`): the real scene running with simulated keys. The jeep must rest on its wheels, drive and
  change gear, steer, stop on the handbrake; Esc must pause and resume; a nine-metre drop must hurt and ordinary driving
  must not. GitHub runs them before building.
- Picture check: the standard views are compared with approved pictures in `Game/TestData/ApprovedPictures`; a black,
  washed-out, magenta or unrecognisable render stops the build. `PreviewCapture.ApprovePictures` records a new look.
- Driving HUD (UI Toolkit, replaces the debug text): a round minimap bottom left that turns with the view and zooms
  out with speed, drawn from a map picture the importer bakes from the same roads, water, buildings, land cover and
  relief as the world; the nearest place and height above sea level; speed, gear and revs bottom right.
- Health: a sudden change of speed (a crash, a hard landing) hurts in proportion to how sudden it was; ordinary braking
  and cornering never do. Health returns slowly to half. At zero the player is knocked out and put back where they
  were last driving normally. The screen edge flashes red on a knock and stays red while health is low.
- Steering wheel on the right in the cabin, on a raked column, turning with the front wheels through a 15:1 steering
  box. Keyboard steering now winds on at the rate hands turn a wheel instead of snapping to full lock.
- Pause menu and settings, built with UI Toolkit: `Esc` (or Start on a gamepad) pauses the world and opens Resume,
  Settings and Quit (with a confirmation). A gear icon in the top right corner shows where the menu is. Settings has
  Graphics (Auto or one of five levels with the measured frame rate, full screen, show frame rate), Controls (mouse
  sensitivity, invert, and every driving key with a second key each; pressing a key that is already used swaps the
  two) and Sound (four volume sliders). Every change applies and saves at once.
- All input is defined in one place (`GameControls`); the `F2` panel, the on-screen key hints and "Esc quits" are gone.
- Vehicle sound generated in code (`VehicleSoundSynth`): a four-cylinder diesel with one combustion pulse per firing,
  tyre roar, wind, tyre squeal and a two-tone horn (`H`), driven by engine speed, pedal, road speed and slip. One Audio
  Mixer with Music, SFX, Ambience, Voice and UI groups; the volume sliders move the groups. Menu click sound.
  `AudioAssets.RenderVehiclePreview` writes the sound to a WAV file for checking without running the game.
- The engine revs against a slipping clutch when pulling away, as a driver does.
- The jeep is driven by the real Mahindra Major's figures (`VehicleSpec`, sources in `docs/VEHICLES.md`): 63 hp and
  176.5 Nm diesel torque curve, five gears with automatic changes, 3.73 axle, 1310 kg, 235/75 R15 tyres, air and rolling
  resistance, engine braking. Top speed and acceleration now come from those figures (about 109 km/h, 0-60 km/h in
  about 9 s on the level) instead of a speed limit. Six tests hold it to the published power, torque and top speed.
- Real water crossings: wherever a road passes over a river or stream (found from the map geometry, 14 in the playable
  area) the deck is lifted clear of the water with gentle approaches, the channel stays open underneath, and a concrete
  deck slab, parapets, abutments and (on river spans) piers are built, with collision. Stream crossings are culvert
  bridges with lower parapets. Tests check that every crossing has a bridge, an open channel and a deck above the water.
- Automated tests (`Game/Assets/_Project/Tests/Editor`, Unity Test Framework): terrain carving code, and the rules the
  generated world must obey (water never uphill and level across, roads on the ground and level across, buildings on
  level ground, the jeep starts on a road, no plant on a road, ground-layer limit). Eighteen tests in all. The GitHub build runs them after
  the world import and builds no game if one fails (decision 0003).
- `Idukki > Build > Capture Tour`: twenty review screenshots around the start.
- God mode flies on three independent axes with no ceiling: mouse look without holding a button, straight up and down
  in world space, mouse wheel for speed (1 to 20,000 m/s), position and speed shown on screen.
- The game starts full screen at the display's resolution; `F11` switches between full screen and a window.
- Owner's direction recorded in `docs/decisions/0002-direction-from-owner.md`.

### Changed
- **A changed movement no longer needs the world imported again**: the character's animator is made again in place and keeps its
  identity (it was deleted and made anew, which left every scene pointing at nothing until the next import). `CharacterPreview.Clips`
  now plays each clip as the game does, shows licensed clips beside ours, draws the water line and prints the height of his head; a
  look at a clip went from 55 minutes to one.
- **The police and their levels are switched off** (the owner, 2026-12-29: "star levels and all not required... police also not
  required right now"). They stay built and tested: `Rules/Features.Police` is the one switch, the world is built with the law
  asleep, and the play tests wake it for themselves.
- **In water he is no longer held where he is** (the owner: "when I enter the water I'm stuck, very hard to move"). Measured in the
  river by his house: a side stream runs there at 1.2 to 1.7 m/s and he swam at 0.9, so he made no way against it. He now swims as a
  strong swimmer does (1.3 m/s easy, 2.0 all out; was 0.9 and 1.6), and against a current he swims harder without being told, so
  the same place is passed at 0.6 m/s on an easy stroke. Diving (hold the dive key) and coming up were measured there and work.
- The player is a new man (decision 0008): the body in a boxer of the Microsoft Rocketbox library (MIT), with Kerala brown skin, black hair and dark eyes; the library's own half-sleeve shirt, fitted to him, light blue; our mundu and chappals. He is whole under his clothes, so shirt and mundu can come off. He walks, runs and stands with the library's own movements, made for his skeleton.
- He starts with the mundu let down, the shirt hanging over it; it is folded up when he runs, jumps, climbs or swims, and never let down by itself. The other shirts in the shop are the same cloth in other colours.
- A bird that has just taken wing is asked for the height it has climbed so far, not for the full 5 m (a test that failed by chance).
- GitHub builds the game first and uploads it at once; the tests then run on the same world, without building it again, and a failed test no longer holds the game back (owner, 2026-12-29).
- Unity 6.7 LTS (6000.7.1f1), and from now on always the latest stable one. A warning in our own code stops the build; six packages nothing used are gone; GitHub's steps run on their current versions.
- The game is smaller: 4.1 GB became 2.5 GB when the world was no longer stored a second time in glued copies; on top of it directions and colours of all roads, walls and houses take 8 bits instead of 32, and the painted ground is packed.
- The game is stored once, not twice: static batching, which kept a second, glued copy of every road, house and shop (4.07 of 7.8 GB before packing), is off. The picture is the same.
- Up steep roads every vehicle, the other traffic too, pulls 30% harder and goes 20% faster or more. At full throttle the jeep is never slower than 40 km/h and the auto never slower than 35, however steep. It comes in between a 5% and a 9% grade; the level, gentle slopes and downhill are as before.
- The urumi is made anew: one blade of real spring steel instead of four short whips, moved only by the hand and physics; proper circular strokes, a leaping turn, and a figure-eight whirl while the
  button is held. The steel itself cuts, not an invisible zone.
- The graphics level now holds for every square of the world as it loads. Before, squares arrived with the richest setting, so all levels drew trees to five kilometres and full grass.
- Standing still, the player no longer turns with the camera: look all the way round him and see his face.
- The urumi is no longer seen round his waist when it is put away.
- Idukki district stands in front in the menu and the documents, not one village.
- The world is built on all processor cores (same result to the millimetre).
- Boulders are drawn from shapes the whole world shares; the game is much smaller and lighter on graphics memory.
- GitHub runs the tests and builds the game on two machines at once, and uses the last world again only when nothing it depends on has changed (checked down to the importer's compiled code).
- Junctions are laid as one smooth sheet of tar with rounded corners; bends are curves, not corners; hairpins are wide enough to drive; the tar is a new scan, dark and even.
- Shade is brighter, as under a tropical sky; woods no longer turn black.
- The world importer, one method of about 310 lines with several statements to a line, is now one short list of steps, each a class
  of its own (`RoadPlanner`, `GroundShaper`, `TerrainBuilder`, `RoadAndWaterBuilder`, `VegetationPlanter`,
  `BackdropBuilder`, `ScenePopulator`, `AutoStands`) sharing one `WorldBuild`. The world it builds is unchanged: same
  fingerprint, and no difference in any of the scene's 7,095 components.
- The former 11 km `perinjamkutty` world data moved to `WorldData/highrange` (1025 heightmap);
  `WorldData/perinjamkutty` is the new detailed area, bbox `9.887,77.069,9.913,77.098`.
- `build_world_data.py` accepts several OpenStreetMap extracts, a land-cover raster, and keeps only ways that
  enter the bbox.
- The world importer needs a graphics device (it bakes tree billboards); on a machine without a GPU run it under
  `xvfb-run` with software OpenGL.
- Importer output (terrain, meshes, materials, prefabs, scene) is not committed; it is rebuilt from `WorldData`.
- Windows builds use DirectX 11 only and Linux builds OpenGL only (one graphics API per platform).
- Shorter builds with an unchanged picture: render features the game does not have are switched off so their shader
  variants are not compiled (additional-light shadows, light cookies, mixed lighting, reflection-probe blending,
  terrain holes, LOD cross-fade, lightmap modes, unused fog modes), and the terrain shader for a fifth ground layer is
  left out. Editor screenshots before and after match. `-idukki-strict` builds report any missing shader variant.
- The GitHub build caches the generated world and skips documentation-only pushes.
- The GitHub build runs on every push to `main` as well as on demand and uploads `Builds/Windows`. It activates
  Unity Personal with the account's sign-in (secrets `UNITY_EMAIL`, `UNITY_PASSWORD`); no licence file is needed.

### Fixed
- **The birds test failed on a sound build whenever a kingfisher was in the air** (backlog N17, GitHub run 52679023789): it asked every
  bird for 5 m over the ground, and the kingfisher is made to follow the water at 2.5 to 6 m. The test now asks each bird for 5 m or
  the least its own kind flies at, whichever is lower. The bird was right; nothing in the game changed.
- **The folded mundu, as the owner described it (2026-12-30).** Behind, the lifted half now comes up to the waist, level with the cloth
  it lies on, and in front it sits a little lower where it is tucked (it was the other way round: tucked high in front and sagging to
  the seat behind, lumpy from behind). The hem's kara is no longer a line across his back: it shows in front, with the kara going
  down the front. The mundu is tied 3 cm higher, let down or folded: from behind, with the shirt off, the band of the boxer showed
  over it. The film has the views from behind and from the side (`mundu_behind`, `mundu_beside`).
- **From the driver's seat of the jeep one looked into his own shirt** (every build since the new man). The eye of that view was set
  for the old body, 10 cm behind where he is sat; it is now 4 cm ahead of it, as in the auto, where the view was right.
- **People on benches sit on them at any size.** Everybody was sat with his feet on the floor whatever his size, so the tall floated
  3 cm over the bench and the short sank up to 5 cm into it (the nearest sitter stood at the very edge of what the test allows and
  went over it). Each is now sat by the underside of his pelvis, by his own size (rule `Rules/People/Sitting`), and his feet go to
  the floor without pulling his hips down.
- **The jeep was held for good below a ledge of rock on the off-road track** (355 m along: a standing start on a 31% climb with the
  front wheels at the foot of a 27 cm ledge; GitHub's play tests were red for it once, green the time before). First gear's low range
  came in only by the slope the whole vehicle stands on, and a ledge under one axle is steeper than that: full pedal, wheels gripping,
  0.1 km/h, for as long as one liked. A driver held like that takes low range himself: rule `Rules/Vehicles/LowRangeLever` (pedal
  down, standing, wheels not spinning, hand brake off, for 0.7 s; let go above 8 km/h or when the pedal comes up), five code tests,
  one line of glue. From that start it was held 10 times of 10 before and 0 of 5 after. For the auto and the bus the same rule is the
  driver slipping the clutch. Nothing changes while a vehicle is moving.
- **His clothes, taken off and put on (faults seen in the first film of the H and J keys, 2026-12-30).** With the shirt off and the
  mundu let down one saw through him at the waist: the let-down mundu is cut away under a shirt, and that was the part shown. There
  is now a whole mundu for a bare chest (`MunduBare`; rule `Shown.MunduDownBare`). The shirt had two small holes beside the buttons
  (faces the library's picture shows as skin colour, shut in by shirt on every side: they are shirt now). With the shirt on and the
  mundu off the boxer came through the shirt's tail: the part of the boxer wholly behind the tail is a part of its own, hidden under a
  shirt (`BoxerTop`; rule `Shown.HipsUnderShirt`); the tail and the band of mundu under it follow his own skin bone for bone; the
  shirt's cloth may sink in 3 mm, not 12; and the shirt's cloth is twice as fine, so it runs round his hip and not straight through it.
  The film has near views of every state of dress (`clothes_near`, `clothes_near_right`, `clothes_bare`).
- The breeze's loudness was set to "not a number" 348 times in every round of play tests (the engine's noise goes a hair under zero
  now and then, and a power of that is no number). It is held between 0 and 1 first.
- GitHub now keeps the pictures that tests take of a fault (`look_*.png`) with the logs of the tests; the message of a failed round
  said they were there and they were not.
- The approved picture of the driver's view was still the old jeep's; it is now the Mahindra Major's cabin, so the picture check passes again.
- The GitHub build of Unity 6.7 aborted at start ("Failed to initialise UDS client"): the build container now gets 4 GB of shared memory.
- Flicker: blades of grass, leaves and the ribs of shutters are thinner than a point of the picture and jumped there and back as one moved, on every graphics level. The picture is now smoothed over time; measured, 97% less (`Tests/Play/FlickerPlayTests`).
- Streams come out of the ground at their springs; before, 493 of them began as a white sheet cut off square.
- Somebody standing at the door no longer keeps the driver in his seat: he gets out beside him.
- The gorge under the Idukki arch was filled by the coarse sheet of the far hills (the smooth green lawn there). That sheet now lies under the lowest ground near each of its points.
- Drivers get round turns of more than a right angle: they swing out first and, if that is not enough, go back a little and on. Before, they ended off the road.
- The bench at the barber's is as high as a bench.
- The off-road track no longer crosses itself: the way down keeps clear of the way up, and where it leaves a road no earth lies on the tar.
- The urumi's whirl opens and stays open from every start, whatever stroke came before it.
- The urumi's whirl opens from every start; from some it used to wind itself round him and stay there.
- Set down somewhere (waking at home, getting up), his body faces that way at once.
- A vehicle the player had driven was brought a second time by its square of the world whenever that square was loaded again: two autos stood inside each other at the stand. A vehicle he has taken is now left out when its square comes back.
- Tarmac turned to streaks at junctions far from Perinjamkutty: texture coordinates are no longer stored at half precision.
- Auto drivers wear khaki.
- Steps on tarmac sounded like concrete in every square of the world but one.
- A build that Unity counted errors in was reported as good (a full disk left a player that could not start).
- The gearbox no longer hunts between first and second on a climb: a gear is taken only if it still pulls after the speed lost in the change.
- The jeep's body no longer carries a second, fixed steering wheel and column pointing at the driver, and no driver's legs go through a floor.
- On a slow PC one slow frame could ask for 16 physics steps and make the next frame slower still. Physics now takes at
  most 5 steps a frame (Maximum Allowed Timestep 0.1 s); below 10 frames a second the game slows down instead of stalling.
- Four components with no script behind them, left in the default volume profile by Unity's project template, are removed.
- People are moved through a kinematic Rigidbody; before, each step of a walker moved a "static" collider.
- Earth showed through the tarmac: at 3,932 of 218,080 points measured across every road strip (up to half a metre, mostly
  on gradients and bends) and at 611 of 25,014 points on junctions (up to 0.95 m). The ground was cut to the height of
  the nearest road sample, so on a hill it stood above the tarmac on the downhill side of each one. The ground under a
  road now follows the tarmac's own slope between samples, the ground under a junction is cut cell by cell from the
  junction's real surface, and a last pass lays every strip and junction over the terrain point by point and lowers
  whatever still comes within 4 cm. Both counts are now zero and are tests (`NoGroundShowsThroughARoad`,
  `NoGroundShowsThroughAJunction`). Found by eye in the new junction pictures; the old test looked only at the centre
  line and allowed 35 cm.
- Road paint sank up to 6 cm into the tarmac, or stood above it, on steep bends. A road strip between two samples is two
  flat triangles folded along a diagonal, and on a bend the fold is not where a straight blend of the two heights puts
  it. Paint now takes its height from the triangle it lies on and is split where it crosses the fold.
- A vehicle that had stood for a while did not move for seconds after the driver pulled away: its body had gone to sleep
  and torque at the wheels does not wake it. Found by the auto rickshaw's play test.
- Small, light wheels locked and spun at random above 20 km/h and braked the vehicle to a stop (too few wheel-physics steps
  at speed). Each vehicle can now ask for more (`VehicleController._wheelSubsteps`).
- Driving input is sampled once per frame and held, instead of being read inside the physics step where the editor
  could return nothing. Found by the first play test.
- Saved key bindings now survive a restart (they were stored against ids that change every run). Found by a test.
- Ground standing on roads: bridge decks could sit up to 0.9 m under the terrain, and ground shaped for one road, a
  bank or a building pad could rise onto a neighbouring road. A final pass now cuts everything on a road down to just
  below its surface, and carve stamps from different roads resolve to the lower one. Found by the new world-rule tests.
- Editor previews were saved from a linear HDR target and so looked far darker and harsher than the game; the look
  had been tuned against them and the real game came out washed and over-bright. Previews now use an sRGB target,
  exposure, contrast and sky light were retuned, and a Linux build's own screenshot matches the editor preview.
- Everything outside direct sunlight rendered black: a scene that was never baked has no ambient light. Sky
  light is now a gradient that needs no bake, re-applied on load by `EnvironmentLighting`.
- Camera and god mode read the height of the wrong terrain when two terrains are loaded (`Ground` helper).

### Removed
- Placeholder box jeep and grey-box buildings.

## [0.1.0] - 2026-12-26 - "Real Ground"

### Added
- A large map of the whole world (`M`): names of places, roads and rivers, his house, houses for sale, his vehicle. Drag, zoom, and click to mark a spot:
  the way there by road is drawn on it and on the small map.
- Unity 6.3 LTS project on the Universal Render Pipeline with the Input System.
- World data pipeline (`Tools/geo/build_world_data.py`): Copernicus DEM GLO-30 elevation and OpenStreetMap
  roads, waterways, buildings and places converted to engine-neutral data in local metres.
- First region `perinjamkutty` (4,167 m x 5,750 m, 531 m to 1,073 m above sea level).
- World importer (`Idukki > World > Import Perinjamkutty`): terrain from real elevation, roads carved into the
  terrain with drivable road meshes, river and stream meshes, placeholder buildings on real footprints, named places.
- Rivers and streams ordered high to low with a level that never rises downstream, in a carved bed.
- Four-wheel-drive vehicle physics on WheelColliders with keyboard and gamepad input (placeholder jeep model).
- Chase camera, development HUD (speed, altitude, nearest place) and god mode free-fly camera (`F1`).
- Build entry points for Windows and Linux, and still-preview capture for reviewing changes without running the game.
- Project documentation, standards, decision records and the in-repo agent skill.
