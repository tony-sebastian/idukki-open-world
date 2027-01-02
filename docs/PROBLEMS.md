# Problems met, their causes and their fixes

The project's memory of what went wrong. The owner's rule (2026-12-30): every fault that is found and fixed is written down here,
with what was seen, the root cause, the fix and what now stops it coming back, so that the next person or agent knows at the start
what may happen and does not lose the same hours again.

## How this record is used (binding, `CLAUDE.md` rule 9)

1. **At the start of work**, read "Know before you start" below for the area you are about to touch. It is short on purpose.
2. **When something goes wrong**, search this file first (`grep -n -i "<a word of what you see>" docs/PROBLEMS.md`) before looking
   for the cause yourself. If it is here, apply the fix that is written.
3. **When a fault is fixed**, its entry is written in the same change as the fix. A fix without an entry is not finished.
4. **Every entry ends in a guard**: a test, a check in a script, or a rule in a standard or in the project skill that stops the fault
   before it happens. "Be careful" is not a guard. If no guard can be built yet, the entry says so and stays marked **open**.
5. **If a fault comes back**, the guard was wrong: fix the guard, and add to the old entry what was learned (do not write a second one).
6. A line is added to "Know before you start" whenever an entry would change how work on that area should begin.

An entry has: **Seen** (what showed, in the words someone would search for), **Cause** (the root, not the symptom), **Fix**,
**Guard**, and **Where** (files, commit or decision). Newest entries are at the top of their area.

## Know before you start

**Any movement (clip) for a person**
- **Read `docs/ANIMATION.md` first.** See it really done, read that film picture by picture, say back what was understood, then build (P-0034).
- Cloth in it, or anything lying over anything: the layers test before he sees it (P-0038). His hips must stand where the cloth was made.
- Look at the clip alone first: the quick preview, 40 s (P-0007). Never judge a clip first inside the running game.
- If the game turns or lifts his body by a rule (dive, swim, flip), the clip must not do the same: take only frames that do not
  turn, and tell the rule how the pose lies (P-0001).
- A turn that belongs to a pose is added only as far as that pose is shown (P-0003).
- Whatever starts a movement must also be stepped when it ends: a rule that is only called "while X" never hears that X is over (P-0002).
- Unity's clip `heightOffset` counts downward: a negative number lifts him (P-0008).
- A licensed (Mixamo) file is never committed plainly; lock it (`Tools/dev/licensed.sh lock`) before the commit (P-0010).

**Anything modelled after the real world**
- **Reference pictures first, never a guess** (the owner's rule, 2026-12-30; project skill, "Model from pictures"). The first
  saree was laid from a description and left her front open (P-0028).

**People (the village's men and women)**
- **A body first, whole and closed; then each piece on it, one at a time** (the owner, 2026-12-30): body, inners (women: bra
  and brief; men: a boxer only), then each garment as its own piece. Nothing under clothes is taken away. Each piece is rated
  by us and goes forward only at 95 in 100, with what the rating rests on said; it is looked at close
  (`IDUKKI_LOOK="height,span"`) and alone (`IDUKKI_UPTO=body|inners|pavada|blouse`), and `garments.through` must report
  nothing (P-0031, P-0032).
- A person on the library's body keeps every garment as a part and switches off what he has not on. Look for parts with
  `GetComponentsInChildren<SkinnedMeshRenderer>(true)` (P-0021).
- A bone's own scale does not last: the Animator puts it back. A change of build goes into the mesh (its bind poses), as
  `PeopleFactory.Widen` does (P-0022).
- The quick look at the men is `CharacterPreview.Men`, at the women `CharacterPreview.Women` (40 s each, `Builds/Previews/people_*.png`).
- **What the game moves by itself (Unity's `Cloth`) is tested in the running game** (P-0070): `ClothesInPlay.Begin`, `-idukki-clothes`. One layer of cloth in a
  place, never two (P-0071). Skin under cloth is not drawn on the player.
- **Something comes through a garment: ask first why what lies under it is drawn at all** (P-0124). What nobody can see now is left out by the rule `Shown`, and never pressed in spot by spot.
- **The layers test, always** (P-0038, rule 13): every layer in its own test colour, all that is worn, eight sides, in Unity.
- **Before any garment: P-0031, the five steps against skin showing through.** Never let cloth out to hide a hole; never even the
  cloth's weights without the body's.
- Cloth sewn from a body's own surface sinks under whatever stands out of that body. Let it out over the skin and over the garment
  under it, and take the skin under it away generously (P-0024).
- A garment that lies under another (a pavada under a saree) is laid inside it and marked `laid`, so that the letting-out leaves
  it alone (P-0026). Look for a shoulder from just above it, never from over the head (same entry).
- A library body is one mesh: what looks like a garment on it is painted surface. Count the pieces before cutting (P-0025).
- A person who needs a MakeHuman suit (the police: shirt, trousers) cannot be made on the library's body yet: the stage refuses.

**Water**
- "Is there water under him" is not enough: something solid may lie between him and the water (jetty, bridge) (P-0004).
- The test tank has water to swim in and no surface to see; a film from above needs a sheet (P-0005).

**Gameplay code (rules and glue)**
- A new `if` in a listed component fails `ArchitectureTests`. Put the decision in the rule and make one call (P-0009).
- An allocation test must call the code once before it measures (P-0011).

**This workspace (cloud Linux, no graphics card)**
- `gh api` answers in one line of many thousand characters. Never print it or `grep` it: ask for the fields with `--jq`, or use
  `gh run view --json`.
- Everything started in the background dies when the reply ends. Keep the turn open while Unity runs (P-0012).
- One Unity at a time. `/tmp/u.sh` answers `UNITY WAS RUNNING` and does nothing if the last one has not ended: wait for it (P-0013).
- The built game draws at about 0.4 frames a second here: its self-photographs may never finish. Use editor previews and the film (P-0014).
- Never change C#, shaders or assets under `Game/` while an editor run is going.

**GitHub build**
- **After a push nobody waits** (the owner's rule, 2026-12-30): schedule one look at the pipeline about 30 minutes later and go on
  with the backlog.
- A push stops an older build that is still running, never a running test round (P-0023). **So pushes closer together than one
  build (about 35 minutes) leave nobody a game to download:** commit as often as the work is whole, push at the pipeline check,
  and sooner only when the owner asks for a build. A secret added after a build started
  needs a new push or a new run (P-0015).
- A Linux build here changes `Game/ProjectSettings`: restore it before the commit (P-0016).

**Tests**
- **The owner's rule (2026-12-30, 17:09): play tests are written here and run on GitHub, not in this workspace.** Here: the code
  tests (2 minutes; they also prove that everything compiles, which the downloadable game needs) and a picture or film of what was
  changed. A play test is run here only to find the cause of one that failed on GitHub, and then that one alone.
- A test's number must come from the thing's own design figure, not from a guess (P-0017).

**Getting files from a site that needs the owner's login**
- A download made in the cloud browser stays on that server. What works: the owner exports his own cookie file, and only that
  site's lines are used by a script here (P-0018).

## Movements and characters

### P-0099 A police jeep stood on the way for good and no other was sent; so did stuck traffic (2027-01-01)
- **Seen:** `ThePoliceComeByJeepTakeHimInAndGiveUpWhenHeHides` on GitHub: for 100 seconds the jeep went forward, back and forward again 183 m from him.
- **Cause:** who backs off begins his count of being stuck anew, and he backs off after 9 seconds at the latest. A patrol is replaced after 12, other traffic after longer still: never.
- **Fix:** what counts is the time since he was last further along than ever (`Patience.NowhereFor`). A patrol given up before his eyes does not vanish; it drives on.
- **Guard:** `BackingOffAndTryingAgainAtTheSamePlaceIsNotGettingOn`. The traffic's log line now names what stands before the driver.

### P-0151 "Clean", and Unity would not compile it (2027-01-02, found before it was pushed)
- **Seen:** the rules moved into the package; every check said "clean", and the import stopped with nine errors about static tables (UAL0010, UAL0013).
- **Cause:** Unity's own compiler settings of an assembly stand in the `csc.rsp` beside it. The new one had none of the two exceptions that the rules had; our check compiles the rules without Unity's analysers and could not see it.
- **Fix:** the same settings. **Guard:** `ArchitectureTests.EveryAssemblyOfOursTakesAWarningForAnError` looks at the settings of every assembly.

### P-0153 Every machine built the world again though it lay ready (2027-01-02, from the lists that part 4b of the refactor writes)
- **Seen:** the log named the files: `.meta` of pictures, other ones on Linux, Windows, Mac and iPhone. Each build gave five minutes to it.
- **Cause:** the world is known by a sum over its files. When Unity imports a picture for a platform it writes that platform's line into the picture's settings, so the sum was different on every machine.
- **Fix:** what a platform does with a picture is left out of the sum (`WorldSignature.WithoutPlatforms`). **Guard:** `WhatAPlatformDoesWithAPictureIsNoOtherWorld`; the build prints which settings Unity wrote anew, so that the next cause has a name.

### P-0152 Two play tests that fail once in a while (round of `4f15d32`, 2027-01-02; both passed in the next, `8b312ef`) 
- **Seen:** the third stroke of the urumi did not reach the man behind him; the police jeep stood behind a walker at the stand when its minute was over.
- **Cause, the urumi:** the blade goes all the way round, and the man wounded by the first stroke was sometimes still within its reach. Cut once more, he frightened the one behind, who ran before the steel came to him.
- **Cause, the jeep: a fault of the game.** People jump aside for a vehicle that *comes*. For one that *stands* before them and wants to go on they did nothing: it hooted, backed off after nine seconds, came again and stood before the same man, for minutes.
- **Fix:** the test takes the wounded man away first. Whoever is hooted at by a driver who cannot get on makes room, a few steps to the side he is on (`ISomebody.MakeRoom`); not who sits or lies there.
- **Guard:** play test `WhoIsHootedAtMakesRoomToTheSideHeIsOn`; neither test was loosened. Tried again with it: people who jump aside, who are run into, who sit in a vehicle.

### P-0128 Trees drawn by ourselves stood in the light where they had been in shadow (2027-01-02, seen before it was pushed)
- **Seen:** old and new drawing side by side in one run: a silver oak 70 m off was dark before and light now.
- **Cause:** which trees throw a shadow was asked by their distance, 60 m and something. The engine's shadow range is told **straight ahead**: at the corners of the picture it is 92 m. And a shadow is as long as the sun is low.
- **Fix:** rule `ThrownShadow`: the range out to the corners, and the shadow followed along the light down to the ground.
- **Guard:** `ThrownShadowTests`. **Whatever is drawn in a new way is shown beside the old in the same run, from four sides, and every difference is explained.** And look where the eye stands: the first pictures were taken inside his house and proved nothing.

### P-0129 `HisClothesMoveInTheWindAndStayOnHim` failed on GitHub (2027-01-02, `193ab38`)
- **Cause:** since P-0125 clothes are no cloth while nobody sees them, and the camera of the play tests sees nothing (P-0069). The test found no cloth to look at; the clothes themselves were well.
- **Not enough:** a camera that sees him. The play tests have no graphics at all, nothing is ever "visible" there (`b04ec23` failed the same way).
- **Fix, guard:** cloth also stays on where it is asked for although unseen (`updateWhenOffscreen`), which is what the test does.

### P-0130 `PeopleWalkTurnToThePlayerAndAnswerWhenSpokenTo`: "takes no notice of somebody nine metres off" failed once (2027-01-02, `ab99e30`)
- **Cause:** the player was put nine metres beside the walker, who then walked for seven seconds; where his road bends he came up to the player and rightly noticed him. Which walker is the nearest hangs on the hour.
- **Fix, guard:** the player is put nine metres beside him again right before the question. A distance that a test speaks of is made in the moment it is asked for.

### P-0131 The view from above would have shown trees he does not see (2027-01-02, found before it was sent to him)
- **Cause:** trees and stones that we draw ourselves are chosen for each eye by where it looks; the view from above lends itself his eye's view (`cullingMatrix`), which the engine heeds and we did not. And it did so at its own turn, too late for what is chosen before it.
- **Fix:** they ask `cullingMatrix`; the view from above sets it before any eye's turn (`beginContextRendering`); for an eye without depth the size in the picture is reckoned as on a map.
- **Guard:** rule in `docs/standards/CODING.md`: what we draw ourselves asks `eye.cullingMatrix`, never the eye's own place and angle.

### P-0132 The picture stood still for 2.1 seconds when Auto went from High to Medium (the owner's recording, 2027-01-02)
- **Cause:** High had two steps of shadows, Medium one. With one step URP uses other programs for every surface (`_MAIN_LIGHT_SHADOWS` in place of `_MAIN_LIGHT_SHADOWS_CASCADE`), and all were built in the first picture. Found by changing one part of the
  level at a time here: shadow steps 16 s (this workspace), and nothing else above an ordinary picture: reach, size of the shadow picture, points for an edge, sharpness, glow, trees, detail.
- **Not the way:** building the programs beforehand (`GraphicsStateCollection`): tried, all 63 built, and the change stood still as long. Not understood, so not taken.
- **Fix:** every level has two steps at least. **Still open:** his phone draws with Vulkan, where the points for an edge (4 on High, 2 on Medium) belong to a program as well; that cannot be tried here. His next recording tells.
- **Guard:** `NoChangeOfLevelHasAllSurfacesBuiltAnew`.

### P-0141 Roads, the river and blocks of trees were drawn behind him (the owner, 2027-01-02, 13:41, in the view from above; 47 % on High by the river in his video)
- **Cause:** a road, its shoulder, its paint and a river were each one object from end to end of a square of 2 km. And a cell of far forest is 128 m wide: one behind him is outside no single side
  of his view, for they all meet where he stands, so the usual question (six sides) lets it pass. On High these cards begin nearer to him than on Ultra, that is why he saw more there.
- **Fix:** `InPieces`: strips are made whole and cut between two rows into pieces of at most 130 m, light and picture running on; what one drives on stays whole. The far forest is also asked whether its
  cell touches the box round all he sees (`FarTrees.RoomOf`).
- **Measured after it:** in the yard, 300 m, High: 17, 5 and 10 % outside his view in three directions. What is left lies beside his view, half in a cell that he sees.
- **Gain, honestly:** up to 110,000 triangles a square no longer drawn whole; the cards behind him were a few thousand triangles.
- **Tried again after it:** all world tests (level across, downhill, no holes, no steps); first cut wrongly in the middle of a row, which three of them caught.
- **Guard:** `InPiecesTests`.

### P-0149 Auto went down a level though the Mac ran at 36 pictures a second, and froze for it (the owner, 2027-01-02, 18:56; his recording of 18:38)
- **Seen:** at 0:13 one picture of 668 ms; at 0:17 Medium became Low with one picture of 823 ms and one of 342.
- **Cause:** the pace was the mean of three seconds, and one picture that hung pulled it under thirty. The change itself set everything at once, and Low draws with another renderer, for which the chip builds the program of every surface
  anew the first time. What the 668 ms were is not known: nothing was logged.
- **Fix:** a picture that took more than four times the usual does not count, unless they all do; `LevelEase`: distances and detail go over in 24 small steps, what is switched is switched at the end; both renderers are used behind the game's
  name at the start. The programs of Metal cannot be looked at here: whether the last is gone is seen in his next recording from the Mac.
- **Found beside it:** the view from above could not count on a Mac and wrote an error each second (the order of the colours in its picture).
- **Guard:** `OnePictureThatHungSaysNothingAboutTheDevice`, `AutoGoesOverToAnotherLevelLittleByLittle`.

### P-0150 Coming out of the water he dropped and jerked (the owner, 2027-01-02, 18:56: "right now it's very some breakings")
- **Cause:** swimming he lies with his soles a metre under the surface; he was stood up as soon as the ground was within 0.3 m of them, fell those 0.3 m, was then too deep to stand and floated again.
- **Fix:** `Footing`: from 2.1 m of water on he comes upright and his legs sink; he walks when his soles are on the ground and it bears him. The movement goes over in 0.45 s.
- **Tried:** eight times at the pool of Thenurava, standing and running, in and out: at most 3 cm of height from picture to picture, in the order swim, tread, walk.
- **Tried again after it:** floating still, diving, the current, swimming at full depth (code tests); the leap off a bridge with a railing (he climbs it).
- **Guard:** `OutOfTheWaterHeSwimsTreadsTouchesAndWalksWithoutABreak`, on three slopes.

### P-0148 Jackfruit and coconuts with slits one could see through (found on looking at the pepper vine, 2027-01-02)
- **Cause:** a fruit takes its colour from one spot of the leaf sheet, a place in the field of the teak; since the sprays were drawn anew (P-0085) there is air between the leaves at just that spot.
- **Fix:** the spot lies in the middle of a whole leaf, a yellow-green one. **Tried again after it:** jackfruit and coconut beside one another in the game.
- **Guard:** `test_fruit_spot.py`: round the spot the sheet is opaque.

### P-0147 Two play tests failed after P-0145 and N56, and the game was right (pipeline of 62d0245, 2027-01-02)
- **Seen:** the bus never came to its shelter; after his leap he "still went at 2.0 m/s".
- **Cause:** the test had put him in the middle of the road before the shelter, and since N56 a driver stops for somebody who stands there. And whoever stands on his feet is pressed to the ground at 2 m/s, which the test read as walking;
  it had never come as far as that line before.
- **Fix:** he waits beside the shelter; his speed is measured along the ground.
- **Guard:** the two tests. And when a rule about people in the road changes, each test that stands him in a road is looked at (rule 17).

### P-0145 With the pedal up it stopped as if braked (found through a failed play test, 2027-01-02)
- **Seen:** `OffAJeepThatGoesHeLeaps...` failed: the jeep stood before he could leap. From 45 km/h to nothing in 8 metres, no pedal touched. In the game the same after every hand brake, and after a landing with the brake on.
- **Cause:** a wheel that does not turn is held by the engine of the physics with the smallest brake on it (60 Nm of drag); only none at all lets it go.
- **Fix:** `LockedWheel`: while no foot or hand is on the brake, a wheel that stands while the vehicle goes gets no drag until it turns.
- **Tried again after it:** rolling out from 45 km/h (33 after two seconds), standing on a slope and the hand brake (code tests), all five vehicles use the same code.
- **Guard:** `A_wheel_that_was_locked_rolls_again...`, the play test above. And: a play test that fails no longer leaves its river behind for the next (`LetGo`); one fault had looked like two.

### P-0146 Steps on a long tar road sounded like gravel (found by a play test, 2027-01-02)
- **Cause:** P-0141 cut long roads into pieces to be seen; what is walked on stayed whole and has no picture of its own any more, and `Ground` asked just there what it is made of. Not looked for before that change: rule 17.
- **Fix:** it asks the pieces that hang on it. **Guard:** `EveryStepSoundsLikeTheGroundItIsOn`.

### P-0144 A blow before the motorcycle had touched the jeep, and metal that stuck to metal (the owner, 2027-01-02, 13:27)
- **Cause:** every vehicle was felt as two boxes, with square corners in the air where the body is round; the motorcycle's ended 0.45 m before its front wheel did, which went into the other first; and the grip was that of
  rubber on wood (0.6).
- **Fix:** `BodyShape`: shells round the visible points, slice by slice, without mirrors; sheet metal (0.28); wheels of the motorcycle as discs, the bar with round ends. `Sparks` where two slide along each other.
- **Found in the first trial:** the front wheel slid under the jeep's sill (a low bar in place of a disc); the square end of the handlebar hooked on the corner at the back; mirrors made the shell wider than the body.
- **Tried again after it:** how hard each is to turn is taken from the old boxes and kept (`Shells_do_not_change_how_it_drives`); nothing reaches lower than before, for kerbs and stones; drivers' eyes keep 48 hits, as each has more
  parts now (`EyesAhead`).
- **Guard:** `VehicleShapeTests`.

### P-0142 The house door pushed him aside (the owner, 2027-01-02, 13:27)
- **Cause:** the leaf is a solid thing that is turned by hand, without regard for what stands there; whoever stands in its way is pressed out of it by the engine.
- **Fix:** `LeafBeforeHim`: while the door turns, and after it as long as he stands in the leaf, the two do not touch.
- **Tried again after it:** the door is solid for him again once he has stepped out of it; buying and opening another house (play test).
- **Guard:** play test `HisDoorOpensThoughHeStandsBehindItAndHeStaysWhereHeIs`.

### P-0143 The gearbox changed by one number of revs, whatever he did (the owner, 2027-01-02, 13:28: "must be improved like actual games"; found on reading it)
- **Seen in it:** changed up at the same revs however gently he drove; the pull stopped and came back at once; no lower gear with the foot down; and it changed **up** when he let it roll downhill, so that the engine
  no longer held him back.
- **Fix:** `Gearbox`, a rule of its own; looked at first: how BeamNG, an add-on for GTA V's gears and open projects do it (ideas only, no code): load and pedal decide, a change has its time, several gears are skipped when braking.
- **Guard:** `GearboxTests`, for all five vehicles: also that it never goes to and fro between two gears, on the level and on two slopes. Top speed and climbing as before (`VehicleSpecTests`).

### P-0140 He was locked in a vehicle that flew or went, and out of a sunken one he stood at the surface (the owner, 2027-01-02, 14:00; found by asking, not by playing)
- **Seen:** five of eight situations of leaving a vehicle were wrong: the table in `docs/standards/AROUND_AN_OBJECT.md`.
- **Cause:** each time only the situation that had been reported was mended (2026-12-30: afloat in the river). Nobody had written down all of them.
- **Fix:** `Alighting` (steps, swims or leaps), `AskingOut` (held to leap from one that goes), `LeavingIt`; his air goes while he sits under water; a motorcycle without its rider falls
  when it gets slow; thrown against something at speed he is hurt (`Landing.HurtByStopping`).
- **Guard:** `AlightingRulesTests`, `OnFootRulesTests`, `BalanceTests`, play tests `DrivingPlayTests.Leaving`; and rule 18 of `CLAUDE.md`, the table before the change.

### P-0136 The water flickered without end (the owner's video of 2027-01-02, `3c71691`)
- **Seen:** every fourth picture or so the river jumped between two looks, only while the view from above was open.
- **Cause:** the view from above switched ground, mist and the fineness of models off for its own eye before **any** eye's turn. The mirror in the water is an eye too and is drawn earlier in
  the same picture: every time the view from above was renewed, the mirror had no banks in it.
- **Fix:** they are changed in its own turn only (`TopEye.ItsTurn`, `beginCameraRendering`) and put back after it. The sun's glitter on the water is held to six times white.
- **Guard:** rule: **what an eye changes for itself it changes in its own turn.** Before the turn of all only what belongs to the eye itself (`cullingMatrix`) may be set.
- **Said wrongly at first:** the view from above was suspected, then cleared, then proven by going through the video picture by picture.

### P-0137 Swimming, one leg stood up out of the water and his head was under it (the owner, 2027-01-02)
- **Cause:** the stroke was cut from "Swimming To Edge". In its one stroke the man already lifts his left foot 40 cm over his hips to climb out. It had been looked at from one side only.
  The stroke that took its place lay 23 cm too deep; that was found in the picture, before it was sent.
- **Fix:** the stroke of "Swimming Underwater", in which both legs do the same, lifted to the water line.
- **Guard:** `SwimmingBothHisLegsDoTheSameAndHisHeadIsOut` measures both feet and his head through the whole stroke.
- **Tried again after it:** under water, treading, rising to his feet and the dive, measured beside the stroke; going down, up and where he looks by `WaterRulesTests`; the river from the bank by the play test.

### P-0138 The red bus was never seen by day (the owner, 2027-01-02: "never saw it")
- **Cause:** vehicles went out in the order of a list; the Super Fast was the eighth in it and at most seven are out at a time. The Minnal was the fourth and so always there, by day as well.
- **Fix:** the bus is no place in a list but a rule (`RoadTraffic.BusIsNext`, `MinnalRuns`): one state bus at a time, the Minnal from 18:30 to 6:00, the Super Fast by day.
- **Guard:** `RoadTrafficTests`. **Something that should be met is tested for being met, not for being in the list.**

### P-0139 A vehicle floated in deep water for a while (the owner, 2027-01-02: "should be immediate")
- **Cause:** water came in by time alone, slowly, and only from a depth a jeep seldom reached while it floated.
- **Fix:** water comes in by how deep it lies, from the sills up (`Hull.WadesTo`): a motorcycle is full in 0.8 s, an auto in 1.5, a jeep in 2.2, a bus in 5.
- **Guard:** `HullTests`.

### P-0133 Two vehicles in one place were thrown apart like shots (2027-01-02, play tests of `b04ec23`)
- **Seen:** `HoweverHeLeavesAVehicleHeMovesAsAlways`, "hurt": hurt by 56, knocked out, a tenth of a second after he got off; `TheMapShowsThePlaces...`: the jeep 60 m from where the map had set it.
- **Cause:** the new test set the motorcycle down in the jeep, and left it where the jeep begins. The engine pushes bodies that lie in one another apart at any speed. It had passed once by luck, and he was told so.
- **Fix:** vehicles are pushed apart at 4 m/s at the most; the test gives each its place and puts both back.
- **Guard:** the two tests. **Passed once is not proven where physics is in it; a test puts back what it moved.**

### P-0135 A dark blue patch high in a bright sky (2027-01-02, found in pictures of the electric posts)
- **Seen:** by day, where the photograph of the sky has its own sun, a round patch darker than the sky about it, with grey cloud in it. In every build since the hours of the day; nobody had looked up.
- **Cause:** the burnt-out place round the photograph's sun is taken out, and the sky painted for the other hours was put there. That one is far darker than the photograph round it.
- **Fix:** there stands now what the photograph shows round that place, from four sides (`RoundItsSun` in `IdukkiSky.shader`); worked out only inside the patch.
- **Guard:** the pictures of a change that touches the sky look up as well (towards the sun and beside it).

### P-0134 "Shirt has major issues, in the beginning it's not shown at all. Then it's shown in a very bad way" (2027-01-02, two recordings of his phone, `6d50cde`)
- **Seen:** from the first second head, arms and mundu with nothing between them, for minutes, until he let the mundu down (another shirt is drawn then). Then the shirt lay wrong: skin at shoulders, back and chest. The owner: "why did you change
  the shirt like that? [...] Now it does not even look like a proper shirt like before."
- **Cause:** two changes of `193ab38`, both made for the motorcycle and neither meant for the shirt. (1) The player's `Animator` works unseen too (`AlwaysAnimate`, for his hands, P-0125). While the world is built, a pose now really reached his bones,
  where it had been ignored before; and he was put on the seat of the jeep **before** his clothes were measured. Sitting, his neck was at 0.99 m: the whole shirt counted as "above the neck, held fast". Free points of the shirt 807 before, **0** after;
  tucked 506 and 0; mundu 2,203 and 887. Cloth of which nothing is free lags behind him by a picture: collar behind, chest through it. (2) Cloth was switched off while nobody saw it. The missing shirt is put down to that, but only his phone can prove it:
  here (OpenGL) it always came back. That his skin is left out under the shirt made a hole of it.
- **The number was in the log of every import** (`IDUKKI_CLOTH Clothes: 2312 points, 0 free`), and nothing looked at it.
- **Fix:** he is dressed while he stands, then seated. Cloth is never switched off; it goes on unseen. If a garment that he wears is not on the picture although he is, his skin is drawn whole (`NeverHalf`) and the diary says so.
- **Found on the way, every picture of the folding looked at:** boxer through the moving mundu, the shirt's tail through the lifted edge, the mundu through the shirt for a moment. While his hands move it, hips and boxer are not drawn unless looked at
  from below (`Shown`), the edge lies over the tail from 0.36 of the way, and under the shirt the mundu lies a centimetre closer (`UnderTheShirt`).
- **Guard:** the import **stops** when he does not stand or when nothing of a garment hangs free (`ClothFactory.Dressing`). `NeverHalfTests`, `WearingRulesTests`. **Before a change for one thing: what else reads the same setting? After it: clothes are looked at
  from the front too, walking.** What is switched by whether it is seen behaves differently on each graphics interface: it is not built again.

### P-0127 "When I get out of a vehicle or the bike falls down I'm stuck to the bike animation for some time" (2027-01-02)
- **Seen:** the owner, with a recording of his phone: off the burning motorcycle he goes bent forward, knees bent, arms out, for eight seconds; a jump or another vehicle ends it.
- **Cause:** not the seat's pose: measured in ten ways of getting off, he was back in his everyday movement within 0.3 s. It was the **limp**: below 30 of 100 health he limped, and after a crash he always is. That captured walk ("injured") is bent like
  a rider, came without a word, went away when he ran, and ended by itself as he healed. Built as designed, tested as designed (`BadlyHurtHeLimpsUnlessHeRuns`): **the tests asked whether he limps, and nobody asked what that looks like to
  one who has just got off a motorcycle.** In the same recording he lay astride the fallen machine, in the fire, until he pressed a button: he was never made to come off it. Worse, looked at closer: whoever sat on it could lift it from flat on its side to upright in a quarter of a second.
- **Fix:** the player no longer limps; hurt is seen by the blow, the red picture and his fall. Over 55 degrees no rider holds it (`Balance.PastHolding`); off a machine that lies on its side he comes by himself, rolls clear and stands (`ComesOff`).
- **Guard:** play test `HoweverHeLeavesAVehicleHeMovesAsAlways`: jeep, motorcycle, badly hurt, burning, thrown off; each time his movement is the everyday one, his head high, his legs walking. **Every new state of the player is walked through
  from every other one and looked at, not only asked for.**

### P-0126 Driving, his elbow comes up and over; his hands run ahead of his body (2027-01-02)
- **Seen:** on the last pictures of the motorcycle, as it pulled away: the left elbow as high as the shoulder. Standing, never.
- **Cause:** his body is put into the vehicle at the end of a picture, his arms are worked out at the beginning of the next, when the vehicle is already further on: 6 cm at walking pace, half a metre on the open road. The hand was brought
  to its grip afterwards, out of an arm bent the wrong way. So in every vehicle he drives; the drivers of the traffic are fastened to theirs and have it right.
- **Fix:** hands, feet and eyes are aimed from where the vehicle was when he was put into it (`SeatedPose.Apply`, `was`).
- **Guard:** `HisElbowsHangDown` in the play test, after six seconds of pulling away. **Whoever rides is looked at riding, not only standing** (`docs/TWO_WHEELERS.md`).

### P-0125 His shirt hangs behind him, his neck through it, in the first pictures after he was out of sight (2027-01-02)
- **Seen:** the owner, on a picture of him on the motorcycle: "the shirt is in the behind only. The front doesn't have the shirt." I had called it a fault of the test camera; it was not. Mended by half, he marked it again:
  neck over the collar, a gap between sleeve and arm. In the same picture his right hand was open beside the grip.
- **Cause:** Unity's `Cloth` stands still while nobody sees it. He had meanwhile sat down and been carried to the road; seen again, the shirt set out from where and how he had stood. Clearing the way he went (`ClearTransformMotion`)
  brings the place right, not the shape. And his `Animator` left his hands alone while he was unseen.
- **Fix:** unseen, his cloth is switched off and follows his bones; seen again it begins from how he is now (`ClothInWind`). It also costs nothing while unseen. The player's `Animator` always works; everybody else's still rests.
- **Guard:** `orbit.sh` takes eight pictures in a row from the moment he comes into view (`docs/TWO_WHEELERS.md`, checks). **A strange picture is never put down to the camera without a second one that proves it.**

### P-0124 Skin and boxer come through his clothes again and again, on every seat (2027-01-02)
- **Seen:** boxer beside the tank, a spot of skin behind the shoulder, earlier the same in jeep and bus. The owner: "Did you find the root cause? Because always we are spending time on this."
- **Cause:** clothes follow his bones a few millimetres over a skin that follows them too; where an arm reaches or a hip bends the two cross. Capsules do not help: they push live cloth only, and only his legs have them. Covered skin is
  therefore not drawn (P-0070), but one line switched that off **whenever he sat**, and while he wore a folded mundu the boxer was always drawn. Each spot was then mended by pressing skin in.
- **Fix:** one rule for what lies under his clothes (`Shown.Skin`, `Shown.BoxerLeftOut`, `Wearing.LookedUnder`), as the owner put it: draw what can be seen now. On a seat: no boxer, no hips, nothing under the shirt. Folded mundu: legs and
  boxer are drawn when the eye is lower than 0.75 m over his feet, and while he swims, climbs or rolls; otherwise not. It is what others do as well (masks and hidden faces under clothes in Unreal, UMA, Character Creator).
- **Guard:** `OnNoSeatIsSkinDrawnUnderAShirtOrABoxerUnderAMundu`, `LookedAtFromBelowHisLegsAndHisBoxerAreThere`, `WhileHeSwimsHisLegsAndHisBoxerAreThere`. Rule for the work: **a spot that comes through is never pressed away; first ask
  why what is under it is drawn at all.**

### P-0123 His hands hang in the air beside the motorcycle's grips (2027-01-02)
- **Seen:** the play test on GitHub: a finger 11 cm from the middle of the grip. In my own pictures of the evening before it was there to be seen, left hand, and I had called them good.
- **Cause:** the bar of a motorcycle lies 72 cm before the shoulders of a man who sits up straight with his hips where the seat's middle is; his arm with the fist is 60 long. An arm that does not reach stops short without a word.
- **Fix:** he sits 12 cm further forward and bows 13 degrees from the hips (`VehicleCabin.Bowed`); his feet stand 3 cm further out, so that his knees are beside the tank and not in it.
- **Guard:** `TheFistIsRound` in `HisMotorcycleStandsInTheYardAndRides`. Hands on a new vehicle are looked at enlarged, both of them, and measured before the picture is called good.

### P-0122 A motorcycle that shook itself to pieces, and one that lay on its side (2027-01-01)
- **Seen:** in the first tries it fell over standing; held harder, it leapt into the air within ten steps; on its stand it fell to the other side.
- **Cause:** a machine on two wheels tips over the line on which its tyres stand, with its weight half a metre above: turned about its own middle the push was four times too weak; made so much stronger it came through in one step
  only by the tyres' grip, and overshot every step. And the stand of the model reached the ground with the machine upright, so that it pushed it over to the right.
- **Fix:** it is turned and its middle is moved aside with it, both by the same rule (`TwoWheels`); the stand is 1 cm shorter and reaches 28 cm out (at 20 the springs of the wheels lifted it over) and bears by a small ball of its own; set down it is leaned over onto it, and further over than 24 degrees nobody holds it.
- **Guard:** `BalanceTests`, play test `HisMotorcycleStandsInTheYardAndRides`; the import writes how far it leans on its stand (`IDUKKI_STAND`). First tries log lean and speed in every step, not every half second.

### P-0121 Trees change their shape in blocks while he drives (2027-01-01)
- **Seen:** the owner, 23:21: "whenever I'm moving on a vehicle or running ... the shape of the tree changes ... in an abrupt way".
- **Cause:** whether a tree is drawn as itself or as a card of the far forest was asked for a whole cell of 128 m: all its trees, 150 and more, went over in one and the same picture.
- **Fix:** each tree goes over by itself, over 22 m of way, the card first under the whole tree and then the tree away (`TreeCells.CardShare`, `IdukkiSwap.hlsl`). Trees of their own now end at the reach itself and not at the end of their
  cell, and those beyond are not handed to the chip.
- **Guard:** `TreeCellsTests` (softly enough at 60 km/h; both shaders ask the same); the view from above counts how many go over at once and writes JUMP into the recording.

### P-0120 Every package for Android was signed by another key (2027-01-01)
- **Seen:** looking for why his phone called a package invalid. That was a damaged download: fetched again, it was installed. But six packages compared bore six signers.
- **Cause:** nothing named a key, so each build machine made itself one. Android installs a version over another only if one key signed both: each time the game, and the saved game with it, had to be removed first.
- **Fix:** one key for test builds, locked in the repository with the key of the licensed movements (`Tools/dev/signing.sh`), unlocked by the build (`AndroidSettings`). A shop gets a key of its own, kept by the owner.
- **Guard:** `Tools/ci/try_game.sh` holds the signer of each package against `Tools/ci/android-signer.txt`.

### P-0119 The police never came past the junction: somebody walked up and down in the lane (2027-01-01)
- **Seen:** `ThePoliceComeByJeepTakeHimInAndGiveUpWhenHeHides` on GitHub (`feaa4bd`): four jeeps one after another stood at (-106, 633, 831) before "Walker (Stand 1)", were given up, and the time ran out. It is
  the junction that P-0099 and its neighbour had left open.
- **Cause:** the man who walks past an auto stand did so 1.7 m to the right of the autos, which stand with their left wheels at the edge: half a metre from the middle of the road, and on into the bend.
- **Fix:** he walks behind the autos, off the tar (`PeopleFactory.BehindTheAutos`).
- **Guard:** `NobodyHasHisBeatInTheLane` measures every beat near the start against the net of roads.

### P-0118 Nothing in the world glowed: street lamps, lamp glass, shop boards (2027-01-01)
- **Seen:** the first bulbs hung in the shops lit the room and were themselves grey. Then: no material of the whole project had the keyword `_EMISSION`.
- **Cause:** since Unity 6000.7 (2026-12-29) URP switches emission on by the flag `RealtimeDirectEmission`. Ours carried `RealtimeIndirectEmission`; when the file was read again the keyword was
  taken out, without a word. Every lamp, tail lamp, beacon and lit board has been dull since then, and part of "the night is too dark" was this.
- **Fix:** `MaterialLibrary.Shines`, the one place that makes a material shine; nobody sets the keyword by hand.
- **Guard:** `WhatIsMadeToShineStillShinesWhenItsFileIsReadAgain`.

### P-0117 At night one could not see anything (2027-01-01)
- **Seen:** the owner: "the night looked very dark. I couldn't see anything sometimes ... moon lighting was very low".
- **Cause:** the moon gave a fifth of the sun's light and the sky hardly any; under rain clouds even that was halved. Nobody had looked at a whole night: the clock had to be waited for.
- **Fix:** as films and other games do (Far Cry 5 raised its moon and set a least light from the sky): `HourLight.FullMoon` 0.38, the sky's, horizon's and ground's light at night doubled, and his eyes
  open a little on a night without a moon (`Overcast.EyesOpen`). The stars and the sky itself are as they were. Settings has a button for every third hour.
- **Guard:** `HourLightRulesTests` (not under 0.3, not over 0.5; dusk stays brighter), pictures at 23 o'clock with every change of light.

### P-0116 The jeep's light came from the middle of its front (2027-01-01)
- **Seen:** the owner: "it's not coming from the two light bulbs ... it came from center of the front of the Jeep".
- **Cause:** both lamps were one light, to save a light; and its place was the middle of all lamp glass, where the white reversing lamps had been put in with the head lamps: the middle of the jeep.
- **Fix:** the reversing lamps are a slot of their own (`Tools/blender/reversing_lamps.py`) and are lit only in reverse; on the vehicle he drives each lamp throws its own beam, from where its glass is (`Lamps.Apart`); an auto has one lamp and one beam; the others on the road keep one, which costs half.
- **Guard:** `EachOfTwoLampsThrowsItsOwnBeamAndTheAutoHasOne`; the play test of the evening counts two beams.

### P-0115 On Ultra the phone goes smoothly and then drops at once (2027-01-01)
- **Seen:** the owner, and his two files: a picture takes 33.1, 49.7 or 66.3 ms and nothing between.
- **Cause:** a screen of 60 Hz shows a picture only on its own beat. The chip needs 39 to 56 ms on Ultra, more when the phone is warm: a little too late is a whole beat later.
- **Fix:** `SteadyPicture`: before the chip runs out of its 30 ms, the picture is drawn with fewer lines (never under 70 %), and with all again when there is time to spare. Auto had such steps already;
  now a level he chose has them too. Measurements switch it off. What the processor does (22 ms on every level of his phone) is not touched by it.
- **Guard:** `SteadyPictureTests`; every change is in the log and in a recording. **Not yet seen on the phone.**

### P-0114 The lint found a warning once and never again (2027-01-01)
- **Seen:** four finds in one run, "clean" in the next, with no file changed between them. They had been pushed.
- **Cause:** `-warnaserror` makes the build fail only after the compiler has written its result; the next build sees that nothing is newer and compiles nothing, so nothing is said.
- **Fix:** `-p:TreatWarningsAsErrors=true`: the compiler itself fails and writes nothing, so a find is said until it is mended.
- **Guard:** tried with a warning put in on purpose: two runs, both "Not clean".

### P-0113 A MacBook Air missed 30 pictures a second on Medium and High (2027-01-01)
- **Seen:** five measurements of `deea217` on an M1: Medium 29 to 38 ms, High 32 to 43; Low, with two thirds of the points, 15 to 18. Triangles and draws in the files jumped to 0 or to double.
- **Cause:** its screen has 2880 x 1800 points and all were drawn, two and a half times those of full HD. The counts were those of one single picture.
- **Fix:** `PictureLevel.Most`: a computer's level draws at most 600, 900, 1080, 1260 or 1440 lines (Extreme: all), brought up to the screen's size. `PictureMeter` takes the middle of the counts of all pictures.
  The gain on the Mac is **not measured yet**.
- **Guard:** `AVeryFineScreenIsNotPaidForInFull`; the next "measure" file from that Mac.

### P-0112 Extra Low did not run on the owner's laptop (2027-01-01)
- **Seen:** three measurements of `deea217` on Intel UHD graphics: 50 to 68 ms a picture on the lowest level (15 to 20 a second; 33 ms are wanted), the chip busy all the time.
- **Cause:** the lowest level of computers was made for small graphics cards, not for a chip inside the processor: shadows took about 20 ms, trees 21, ground 12, glow and smoothing 8.
- **Fix:** it is as lean as the lowest of phones: half the lines of the screen, short shadows from a small picture, no glow, trees as cards beyond 60 m, plainer shapes. The same view at 10 o'clock,
  drawn here without a graphics chip: 1084 k triangles, 847 draws, 1196.9 ms before, 452 k triangles, 696 draws, 1170.5 ms after. What it comes to on the laptop itself is **not measured yet**.
- **Guard:** `TheLowestLevelIsForAChipInsideTheProcessor`; the next "measure" file from that laptop.

### P-0111 The schoolboy's shirt was torn at the back of its hem, and a blue band hung under it (2027-01-01)
- **Seen:** two dark dots at the back of his hem in a picture of the morning; from close by a slit of 5 cm, a step in the hem and a band like a skirt below it.
- **Cause:** at the seams of the sewn shirt the two halves ran half a centimetre over one another and folded back; each half hung on the leg of its side alone; and the seat of his trousers reached 5 cm below the
  shirt.
- **Fix:** `Tools/blender/hem_of_shirt.py`, once after `go_round.py`: the seams laid flat, the weights evened out, the seat shortened. And at the owner's word
  ("the buttocks is extending outwards for the men; that is not required"): a flat seat, and a shirt that falls in one line from the shoulder blades to the hem.
- **Guard:** `NoPieceOfHisHemIsFoldedOver`; four sides, standing and walking, looked at.

### P-0110 A script that made the shops' picture sheet no longer ran (2027-01-01)
- **Seen:** the assistant, making the petty shop: "inhomogeneous shape".
- **Cause:** the linter's own mend RUF005 had turned an array and a colour that are added (`np.zeros(...) + (188, 164, 118)`) into a tuple of both. The script had not been run since.
- **Fix:** `np.full`; RUF005 is off in `ruff.toml`.
- **Guard:** every other `(*` in `Tools` was read: no second one. What a linter has changed by itself in a script is run once before it is pushed.

### P-0109 Grass and trees "grow" while one rides (2027-01-01)
- **Seen:** the owner on his phone: "whenever I'm riding I see like the grasses are growing kind of way ... the leaves are changing".
- **Cause:** three. The grass shader made each clump smaller towards the end of its range, to hide the edge: coming nearer, it grew out of the ground, 30 m before him. On a phone a tree went over to its
  finer shape in one step (P-0066 had to end the speckles). And P-0107.
- **Fix:** each clump has a lot of its own and dissolves at full size, over the outer half of a range half as far again; trees go over by coverage, the new shape over the old one, where the chip takes several
  samples a point. What others do (read for it): constant clumps on the screen, a fixed order in which they go, a dissolve, never a change of size.
- **Guard:** `GrassThinsOutAndNeverShrinksAndATreeGoesSoftlyFromShapeToShape`.

### P-0108 The camera looked through the walls of a room (2027-01-01)
- **Seen:** the owner: "through the roof I should not see outside, through the wall I should not see outside".
- **Cause:** the camera asked only for the first thing behind him. That was often his own body, and then the wall behind it was not asked about. And the place over his shoulder from which it was asked lies in
  the wall when he stands close to one.
- **Fix:** `RoomBehind` asks for everything on the way, first from the neck to the side and then back; under a ceiling the camera comes nearer.
- **Guard:** the one class for both cameras; sixteen pictures of his room, four places, four ways.

### P-0107 A bus lost its roof and sides far off and got them back as one came near (2027-01-01)
- **Seen:** the assistant, in the shadow of a bus that had no roof. A picture of every simpler shape showed the rest: whole down to the third, then the roof goes, then all but the floor.
- **Cause:** Unity halves the triangles of a mesh again and again, down to a few dozen, whatever becomes of the thing. Nobody had looked at the last ones.
- **Fix:** no more than three simpler shapes for all that is not a person (`AssetImportRules.LastWholeShape`).
- **Guard:** `NoVehicleOfTheTrafficIsFineFromFarAway` asks for that too. And: **every simpler shape is looked at once**, in a row, when a model is new.

### P-0106 Half of all triangles in the town were shadows (2027-01-01)
- **Seen:** the owner's five measurements of `ac731bf`: on High in the town 950,000 of 1,818,000, on Ultra 1,790,000 of 2,913,000.
- **Cause:** every part of every vehicle cast its own shadow, as fine as it is drawn, in every step of the shadow.
- **Fix:** one plain shape of 1,200 to 2,200 triangles casts it for the whole vehicle (`VehicleShadow`), as houses have had since 2026-12-31; who sits inside casts none. His own jeep keeps its parts.
- **Guard:** `AVehicleOfTheTrafficCastsItsShadowInOnePlainShape`.

### P-0105 Every fist in the game was half open (2027-01-01)
- **Seen:** the first close picture of a man under his umbrella: the fingers stick out past the handle. A test handle photographed from four sides showed them bent back out.
- **Cause:** `HandGrip.Close` bends each joint towards the palm by where the bone points at that moment. Once a finger has gone past a right angle that direction turns round, and the
  next joint is bent back out. And it adds to what the clip left, so how far it closes depends on the clip.
- **Fix:** `HandGrip.HoldOnTo(radius)`: one axis for the whole hand, each joint to the angle that lies round a handle so thick; `InTheFist` says where that handle is. The umbrella has it.
  Since the same evening also wheel, bars, broom, stick and drumsticks: `BringTo` leads the arm so that the rim lies in the fist, for the wrists had been placed for the half-open hand. The hands on the
  mundu, which the owner has approved, are not touched.
- **Guard:** `AHandGoesRoundWhatItHolds`; line 10 of "Every new model" in `docs/standards/ART.md`.

### P-0104 An umbrella stayed open in a vehicle, and hung in the air where nobody was drawn (2027-01-01)
- **Seen:** the owner asked what happens when people get into a vehicle or go under a shop; the code was read for it.
- **Cause:** who sits no longer lives through `Person.Live`, where alone the umbrella was told anything; and a person who is not drawn switches off the renderers he was made with, not
  what he was given later. Roofs were not looked for at all, and all opened in the same picture.
- **Fix:** a rule of its own (`UmbrellaHabit`), asked when he sits as well; the umbrella asks its owner whether he is drawn and on his feet; `RoofsAround.IsOver`.
- **Guard:** `UmbrellaHabitTests`, `RainWetsTheRoadIsHeardAndBringsOutUmbrellas`; line 3 of "Every new model" in `docs/standards/ART.md`.

### P-0103 The inside of a kaili was a grey film, as if one saw through it (2027-01-01)
- **Seen:** a film of six people walking: a pale patch in the front of the cloth, and the cloth of the back leg grey, at full steps. The same in every simpler shape.
- **Cause:** Unity's Lit material does not turn the facing round for the inner side of a cloth. It then takes the look for the flattest there is, where everything mirrors, and lays
  the sky over it. Proved by the same moments with and without the shine.
- **Fix:** worn cloth mirrors nothing (`WornCloth.Matt`). **Guard:** `NoClothThatIsSeenFromInsideMirrorsTheSky`.
- **Also:** at every full step the back of the kaili came through its front between the legs (a triangle a hand wide), and a bit of calf through its back. The cloth went over from
  one leg to the other within 15 cm. Counted at 24 moments from eight sides for 25 ways of hanging it; the best is `RoomToWalk`, for the village's men only.
  **Guard:** `TheKailiGoesOverSoftlyFromLegToLeg`. The player's mundu is moved by the cloth itself and was left alone.
  The last spot of calf went when his calf became 14 mm slimmer where it goes in under the hem (the same as his thigh under a folded mundu).

### P-0102 The bus "could not be driven": he had driven it against something (2027-01-01)
- **Seen:** `ABusDrivesTheRoadStopsAtTheShelterAndCanBeDriven` on GitHub, 0.05 km/h after five seconds; the log of the same seconds says he had gone 12 m and was hurt by a knock.
- **Cause:** the test steers nowhere and asks for the speed at the end. Since the bus stops a little elsewhere, something stands across its way in the junction.
- **Fix and guard:** the test asks for the fastest he went. **Open:** what stands in the junction at (-104, 633, 834), where the police jeep of P-0099 was held too; the
  driver's line in the log names it from now on ("clear for ... before ...").

### P-0101 At an easy walk everybody's feet slid over the ground (2027-01-01, since the first walk)
- **Seen:** a new test that measures the standing foot: somebody who goes 1.1 m/s moved it back at 0.36. At 1 m/s it was one step in three seconds.
- **Cause:** slower than the captured walk, the walk was mixed with standing. Unity plays what it mixes in step, so the length of the mixture lies between that of the two: the walk is
  1.07 seconds long, the standing 11.67. Besides, nobody's height was counted in, and the walk's speed was still that of an older clip (1.47, now 1.39).
- **Fix:** between standing and walking lies the standing held still for as long as one walk (`StandsStill`, for the limp and the hurt arm too). One rule for all, the player included,
  says which walk and how fast: `StepsAtSpeed`.
- **Guard:** `NobodysFeetSlideOverTheRoad` measures every villager at four speeds; `TheLegsKeepUpWithTheGround`. **Rule:** two clips that are mixed by speed are of about the same length.

### P-0100 After the water had been mirrored, grass was on where the level had switched it off (2027-01-01)
- **Seen:** `TheGraphicsLevelReachesSquaresThatComeLater` on GitHub: 50 m of grass on "Trees Close By" at Extra Low.
- **Cause:** the simpler mirror (N34c) takes the grass from every terrain and gives it back to every terrain, also to those that only hold the near trees and never had any.
- **Fix and guard:** it asks `Ground.There()`, which leaves those out; that test. **Rule:** never `Terrain.activeTerrains` in the game, always `Ground.There()`.

### P-0098 The share of grass of every graphics level did nothing (2027-01-01)
- **Seen:** measuring thinner grass for phones: 810,000 triangles with the share at 0.7 and at 0.42, the same clumps in both pictures.
- **Cause:** a kind of grass must itself say that it follows the terrain's density (`useDensityScaling`); ours did not, so every device drew all of it since the beginning.
- **Fix:** they say so. Where there are fewer clumps they grow wider and cover as much ground (`PictureLevel.GrassWider`).
- **Guard:** `EveryKindOfGrassFollowsTheGraphicsLevel`.

### P-0097 The vehicles on the road were 1.1 million triangles (2027-01-01)
- **Seen:** the owner's "Measure this device" at the junction on Ultra: traffic 1,094,000 triangles, 12 ms of the phone's chip. A list of every part showed why.
- **Cause:** four. The jeep was left out of Unity's simpler shapes, wheels and all; of the auto's body Unity makes none; the drivers made from the player in the looks A to E were still
  told "always whole", for the test of P-0091 looked only at names with "Man"; and the six people in each bus were as fine as on the street, innerwear included.
- **Fix:** simpler shapes for all vehicles; a plainer body for the auto (`make_plain.py`); `SimplerFarOff` for everybody made from the player, coarser for those in vehicles.
- **Guard:** `NobodyOfTheVillageIsDrawnWholeFromFarAway` now goes through every person and every vehicle of the traffic; `NoVehicleOfTheTrafficIsFineFromFarAway`.

### P-0096 A build fails because Unity's package server hangs up (2027-01-01)
- **Seen:** macOS of `4f60a76` and Windows of `8f03f3f`, the other four of the same push green: "An error occurred while resolving packages", once "connection reset", once "503".
- **Cause:** each machine fetches some packages from download.packages.unity.com when it starts; nobody tried a second time.
- **Fix:** `Tools/ci/build_game.sh` tries up to three times, a minute apart, and only for this message.
- **Guard:** the same lines; what it does is written in the build's own output.

### P-0095 Another graphics level chosen with rings on the water: an error in every picture (2027-01-01)
- **Seen:** GitHub's play tests of `deaf9ac`: `TheWaterMirrorsTheWorldNearHimAndNowhereElse` and the three after it, "Material has been destroyed".
- **Cause:** switched off, `WaterRings` threw its pictures and its material away but still counted the seconds since the last stir; switched on again within seven seconds it went on with what was gone.
- **Fix:** what is put away is at rest (`Release`).
- **Guard:** `RingsRunFromASwimmerAndTheWaterComesToRest` switches them off and on in the middle.

### P-0094 A rapid above the eye was a dark green slab (2027-01-01)
- **Seen:** looking up a stream from its new pool, enlarged: everything above the white water one flat dark green.
- **Cause:** the water shader took "higher than the camera" for "seen from under water". That is right for level water only; a rapid comes down from above his eyes.
- **Fix:** the underside is asked for as well (`front` in `IdukkiWater.shader`): every surface of water is built facing up.
- **Guard:** looked at from the pool and from the bottom of the river; the rule stands in the shader beside the line.

### P-0093 A man standing in the river dug a pit in it (2027-01-01)
- **Seen:** the first picture of the new rings, with the heights written out beside it: 0.40 m deep round him, the deepest the sum allows. He stood still.
- **Cause:** two. Whatever stirs took a little off the water in every step, without end; and the small pull that keeps his feet on the ground counted as movement.
- **Fix:** the water is pressed TO a depth (`RingField.Pressed`), and what goes down in the middle stands up round it; only movement along the ground counts.
- **Guard:** `AManTreadingWaterDigsNoPit`.

### P-0092 Puddles shone under a parked auto (2027-01-01)
- **Seen:** the rain picture from the side, enlarged, before the push: wet ground between its wheels, though the map of roofs had it.
- **Cause:** open squares held "30 m below". The graphics card blends neighbouring squares, so next to such a hole every roof lost half a square (0.3 m) all round; of an auto 1.2 m wide hardly more than a strip was left. In the picture itself a second thing hid it: the map still lay where he had stood before. It is read in one go when pictures come slowly, but that was asked of the game's clock, which never says more than 0.1 s; at some seconds a picture, as here, it was never done. On a real machine it takes some ten pictures.
- **Fix:** open squares hold the height of the ground itself (`RoofsAround.Overhead`): the edge lies where the roof's edge is. No dearer. How slow pictures come is asked of the real clock.
- **Guard:** `ItIsDryUnderAParkedAutoWhereverItStandsInTheNet`; the picture `hud_dry_under_it` of `-idukki-hud -idukki-wet`.

### P-0091 Every man of the village was drawn whole at any distance (2027-01-01)
- **Seen:** `-idukki-cost 4 -idukki-phone`: people are 701,000 of 1,669,000 triangles of a phone's picture on High. Each man 16,000 to 37,000, women and children a fraction further off.
- **Cause:** the villagers are made from the player's prefab, and his parts say "never a simpler shape" (P-0071), which is right for the one man who is always near.
- **Fix:** a villager's parts choose by their size on the screen again, one step finer than Unity would (`PeopleFactory.LibraryMan`). Looked at from 4, 8 and 16 m beside the whole shape: no difference. People 311,000, the picture 1,259,000.
- **Guard:** `NobodyOfTheVillageIsDrawnWholeFromFarAway`.

### P-0090 The new button "Roll" had a word and no picture (2027-01-01)
- **Seen:** in the phone's pictures, half an hour after the push.
- **Cause:** a sign stands in two places: its picture in `UI/Touch/Signs`, and its name in `Touch.uss`. The test asked for the picture only.
- **Fix:** both. **Guard:** `EveryButtonSaysWhatItDoesAndNoneNamesAKey` asks for both.

### P-0089 Birds on the ground let him come within four metres (2027-01-01)
- **Seen:** GitHub, run 53057418801: `BirdsSettleAndTakeOffWhenHeComesNear`, "they fly off, expected more than 0". Now and then only.
- **Cause:** the distance was taken from the camera to the middle of the flock. A bird may stand 5 m from the middle and the camera 4 m behind the man: 13 m, and they fly at 9.
- **Fix:** it is the man they mind, and the bird nearest to him counts (`BirdFlocks.Startled`).
- **Guard:** the same test, which can no longer miss.

### P-0088 The schoolboy's trousers came through his shirt, the girl's shirt through her skirt (2027-01-01)
- **Seen:** in a picture made to judge new creases: a blue patch on the front of the shirt and three behind; red patches in the white at the girl's waist. In every build since the children are in the game.
- **Cause:** `make_people.py` moves each garment outwards from the body by a fixed step. Where cloth spans a hollow (the seat, the front) the inner one lies further out than the outer one; nobody had run the
  layers test on the children. The shirt's hem was cut in arches at the back, too.
- **Fix:** `Tools/blender/go_round.py`: the outer garment goes round the widest line of the inner one, in every direction and at every height, and its hem is level. It changes only the points and the directions of
  the cloth inside the FBX; skeleton and weights are not touched. After `make_people.py` has made a child anew it must be run again: `Boy_School ... 0 level`, `Girl_School ... 1`.
- **Guard:** `SchoolClothesTests`.

### P-0087 Signs vanished and goods were dotted from 30 m on (2027-01-01)
- **Seen:** in a picture of the running game a shop across the road had blank signs and speckled goods. On computers only: a phone's houses change at once.
- **Cause:** houses went over softly into their far shape, over a quarter of the way, so from 0.31 of the picture's height down to 0.075. The shaders of their walls (`Idukki/Weathered`, `Idukki/Far House`) know nothing
  of it: both shapes were drawn whole, one in the other, and the far one lay in front. It cost every house in that range twice, too.
- **Fix:** houses change at once; near and far have the same walls and the same colours.
- **Guard:** `OnlyWhatKnowsHowGoesOverSoftlyIntoItsFarShape`.

### P-0086 The editor is killed while it takes pictures (2027-01-01, this workspace only)
- **Seen:** a run ends in the middle, no error in its log; `dmesg` says "Memory cgroup out of memory". The workspace gives the shell 6 GB.
- **Cause:** beside the editor (4 to 5 GB with the world open) stand helpers that only wait: Burst's compiler (0.9 GB), a standby importer (0.9 GB), the search index, and shared memory left by a killed editor.
- **Fix:** `--burst-disable-compilation` for picture runs, `indexOnEditorStartup = false` in `UserSettings/Search.settings`, leftovers named `udsMem*` in `/dev/shm` removed once no editor runs.
- **Guard:** look at the date of a picture before believing it: a run that was killed leaves the old ones lying there.

### P-0085 Leaves as large as plates (2027-01-01)
- **Seen:** the owner, 00:07: "currently I feel it like cartoonish". In the game's own pictures the crowns are lumps of large flat leaves with a closed outline.
- **Cause:** a card of 1.8 m carried a spray whose leaves were 20 to 30 cm long, twice a real mango's or jackfruit's, closed to one mass, all of nearly one green.
- **Fix:** `leaf_spray.py`: leaves of their real size, twigs that branch once more, tufts with air between them, one leaf in five shining, few yellow ones, less grain (`FINE`, `offshoots`, `hue`).
- **Guard:** the sizes are said beside `FINE`; compare a new sheet with a photograph of the tree before it goes in.

### P-0084 The ground's paint was packed for computers on phones too (2027-01-01)
- **Seen:** the first iPhone build: "BC7 compressed textures are not supported when publishing to iPhone", `Terrain_Tile_0_0.asset`. Android had said nothing.
- **Cause:** `TerrainBuilder` packs the painted layers itself, always as BC7. Textures brought in by the importer are set for phones by `PhoneTextures`; this one is made, not brought in.
- **Fix:** ASTC when the game is for a phone. The build now says why it failed (`IDUKKI_WHY`).
- **Guard:** the iPhone build itself: it refuses such a texture.

### P-0003 He leaned back for one frame as the dive began (2026-12-30)
- **Seen:** in the dive film, the first frame after take-off shows him tipped backwards, knees bent, as if falling on his back.
- **Cause:** the rule subtracted the dive pose's own 90 degrees at once (later: over a fixed 0.08 s), while the animator was still
  cross-fading from the run. He was turned for a pose he had not reached. At 15 frames a second one frame is longer than the whole
  cross-fade, so on a slow PC it would show every time.
- **Fix:** the body component hands the rule how much of the movement the animator is showing (`MovementShown.Share`, 0 to 1), and
  the rule subtracts only that share (`HeadFirst.Step(..., shown)`).
- **Guard:** code test `ARunningJumpOverDeepWaterIsADive...` in `WaterRulesTests` (not shown: nothing subtracted; half shown: half).
  Rule written into `docs/CHARACTERS.md`, "A clip that turns him and a game that turns him turn him twice".
- **Where:** `Rules/Water/HeadFirst.cs`, `Runtime/Player/MovementShown.cs`, `PlayerBody.Turned()`.

### P-0002 He kept the dive pose all the way through the swim (2026-12-30)
- **Seen:** after diving he swam on with his arms stretched before him, upright or head down, never making a stroke.
- **Cause:** the dive rule was stepped only while he was not swimming (`swimming ? swimPitch : Turned()`), so it never heard that
  the flight was over and went on answering "Dive".
- **Fix:** the rule is stepped every frame; which turn is used (swim's or flight's) is decided inside the rule (`HeadFirst.Turn`),
  which also lets what was left of the dive's turn die away under the water instead of snapping level at the splash.
- **Guard:** code test (in the water the dive is over; going in, the turn carries on, then he is turned as he swims). The film scene
  `dive` in `FilmOfHowHeMoves` runs through dive, swim and arrival: look at the frames after the splash.
- **Where:** `Rules/Water/HeadFirst.cs`, `PlayerBody.Turned()`.

### P-0001 The dive turned him twice: he went in on his back (2026-12-30)
- **Seen:** he left the jetty, was upside down at the top of the jump, lay flat with his head pointing back as he fell.
- **Cause:** Mixamo's "Run To Dive" itself tips him from level to head down, and the game's rule turned his body to follow his
  flight as well. Two turns added up to about 270 degrees. A first guess from traced heights (that the clip leans him 60 degrees
  over 0.6 s) was wrong; the picture of the clip alone showed it at once.
- **Fix:** only frames 17 to 20 of the clip are used, the moment he is stretched out level; the rule knows that pose lies at 90
  degrees (`HeadFirst.MovementLies`) and adds only the difference. The clip's rise and fall are left to the game too
  (`lockRootHeightY` off for `Dive`, lifted 0.95 m so that he turns about his middle).
- **Guard:** code test (leaving 30 to 60 degrees in all, level at the top, 150 to 165 going in; what is added is the whole less the
  pose). `docs/CHARACTERS.md` says to look at `person_clips.png` before choosing frames.
- **Where:** `Rules/Water/HeadFirst.cs`, `Editor/Art/AssetImportRules.cs` (licensed `Dive`).

### P-0024 Skin came through the women's clothes on the library's body (2026-12-30)
- **Seen:** patches of skin on the back of a nightie and a churidar (shoulder blades, the underside of the arm in its sleeve), a
  ragged lower edge on a blouse's back, the blouse showing through the pallu at the breast.
- **Cause:** `make_people.py` sews a top as the body's own surface moved out a few millimetres and smoothed, and takes away the skin
  under it by rules written for the MakeHuman body: only what the spine's bones hold, only below the collar, and never the arm.
  The library's body has shoulder blades and a spine that stand out, its upper-arm bone holds part of the back, and smoothing
  takes the cloth in under such places. Nothing was a hole in the cloth (checked: its open edges are neck, hem and sleeve ends).
- **Fix:** every garment is let out until it clears her skin by 4 mm, and whatever is worn over another garment clears that by
  5 mm (`outside` in `make_man.py`, stage `person`). The skin under a top is taken away also where the upper arm's bone holds
  it, up to the neck at the back, down to 1.5 cm above the hem, and along the arm to 1 cm short of the sleeve's end.
- **Guard:** `CharacterPreview.Women` (40 s) shows all of them front and back in the game's light; `Tools/blender` writes
  `look_front.png` and `look_back.png` beside each. **No test yet** counts skin seen through cloth. **Open:** a small patch at the
  back of the short sleeves' ends with the arm hanging.
- **Where:** `Tools/blender/make_people.py` (`top`), `Tools/blender/make_man.py` (`person`).

### P-0040 The test counted three colours, he marked the others (2026-12-31)
- **Seen:** 03:10, twelve marks: orange patches in the fold, a yellow one in the red, besides the red ones already known. "Only if I ask you do it; you do not find it yourself."
- **Cause:** `layers_check.py` looked only for the faults thought of beforehand. A wrong patch of another colour was not counted, so it was not seen.
- **Fix:** any patch of any layer inside another is a fault; the shirt's inside got a colour of its own, which at once showed why there were dark triangles on the shirt: its
  hem is two layers thick, and letting it out had pushed both to the same place.
- **Guard:** step 6b of `ANIMATION.md` and rule 13: the test is mended first, then the cloth; nothing goes to him while the list is not empty or not named.

### P-0041 Seated with the mundu folded, its front stood out like a board (2026-12-31)
- **Seen:** the code test `WalkingAndSittingTheSkinStillFollowsTheSkeleton`: at the wheel a part of the folded mundu lay 0.30 m from him.
- **Cause:** the lap was made by a formula from the standing cloth, and the standing cloth had meanwhile become the solver's.
- **Fix:** the seated cloth comes out of the same solver, let down on his lap in the pose he really has at the wheel (`sit_pose.py`, `sit_cloth.py`).
- **Guard:** that test. **Not a fault (the owner, 2026-12-31 04:23):** seated with it folded up, the boxer seen from straight in front between his thighs
  is normal. It is left alone. Standing, walking, running and while he folds it, innerwear seen is a fault as before.

### P-0042 The first small map was refused: a landscape made from a list of wishes (2026-12-31)
- **Seen:** the owner: "I don't like this design ... just because I said one waterfall and river, you are doing this". One great mountain with a river curled round it.
- **Cause:** his list (spring, fall, river, bridge) was taken for the plan of the land. No such land exists, and it looked invented.
- **Fix:** the land first, from real hills; then the water where the slopes send it; then roads, town and falls where that land has room (`Tools/geo/make_small_world.py`).
- **Guard:** `docs/WORLD_DATA.md` says so step by step; a picture of the plan is sent as soon as there is one, not after everything on it is made.

### P-0057 Seated on a real bench, the pavada came through at her knee (2026-12-31)
- **Seen:** the first layers test of the women in Unity: 26 to 30 faults a woman in Blender, 160 to 180 in the game. Pavada through saree at the
  knees, churidar through the lap of the kameez.
- **Cause:** the clothes were tried on in poses I had made up: knees side by side. The game's bench, bus seat and getting up have them apart.
  And the kameez's skirt had the weights of a mundu, not those of the legs under it.
- **Fix:** `LayersPreview.Poses` writes ten poses as the game really makes them (`Tools/blender/data/game_poses.json`); every garment is
  tried on in them (`garments.moves_of_the_game`). The kameez goes as the churidar under it goes (`gown.as_it_goes`).
- **Guard:** the layers test of the women runs in Unity too (`LayersPreview.Women`, then `Tools/dev/layers_islands.py` for each folder of
  `Builds/Previews/women`). A new movement for people gets its pose into the file before clothes are judged in it.

### P-0056 "The right thumb gives gas": the jeep did not move, it was on fire (2026-12-31)
- **Seen:** the touch test: gas held for three seconds, 0.003 km/h. Everything from the thumb to the pedal was right.
- **Cause:** the log had it, one line further on: `hurt by 200.0 | in PF_Vehicle_Jeep_A`, which is the blast of the vehicle he sits in. The test
  had put him where the jeep stood. The two bodies pushed each other apart, and the jeep took that push for a crash, burned, and a
  burning engine has no power. The rule "people are not walls" knew every person but the player.
- **Fix:** `VehicleDamage.Struck` leaves out the player's own body as well; the test puts him beside the jeep.
- **Guard:** `TouchToPedalTests` (from the glass to the pedal, without a vehicle), and the play test now says throttle, engine, health and
  place when it fails. When something does not move, read who was hurt and by how much, just after, before doubting the controls.

### P-0055 A shawl clear at every point, and a hole in it (2026-12-31)
- **Seen:** the women in churidar had a coin of the kameez showing through the dupatta at the bust, the same in every movement.
- **Cause:** the shawl was laid clear of her at its own points, two centimetres apart. Between them it is flat, and she is round:
  a point of the gown between two points of the shawl came through.
- **Fix:** `off_her` in `Tools/blender/gown.py` goes the other way about: from every point of the gown outward, and the face of the
  shawl that lies too near is raised.
- **Beside it:** both dupattas were dark in the game and right in Blender: their outer side looked at her. Blender lights both sides of a
  cloth alike, the game does not. `gown.py` turns it now; the last look at any garment is in Unity.
- **Guard:** the layers test (rule 13) finds it: a fault at the same spot in *every* pose is one of the shape at rest, not of the
  movement; look for it in how the cloth was laid, not in its weights.

### P-0054 The front of the set-mundu was dented like plaster (2026-12-31)
- **Seen:** small dents over her chest and a jagged edge under the arm. The sarees had the same; their print hid it.
- **Cause:** the form drawn tight over her was put clear of her point by point, only where it touched: each touch a dent. And the edge
  under her arm was cut where her side runs *along* the cut, so that a hair's breadth in the form moved the edge by a finger.
- **Fix:** `tight_form`: what is raised at a point is raised softly round about too. `last_pass`: at her side the cut is measured by how
  far back it lies. The second cloth of a set-mundu runs on over the pleats of the first; it was cut off beside them.
- **Guard:** a new cut of cloth is looked at in plain white first. A print hides what the form does.

### P-0071 The folded mundu and the shirt's hem flickered while he ran (2026-12-31)
- **Seen:** the owner's recording from his phone: the folded mundu changes its creases and its outline in every picture, with holes near the hem;
  dark patches tremble at the hem of the shirt ("huge reflection").
- **Cause:** several layers of cloth in one place, moved by Unity's `Cloth`. Each layer goes its own way and they come through one another, another
  way in every picture. The folded mundu is three to five layers; the shirt's hem is turned in and its front lies double, and the inner side is dark.
  Simpler shapes for further off (Mesh LOD) made it worse: layers that touch are not made simpler alike.
- **Not the cause:** two bones a point on a phone instead of four (measured: no difference).
- **Fix:** the folded mundu follows his legs and is no cloth (`ClothFactory`); the shirt has one layer below the ribs (`CoveredSkin.OneLayer`); the
  player's clothes are always drawn in their full shape (`forceMeshLod = 0`).
- **Guard:** `ClothesInPlay` (below). **Only one layer of cloth in a place may be simulated.**
- **And at its hem:** no cloth any more, it let the running thigh through in a small spot. His thigh is up to 14 mm slimmer there under it (`CoveredSkin.DrawnIn`).

### P-0070 Legs came through the mundu and the mundu through the shirt, in the game only (2026-12-31)
- **Seen:** the owner on his phone, and the same on a computer. All tests of the clothes had passed.
- **Cause, three things:** (1) his whole body was drawn under his clothes, so whatever moved a little came through; (2) Unity's `Cloth` stops only at
  the colliders it is given, and it was given none; (3) **`Cloth` runs only while the game plays, and every test of ours looked at him with the game
  standing still.** The tests were right about what they saw, and never saw the fault.
- **Fix, as other games do it:** skin that cloth covers is not drawn (`CoveredSkin`: a body for each of the five ways he can be dressed; whole again
  while his hands move the mundu and on a seat), nor what the shirt covers of the mundu, nor the boxer under a mundu to the ankle. The cloth
  gets his thighs and calves to lie on, and something from leg to leg, or front and back meet between them at a long step (`ClothFactory`).
- **Numbers:** skin seen over the mundu, points a picture, walking 1,363 to about 400 and jogging 2,054 to about 800. What is left is his heel and foot
  under the lifted hem, which belong there; the pictures have to be looked at.
- **Guard:** `Idukki.Editor.World.ClothesInPlay.Begin` with `-idukki-clothes`: the layers test in the running game, standing, walking, jogging, running,
  at the quality of a computer and of a phone; with `-idukki-as-he-is` in his real clothes. And `CharacterTests`: under cloth there is less skin.

### P-0069 A play test counts 26 draws where there are 1,400 (2026-12-31)
- **Seen:** `APictureOfTheTownIsNotTooManyDraws`: "it was counted. Expected: greater than 50. But was: 26", in two rounds.
- **Cause:** `DrivingPlayTests` begins every test with `cullingMask = 0`: the camera sees nothing, which saves most of the round's time. The test
  counted an empty picture. The first mend (reading the most of 60 frames) was a guess, and wrong. The clue was in the log all along: 89 pictures a
  second from a processor that draws by itself.
- **Fix:** the test lets the camera see while it counts, and shuts its eyes again.
- **And then (same day):** seeing, it drew 60 pictures on level High with a processor, eight seconds and more for each, and the round stood in it for
  an hour and a half (run 52942718287, stopped by hand). Four small pictures are enough: draws do not depend on the size.
- **Guard:** the test's own lower limit of 50, which is what caught it: **a test that measures says what is too little as well as what is too much.**

### P-0083 The town looked like a drawing: every wall was far darker than its paint (2027-01-01)
- **Seen:** the owner: "currently I feel it like cartoonish". Walls in deep, clean colours, stone and concrete nearly black, hard contrasts.
- **Cause:** a material's colour was multiplied onto a photograph that is dark itself: the plaster gives back 37% of the light, the concrete 9%, the rubble 6%. So a white wall was grey, blue was navy,
  concrete gave back 5% (coal: 4%; real aged concrete: 20 to 30%). And no wall had any trace of rain or earth on it.
- **Fix:** `MaterialLibrary.Pbr` and `Weathered` are told what a surface looks like in daylight (`Editor/Art/Surfaces`, from the usual tables), and work out the tint (`PictureColour.TintFor`). Walls,
  bands, concrete and iron weather (`Idukki/Weathered`): earth from the ground, streaks under ledges, damp, pale patches; one more picture read a point than URP's Lit. Only a shop's front is painted.
- **Guard:** `SurfaceTests`: no material of a photographed surface gives back less than 4% or more than 85% of the light.

### P-0082 The pictures come in uneven steps on the phone, and Auto went down for nothing (2027-01-01, **to be confirmed on the owner's phone**)
- **Seen:** in his measurements every level's time is 33.1, 49.7 or 66.2 ms: whole beats of a screen at 60 a second, though his screen can do 120. Auto took one small step in six seconds;
  and on his phone it ended on Extra Low, though every level but the highest held 20 to 30 and the trees (P-0074) cost the same on each.
- **Cause:** nothing told Android how long each picture should stay, so a picture that is a little late waits for a whole beat; and Auto went down by a third of a level at a time.
- **Fix:** Android's own frame pacing (Swappy, `optimizedFramePacing` in `AndroidSettings`): 60, 45, 40 or 30 evenly, whichever is held. Auto goes down a whole level at once when it is below 30.
  Near 30 it only takes fewer points; at 30 or more it never takes a level away (it wanted 40 before). "Measure this device" says for each level whether it holds 30, and which is the highest that does.
- **Guard:** `BelowThirtyItGoesDownAWholeLevelAtATime`, `WhatHoldsThirtyPicturesASecond`.

### P-0074 The phone went through every tree of the world in each picture (2026-12-31)
- **Seen:** the owner's phone, "Measure this device" on High: 66 ms a picture, the processor the limit; without trees and shrubs 38 ms less.
- **Cause:** the engine goes through **every tree of a terrain that lies in the view, for each picture, whatever `Terrain.treeDistance` says**: trees with an LODGroup do not heed that
  distance at all (only 0 stops them). Measured without a graphics chip (`-nographics`), nine squares, one view from a hill: 251 ms with a tree distance of 1 m, 246 ms with 2500 m, 15 ms with none.
- **Not the way:** a shorter tree distance. The first far forest was built on it, drew every tree twice, and its pictures were "the same" for that reason. Its cost was measured before it went out.
- **Fix:** the ground draws no trees (`treeDistance` 0; they stay in it for bumping into). Those of the cells near him, 128 m each, are handed to small terrains with nothing else in them
  (`TreeHolder`, since 2027-01-02 `NearTrees`); all others are cards, one shape for half a kilometre (`FarForest`, `Idukki/FarForest`). Which cell is which is one rule (`Rules/World/TreeCells`), and the shader has the same.
  In a trial of the same view: 256 ms before, 17 to 19 ms after.
- **After it:** the small terrains that hold the near trees came with Unity's own tree distance (5000 m) until the level was told to all; the first full test round said so
  (`TheGraphicsLevelReachesSquaresThatComeLater`). They are made with theirs, and the level leaves them out as the ground does.
- **Guard:** `TreeCellsTests` (nearer than asked is always one by one; the shader has the same cells), `EveryTreeLiesInTheRunOfItsCell`, and in play `OnlyTheTreesNearHimAreHandedToTheEngine`.
  To measure the processor alone here: `-nographics`; with a software chip its share is lost in the noise.

### P-0068 Shining patches on the roads of a phone (2026-12-31, **to be confirmed on the owner's phone**)
- **Seen:** the owner's two pictures: white, black and golden patches on the tarmac by the bus stop, from one point of the road's shape to the next.
- **What it is:** the road was wet and smooth, and its directions (normals) differ from point to point, so each point mirrors another piece of sky.
- **Not the cause:** the ground coming through, the rain, Vulkan: the same place, hour and wetness are even here, on Vulkan and on OpenGL
  (`-idukki-hud -idukki-wet`). Only a phone's *build* does it.
- **Fix, by exclusion:** the two things that pack directions are off for Android: `MeshPacker` and Unity's vertex compression.
- **Guard:** none yet; the owner's next picture of a wet road.

### P-0067 Trees one by one on the phone, in groups everywhere else (2026-12-31)
- **Seen:** the owner's "Measure this device" on High: 44,907 draws, 43,462 of them trees, 480 of 513 ms. Here the same view had 1,432.
- **Cause:** `m_EnableLODCrossFade` was off for phones. Unity then leaves the shaders' `LOD_FADE_CROSSFADE` versions out of the build; the trees still
  ask for them, and without them each is drawn by itself. The editor leaves nothing out, so nothing was seen here.
- **Proof:** with that `#pragma` taken out of the three tree shaders the editor too draws 25,244 times.
- **Fix:** it stays on; trees still go over in one step (P-0066).
- **Guard:** `TheShadersVersionsForGoingOverFromTreeToTreeStayInAPhonesBuild`. And the lesson: **what a build leaves out is not seen in the editor.**
  "Compiling shader ... After settings filtering" in the build's log says what went. Vulkan can be tried here: Mesa's software driver.

### P-0066 Trees on a phone were speckled (2026-12-31)
- **Seen:** the assistant, in a picture as a phone shows it: the crowns of trees at middle distance stood in loose dots.
- **Cause:** one shape of a tree goes over into the next in scattered points. A computer smooths those over time (TAA); a phone has no such thing, and
  a tree that stands in between stays so for as long as he stands. `QualitySettings.enableLODCrossFade` off does not end it for the terrain's trees.
- **Fix:** `IdukkiSwap.hlsl`: on a phone the change is made in one step, half way.
- **Guard:** look at a phone's picture, not at the computer's: `PlayHere.Begin` with `-idukki-phone -idukki-touch -idukki-hud` makes three
  (`Builds/Previews/hud_*.png`). Do that for every change of the picture on phones or of what lies over it.

### P-0065 On a phone the map, his health and the speed lay under his thumbs (2026-12-31)
- **Seen:** the assistant, after reading the article the owner sent about controls: the HUD had only the computer's layout, with everything in
  the two lower corners, where the stick and the pedals are. Its prompts named keys ("F   Get in") that a phone does not have.
- **Cause:** the touch controls were built and looked at without the HUD under them.
- **Fix:** `hud--touch` and `touch` in the style sheets; `Prompts.Words(..., touch)`.
- **Guard:** `OnAPhoneNoKeyIsEverNamed`, and the pictures named under P-0066.

### P-0064 14 KB of memory thrown away in every picture (2026-12-31)
- **Seen:** `-idukki-cost`: the game's own code threw away 14 KB a picture; every so often the game stands still to clear that up.
- **Cause:** two lines made 93% of it. Every man of the village compared what he wears (`Shown`, a struct) with `Equals`, which for a struct without
  its own looks each field up by name; and `Terrain.activeTerrains`, asked for each bird, makes a new list every time.
- **Fix:** `Shown` has its own `Equals`; the ground's squares are asked for with `World.Ground.There()`, which fills one and the same list.
- **Guard:** `TwoLooksAreTheSameWhenEveryPieceIs`. And how to look: the start option `-idukki-garbage` with `PlayHere.Begin` prints who throws away how
  much. A struct that is compared every picture has its own `Equals`; Unity's properties that return arrays are never asked in a loop.

### P-0063 The hanging end of a saree began with a square edge in the middle of her back (2026-12-31)
- **Seen:** the assistant, in the look from behind: a hand under the shoulder the pallu began as if cut out of paper.
- **Cause:** the cloth over the shoulder ended 5.5 cm below the crest, and the pallu's first rows, meant to lie under it, were set 5 mm further
  out than its folds.
- **Fix:** the join lies just behind the crest and follows the slope of the shoulder; the pallu's first rows lie under the cloth.
- **Guard:** the look from behind is part of `one.sh`'s picture and of the list in `docs/briefs/womens-dress.md`.

### P-0062 Every engine on the map was being played (2026-12-31)
- **Seen:** `-idukki-cost 0` (nothing drawn): `VehicleAudio` on the sound thread took 105 ms of a picture of 260 ms, two fifths of a processor.
- **Cause:** a vehicle with a driver makes its sound sample by sample wherever it is. And its source is only 85 % in the world: the other
  15 % knows no distance, so each was also heard, faintly, from any distance.
- **Not the cause:** the roots and powers inside the voice. Worked out every 16th sample instead of every one, it cost the same (measured
  outside Unity, 12 s of sound in 0.17 s both ways), so the approved voice was left as it is.
- **Fix:** `Rules/Vehicles/Hearing`: it fades to nothing at its reach (as set on the source; 120 m on a phone), and beyond that nothing is made.
  One that comes into hearing is running already (`VehicleVoice.ComeIntoHearing`), or it would crank its engine in front of him.
- **Guard:** `HearingTests`.

### P-0061 On a strong phone the game ran on the lowest level, and High got stuck (2026-12-31)
- **Seen:** the owner's iQOO Neo7 Pro.
- **Cause:** four things (docs/briefs/phone-pictures.md). The great one: 27,782 draws a picture. All materials had "GPU instancing" ticked,
  but Unity's SRP Batcher takes every shader that suits it first, and it draws terrain trees one at a time. Nobody had ever counted draws.
- **Fix:** `Idukki/Foliage`, `Idukki/FarTree` and the new `Idukki/Bark` keep one property outside `UnityPerMaterial`: 1,610 draws. Simpler
  shapes for people and vehicles; levels of their own for phones; an Auto that waits until the world is there and can go up again.
- **Guard:** `PictureLevelTests`; the play test `APictureOfTheTownIsNotTooManyDraws`; the probe `-idukki-cost`.

### P-0060 Two vehicles that met in a turning drove into each other's side (2026-12-31)
- **Seen:** the traffic test after P-0052: still 354 of 2100 looks off the line, by up to 4 m, nearly all in one turning of the small map.
- **Cause:** a real one this time. Into a sharp left turn everybody swung out to the far side, also when somebody came. The two stood
  nose to nose; after three seconds each "drove round what stands there", on his right: again into the other, and so on.
- **Fix:** `Rules/Vehicles/Patience`: whoever comes towards him is met on the left, each at his own edge of the road, turning or not. Only
  what stands is driven round. P-0052 had mended how the distance is measured, not why it was there.
- **Guard:** `DrivingRulesTests`; the traffic test.

### P-0059 The petticoat came through the lap of the saree (2026-12-31)
- **Seen:** the layers test in the poses of the game: pavada through saree on her lap, blouse through pallu when she runs, a sliver of strap.
- **Cause:** two cloths a few millimetres apart, both bent by the same bones, cross in a deep fold. Pressing them apart in one pose
  moves the crossing to another.
- **Fix:** what a garment covers for good is left out of the one under it when she is finished (`garments.leave_out_unseen`).
- **Guard:** the layers test, which runs on what is left.

### P-0053 The shoulder of the road ended in the air on a steep bank (2026-12-31)
- **Seen:** the test of the wheel off the tar: a step of 16 cm from the shoulder to the ground, at one place of the map.
- **Cause:** the shoulder's foot was held to 45 cm below the road at most; and the ground was measured at the even line of the foot,
  while the foot itself runs raggedly, a hand further out or in.
- **Fix:** the ground is measured where the foot lies, and the foot may go down 95 cm (`RoadAndWaterBuilder.CreateShoulders`).
- **And again** at another place, 11 cm: the foot runs straight between two points of the road while the ground dips between them. It now
  goes as low as the lowest ground a metre before, behind and just outside it (`LowestRound`).
- **Guard:** `AWheelRollsOffTheTarAndOnAgainWithoutAStep` walks along all roads near the start.

### P-0052 The traffic "was off its line" where it turned, and an assertion that never ran (2026-12-31)
- **Seen:** on the small map 370 of 2100 looks more than 1.4 m off the line, all of them in turnings, none stuck, none overturned.
- **Cause:** the distance was measured to the *next* piece of the line only, drawn out straight. In the middle of a turning that piece
  already points down the new road. The small map has more turnings, so what was a moment became a sixth of the time. Beside it: the
  assertion that nobody is stuck stood behind a `//` in the same line and had never run (as in P-0027).
- **Fix:** the rule `Rules/Vehicles/LineKeeping` measures to the nearest piece of the line, those just passed and those to come.
- **Guard:** `LineKeepingTests`; and one statement on a line, as the standard says: nothing can vanish behind a comment then.

### P-0051 A swimmer beside the mirror: "Screen position out of view frustum" (2026-12-31)
- **Cause:** the mirror's camera is cut off at the surface of the water; with his eye at the water the cut runs through the camera itself. **Fix:** under 45 cm it is not cut. **Guard:** `MirroringTests`, `HeFloatsSwimsDivesAndNeedsAir`.

### P-0050 A lamp post stood in his gateway (2026-12-31)
- **Seen:** `HeDrivesOutOfTheYardOntoTheRoad`: the jeep came to a stop at the gate and he was hurt. In a picture of the yard the post is plain to see.
- **Cause:** posts look for free ground, and the yard's walls are built after them. **Fix:** no post before the front of a house with a yard. **Guard:** that test.

### P-0049 The jeeps of the traffic, the police's too, were bright pink (2026-12-31)
- **Seen:** in a picture of GitHub's test round (`look_police.png`). No test had failed; the pictures of the rounds had not been looked at.
- **Cause:** a car's new paint was made anew, under the same name, for every part that wears it. Writing it the second time threw the first away, and the part painted with that had no material.
- **Fix:** one paint for the whole car. **Guard:** `PaintTests`: no prefab we make has a part without a material. And: after every test round its pictures are looked at, not only its list.

### P-0048 The saree thrown over her by the cloth solver was a rag (2026-12-31)
- **Seen:** crumpled heaps on her chest and back, skin and blouse through it everywhere.
- **Cause:** five metres of cloth as a net of 5 cm squares, folded and carried by hand-made holds: too coarse for folds a hand wide, and every finer net took hours.
- **Fix:** `Tools/blender/saree.py`: the last pass is cut from a form drawn tight over all she has on, its folds laid into it. **Guard:** the layers test on her.

### P-0047 Bus passengers and drivers threw an exception every picture (2026-12-31)
- **Seen:** GitHub's test round: `NullReferenceException` in `VillageMundu.HandsFree`, in two tests about traffic; code tests and pictures had shown nothing.
- **Cause:** who sits in a bus or drives is a villager with his `Person` taken off. The villagers had just been given `VillageMundu`, which needs it, and the lists of what is taken off were not told.
- **Fix:** both lists take it off first. **Guard:** the code test `WhoeverFoldsHisMunduIsSomebody`; the two play tests. (Not `RequireComponent`: put on before its `Person`, it made Unity add a second, empty one, and men on benches stood in walls.)

### P-0046 A fish swam in the mud (2026-12-31)
- **Seen:** `FishSwimInTheReservoirAndFleeFromASwimmer`: a fish 0.34 m under the bed. Now and then, on a slow machine.
- **Cause:** each fish asked for the bed every ninth picture. At few pictures a second a fleeing fish goes metres in that time, up a bank.
- **Fix:** the rule `FishDepth`: it asks again by how far it has gone, and does not enter water too shallow for it. **Guard:** `FishDepthTests`.

### P-0045 Cloth pressed her fingers in, and skin that no count saw (2026-12-31)
- **Seen:** in pictures only, the see-through test said 0: torn finger-tips; a fleck of skin on her thigh; skin through blouse and brassiere between her breasts.
- **Cause:** three: with arms down her hands touch the skirt, and what lies "under" cloth is pressed in; the count looked at the points of cloth and skin, never between them; the blouse, cut without room for the
  brassiere, pressed it in, that pressed the skin, and the skin folded over itself.
- **Fix:** hands are never pressed (`garments.hands`); the middles of edges and faces are looked at too (`garments.between`); the blouse is cut with room for what is under it.
- **Guard:** the layers test straight from Blender: `IDUKKI_LAYERS=1` and `Tools/dev/layers_islands.py`, eight sides, all movements, every layer in a flat colour. It is run on each garment before the next is begun.

### P-0044 A wheel off the tar stood against a step (2026-12-31)
- **Seen:** the owner: the road and its side "need to blend", so that a jeep that slips off gets back easily.
- **Cause:** the ground lies 12 cm under the road's surface so that it never shows through the tar, and nothing joined the two; at junctions a vertical curtain stood there.
- **Fix:** a shoulder of beaten earth with a collider, from the tar down to the ground (`RoadAndWaterBuilder.CreateShoulders`, and the skirt in `JunctionBuilder`); the painted earth reaches past its foot.
- **Guard:** the play test `AWheelRollsOffTheTarAndOnAgainWithoutAStep`.

### P-0043 The layers check took six gigabytes and stood still (2026-12-31)
- **Seen:** `Tools/dev/layers_check.py` on twenty moments ran for minutes, the machine swapping.
- **Cause:** every point of the picture was compared with every colour at once, in double precision.
- **Fix and guard:** strip by strip in single precision, half a minute; the comment in `layers()` says why.

### P-0039 His fingers were counted as his hips (2026-12-31)
- **Seen:** the layers test: the mundu's first part over the shirt at the left hip, and a bump in the cloth at both hips.
- **Cause:** the band the layers are measured from took all points of his body within 20 cm of the middle. Hanging at his sides, his fingers are nearer than that. Before,
  a hand passing in front of him had pushed the cloth out in the same way.
- **Fix:** `hull.trunk`: only hips and thighs, and between 0.70 and 0.93 m the boxer alone says how wide he is.
- **Guard:** used by the solver, the recording and the man's script alike; the layers test.

### P-0038 His boxer came through at the left hip, in the game only (2026-12-31)
- **Seen:** by the test the owner thought of (02:38): every layer in its own colour, his shirt among them. 69 of 224 pictures showed the boxer.
- **Cause:** his idle clip shifts the hips 7.5 mm; the cloth was calculated round hips in the middle. All earlier checks were made on the calculation, where the two
  agree, and without the shirt.
- **Fix:** `MunduMovement.Pose` puts the hips where the recording has them, blended in and out with it.
- **Guard:** `LayersPreview.Run` with `Tools/dev/layers_check.py`, step 6b of `ANIMATION.md`: run before he sees any movement with clothes. Mandatory for all layered
  clothes since 02:56 (rule 13 of `CLAUDE.md`).

### P-0037 One fault mended, others made: eleven places at once (2026-12-31)
- **Seen:** the owner, 02:15 and 02:17: after the front was closed, white cloth stood out through the shirt, the inner kara through the fold, the left thigh
  was bare, a dark patch lay behind. "You are breaking things when fixing something else."
- **Cause:** (1) the distances between the layers stood in three places (the solver, the recording, the man's script), so one moved without the
  others; (2) after a mend only the mended place was looked at; what he had approved before was not checked again; (3) layers were set in order
  only afterwards: in the calculation the fold passed through the first part; (4) the tuck drew the whole hanging corner up, and the thigh bare with it.
- **Fix:** one table of distances (`Tools/blender/hull.py`), measured from the tightest band round him, for cloth spans a hollow; the first part is a wall
  for the fold inside the solver; only a hand's breadth of the corner goes into the tuck.
- **Guard:** `fold_check.py`: every wish of his, with its time, is one line that measures the whole movement; `record.py` writes nothing while one is
  broken. A new wish is a new line **before** it is built. First run: 13 broken; the version he saw next: none of 34.

### P-0036 The kick opened the mundu in front up to his boxer (2026-12-31)
- **Seen:** the owner, 02:07, on a close picture: as the heel kicks the edge up, the front near the top swings open too and the boxer shows.
- **Cause:** in the cloth's calculation only the two top rows were held to him; all below hung free, so a pull at the hem opened it to the
  hip. A real mundu is wrapped tight, two layers deep in front, with the shirt over it: up there it does not move.
- **Fix:** what lies round him stays with him (`stay` in the solver and in the letting down): the front firm for 30 cm below the waist, free
  from 42 cm, the back for 6 to 16 cm. The shirt stands 14 mm off his skin from the waist down (`roomy` in `make_man.py`).
- **Guard:** the code test `TheFrontStaysClosedAsHeKicksItUp` reads every picture of the recording; the fault was only to be seen from close,
  so `CharacterPreview.Folding` takes `IDUKKI_CLOSE=1`, and that view is looked at before he sees anything.

### P-0035 Folded, the shirt had vanished into the mundu (2026-12-31)
- **Seen:** as he folded, white cloth lay over the shirt from the waist down; the owner marked it in six pictures. Let down again, the mundu's top came through the shirt.
- **Cause:** two layers were thought of (shirt over mundu, or mundu over shirt) and one swapped for the other. There are three, and their order never changes.
- **Fix:** in the recording and in the resting shape every point knows by its row whether it is the mundu's first part (kept within 5 mm of the skin where the shirt
  covers it) or what is lifted (kept outside the shirt's tail, 14 mm off the skin: his boxer lies between).
- **Guard:** the rule stands in the brief, the project skill and `Rules/Dress/Shown`; `ClothRecordingTests` measures that no point of the first part is outside a lifted one at the back.

### P-0034 A movement that took a whole evening and dozens of corrections from the owner (2026-12-31)
- **Seen:** the folding of the mundu was shown, corrected and shown again from 22:46 to 01:24. The owner: "I had to prompt so much to get my idea across; find the
  root cause and fix it."
- **Cause:** it was built from his words and a guess before a real one had been read picture by picture. What was understood was not said back to him first; it was
  judged from a distance and not at the hands; cloth was held where no hand was; one fault was repaired at a time.
- **Fix:** `docs/ANIMATION.md`: the order of work, the list to pass, the tools, and an entry for every hard movement.
- **Guard:** rule 12 of `CLAUDE.md` and `AGENTS.md`, the project skill, and the first line of "Any movement" above. Nothing is shown to him before the list in
  that file is passed.

### P-0033 The folded mundu: crumpled, too short, riding up, its border seen behind (2026-12-30, fixed 2026-12-31)
- **Seen:** shaped by formula, the folded mundu was an even tube with a curved kara; in Blender's own cloth it rode up his hips, sank into
  him behind and twisted like a wrung towel. The owner gave it 60 where 88 had been claimed.
- **Cause:** (1) Blender's cloth, measured: edges stretched to 1.7 to 2 times their length, 5 to 7 mm of trembling a frame at rest. Cotton does not
  stretch. (2) Lying on two surfaces at once (his body, and the boxer with its lining) it was pushed both ways. (3) The cloth was wrapped the
  wrong way round, so half a metre of loose hem was left over in front. (4) Hems were gripped at places from which the way to the tuck was too
  long or too short: what is too long crumples, what is too short flares. (5) Each hand had the wrong end of the cloth, and only the corner of
  the edge was tucked in, not the whole of it: that was the "pulling up pants" the owner saw in every version.
- **Fix:** our own solver (`Making~/mundu/fold_solver.py` in the locked folder): small steps, no give along the threads, his body and boxer as one distance field.
  One and a half turns round him, the outer end coming from behind round his right hip. The lifted edge is laid, from wherever it is by then,
  on the mundu's own waist edge with its border turned in. The order and the hands are the owner's (`docs/briefs/mundu-folding.md`).
- **Guard:** the solver prints stretch, trembling at rest and how low the fold hangs after every run: the median stretch is 1.00 to 1.02, it is at
  rest under 0.1 mm a frame, and the fold hangs half way between waist and hem. Before a garment is rated it is laid beside real pictures of
  the finished thing, not judged by its movement alone. For a movement of the hands, a film of somebody really doing it is read picture by
  picture **first**, noting which hand has which part of the cloth at each step; only then is anything built.
  `finger_gap.py` measures how far the fingertips are from the cloth they hold: under 10 mm in the middle of a hold. A lifted part of the
  cloth that no hand has is a fault, whatever it looks like (the back edge was lifted by the calculation alone, seen by the owner).

### P-0032 The library woman has no body under her swimsuit (2026-12-30; OPEN, being fixed)
- **Seen:** the owner: "the strap is tightening the body and the body shape is changing. Why?" Lumps and ridges under the
  brassiere: a knot between the cups, a ridge round her back, cords up her neck.
- **Cause:** Rocketbox `Sports_Female_01` wears a swimsuit top that is a sheet of her own surface (979 faces: cups drawn to a
  knot, strings, a tied band). Under it her skin has holes: there is no chest of her own. It had only been painted skin
  colour (P-0025) and hidden by taking skin away under clothes. Seen at once in a close look at her body alone
  (`IDUKKI_UPTO=body IDUKKI_LOOK="1.14,0.40"`).
- **Tried and failed:** smoothing the sheet (its strings level, but cups, knot and band stay, or it tears from the holes);
  taking it off and closing the holes with `holes_fill` (closed, 0 edges open, but the faces are large and the breasts put back
  by a formula came out as spikes: the fullness was measured from the wrong point).
  Also tried and failed the same evening: drawing the closed part, and then the sheet itself, onto the chest of the MakeHuman
  woman (CC0) fitted to her. The closed part is a tangle of faces; the sheet has free edges that tear. Five attempts, no clean
  surface: patching this mesh is the wrong way.
- **The owner's decision (2026-12-30, asked with the three ways open): go on repairing the library woman.**
- **Where the repair stands (attempt 7, `unstring`):** the sheet is joined to her skin all round (165 shared points, no open
  edge), so it is kept. Its cups are drawn straight back (from the front, as a height over her chest) onto the MakeHuman
  woman's chest (CC0), fitted so its breastbone lies on hers (measured above and below the breasts) and its breasts stand as
  far forward as the cups did (1.28 times as full as it comes). That gives two rounded breasts where the knot and the pinched
  cups were. **Still wrong:** a dark fold at the outer side of each cup (the sheet's faces overlap there; they are not open
  edges); the band round her back still shows as a dark line and the strings as pale ribbons (colour: the patch's picture is
  painted from the skin it joins in `unstring`, but the look did not show it: the changed picture is not the one rendered, to
  find); the relief of the whole patch is now flat in her normal map (`skin_tone.py`).
- **Next:** find why the repainted picture is not used; find where the band's faces take their colour; open the fold at the
  cups' sides (points drawn onto the chest must not cross: even them along the surface first); then her body alone, close,
  from three sides, must show nothing of a swimsuit before the inners go back on. Whole and closed, a natural shape, no
  explicit detail (told to the owner: it is never seen, changes no cloth, and would change the store rating).
- **Guard:** "Know before you start", people: every library body is looked at alone and close before anything is put on it; a
  body is not called whole until its mesh has no open edge and no garment's shape in it.
- **Where:** `unstring` in `Tools/blender/womens_wear.py` (parked and never used in the game; taken out on 2026-12-31, last in commit 167cd59), `Tools/blender/skin_tone.py` (`unsuited`).
- **Outcome (2026-12-30, 20:31, the owner: "this is not reaching anywhere, skip it with the inners attached to the body you already
  designed"):** her naked chest is not remade; the repair is parked (`IDUKKI_UNSTRING=1` runs it). She keeps the library's body and
  always wears her inners. Two more tries before that: a chest from MakeHuman set in, and its relief carried over on a grid; both
  left pinched forms. What did solve what was seen: only the swimsuit's strings and knot are laid even with her skin and take the
  picture of the skin beside them, and the hard-edge marks along its outline are cleared (`flush_strings`). The pale bands at her
  shoulders had been those marks, not paint and not shape.

### P-0031 Skin and inners seen through clothes (2026-12-30; ended on the women's inners; the men's clothes and the other pieces follow)
- **Seen:** the owner: "through the skirt I can see the inner; sometimes the skin"; again the same evening on the sitting brief,
  five brown patches marked in red: "this is not only for this one, all the dresses so far has this issue."
- **Cause:** cloth and skin are two thin surfaces 2 to 4 mm apart, each bent by the skeleton. Wherever the two bend differently by
  more than that gap, the skin lies in front of the cloth and is seen. The cloth is not transparent and draw order is not a cause.
  They bend differently when (1) their bone weights differ (the main cause; the marked patches came from evening the cloth's weights
  and not hers: 226 points through), (2) her own weights go in steps between large faces, (3) the cloth was cut from her raw surface,
  with its ridges and folds, (4) skin stands up between two points of the cloth. A cloth without an inside is a different fault:
  one looks into it from below or up an opening. Both have to be right.
- **Tried, not enough:** letting the cloth out pose by pose. It stands off as a frill (the brief's front, 24 mm) and the next pose
  opens another hole. Never more than 1 mm of it now.
- **Fix, for every garment, in this order:** (1) cut or lay it from an even form (`stretch.cloth_form`), never from the raw skin;
  (2) tight cloth takes the weights of the skin under it, point for point; if they are uneven, even the BODY's weights, never the
  cloth's alone (`even_hips`); loose cloth copies them only where it lies on the skin (within 3% of the body's size, facing within 35
  degrees) and fills the rest smoothly over the cloth (weight inpainting, Abdrashitov et al. 2023); (3) what lies under cloth is
  pressed in by up to 6 mm, nothing at the cloth's edge (`garments.press_under`); the body stays whole, and with a name the press is a
  shape that goes when the garment is taken off; (4) an inside within 3 cm of every edge (`stretch.lined`); (5) only if something
  is still through: the skin covered in EVERY pose goes into a part of its own that is not drawn while the garment is worn, a ring
  kept at each opening. Never for a mundu, pavada or saree: from below her legs would be missing.
- **Guard: the see-through test** (`garments.through`): eight moves (`garments.MOVES`), both ways (cloth under skin; skin standing out between the cloth's
  points), inside and outside by counting crossings. The sides that face her are not counted. Proved by breaking:
  `IDUKKI_BREAK=press,weights` must report points in every move (it does). Look as well as count: `IDUKKI_MOVE="sitting"`
  photographs any move. **A piece is not done until both are clean.** To come: the same check in the game's tests.
- **Measured (bra and brief):** before 35 standing, 60 sitting; now nothing in seven moves, sitting 6 points nearer than 0.5 mm, none through.
- **Measured (the man, his body whole, tried in a scratch copy, NOT in the game yet):** shirt 84 points through standing (12 mm) and
  up to 104, now none; mundu let down 119 sitting, now none; folded 157, now none. How: `go_with_skin` (shirt), `press_under`,
  then `press_until_clear` (skin pressed in only where a pose still lets it out). Until now his chest, hips and legs were switched
  off under cloth to hide it. The folded mundu with the shirt tucked in was looked at only when the
  owner asked (21:24): as he sat its lifted front sank into its own lower half. Three things were wrong: a garment was not compared with
  itself (now it is: `halves`); near the tuck the two halves lay 1 mm apart (now 4); the cloth began to bend with the thigh 4 cm below the
  waist, at the tuck, and not at the hip's joint (`mundu_weights`).
- **Between two garments** (tried and measured the same evening): pressing the lower one until the numbers were good, 22 mm, tore the
  shirt's button line and the mundu's pleats: only a picture showed it. A garment is pressed only where it is wholly covered and by no
  more than 8 mm (`hidden_under`); where one lies on another both take the same weights (`weigh`); and as he sits what lies on top rises
  over the lap by a shape of its own, "Sits", which the game must bring in as his hips bend (`rises_as_he_sits`, `press_layers`).
  Still open: the kara is a little crumpled as he sits; 12 points of the shirt; his boxer is only painted; nothing of this is in the game.
- **Sources read:** MeshTailor (MIT; under `external/`, updated daily; `rig_core.js` covered / inpaintWeights, `drape_core.js` tipsOut); UMA mesh hiding; avatar makers'
  "shrink" shapes. Ideas used, no code copied.
- **Where:** `Tools/blender/garments.py`, `Tools/blender/womens_wear.py`, `Tools/blender/make_man.py` (`person`).

### P-0030 One failed code test hid every play test (2026-12-30)
- **Seen:** the owner: "if one test case fails it should not stop. The entire test case should be run first, then you know all
  the failures. Otherwise that is a design flaw."
- **Cause:** `Tools/ci/build_game.sh` ran the code tests and then the play tests, and left at the first kind that had a
  failure. Within one kind Unity always ran every test; but a single red code test meant the play tests were never run, so
  their failures came to light one push later, each costing a build.
- **Fix:** both kinds are always run to the end; every failed test of both is listed together at the end of the log and in
  `test-failures.txt` (in the `logs-tests` artifact); the run is red if anything failed.
- **Guard:** tried on made-up results before pushing (a failure in each kind: both listed; a clean round: passes). The rule
  is in the project skill, "Where tests run".
- **Where:** `Tools/ci/build_game.sh` (`run_tests`), `.github/workflows/build.yml` (artifact list).

### P-0029 A skill the owner sent was only half read (2026-12-30)
- **Seen:** the owner asked "did you go through all four links?". On checking again, a second skill on exactly the work in hand
  (`simulate-character-cloth`) lay beside the one that had been read, unread.
- **Cause:** the link named one skill; the repository was added and only that skill opened. The rest of its folder was not listed.
- **Fix:** the folder listed and searched; the second skill read and written into the project skill and the brief.
- **Guard:** in the project skill, "External skills": when a repository is added, its folder is listed and searched for the
  topic (`grep -rliE "<topic words>" --include=SKILL.md`), and every hit is opened, not only the one the link names.
- **Where:** `.claude/skills/idukki-game/SKILL.md`, `docs/briefs/womens-dress.md`.

### P-0028 The saree left her front open (2026-12-30)
- **Seen:** the owner: "that is not how it is worn; the front must be covered, from one side over the chest and over the shoulder".
- **Cause:** it was laid from a written description of the drape. The description says "up across her chest to her left
  shoulder"; from that a narrow band was made whose lower edge climbed with its upper edge. Pictures show at once that the
  whole width hangs below the border line and covers chest and waist, and is gathered only at the shoulder.
- **Fix:** reference pictures fetched and looked at (a drape diagram, front and side views); the cloth's lower edge now stays at
  her hip until the shoulder; the pallu hangs to the knee; what the pictures show is written in `docs/briefs/womens-dress.md`.
- **Guard:** the standing rule "Model from pictures, never from a guess" in the project skill, and "Know before you start".
- **Where:** `Tools/blender/saree.py`, `pallu.py`.

### P-0027 A comment put in the middle of a line switched off half a garment (2026-12-30)
- **Seen:** the two women in churidars stood in a top and a swimsuit: no skirt to the kameez, the skin under it not taken away.
- **Cause:** the tailoring scripts chain statements on one line with `;`. A `# comment` was added after the second statement of
  such a line; everything after it on that line (the skirt, the rule that hides skin) became part of the comment. Nothing failed.
- **Fix:** the comment moved to the line's end. The line was caught only because the picture was looked at before the push.
- **Guard:** in `Tools/blender/*.py` a comment goes at the END of a line or on a line of its own, never between statements; before
  committing, `grep -nE '#[^"'"'"']*; *(made|hidden)\.append' Tools/blender/*.py` must find nothing. And the standing rule: every
  remade person is looked at in `CharacterPreview.Women` or `.Men` before a push.
- **Where:** `Tools/blender/make_people.py`, the `churidar` line.

### P-0026 The pallu went up over her head; the pavada showed through the saree (2026-12-30)
- **Seen:** the end of the saree stood up beside her head; dark patches of the underskirt on the saree at her hips and at the hem.
- **Cause:** (1) her shoulder's top was looked for by a ray from above her head, and the first thing it met was her hair. (2) The
  pavada was laid a few millimetres inside the saree and then "let out" to clear her skin with every other garment; a coarse
  skirt let out to the skin at the hips comes through a fine cloth lying on the same line. At the hem its lowest ring, which
  follows the legs a little differently, came out in front.
- **Fix:** (1) the ray starts just over her shoulders. (2) The pavada is laid a centimetre and more inside the line the saree
  hangs on, ends above the ankle, and is marked `laid`: nothing lets it out again (her skin under it is taken away, so it has
  nothing to clear).
- **Guard:** `CharacterPreview.Women` after any change to her clothes; the rule is written in "Know before you start": a garment
  that lies under another is laid inside it and kept out of the letting-out.
- **Where:** `Tools/blender/womens_wear.py`, `Tools/blender/make_man.py` (`person`).

### P-0025 Taking the swimsuit's strings out of the woman's mesh left holes (2026-12-30)
- **Seen:** two black gaps at her collar bones, carried into the cloth sewn over them.
- **Cause:** the library's woman wears a swimsuit top. It looked like a shell of its own; it is not. Cups and strings are her own
  surface with cloth painted on it (the mesh is three pieces: her, and two eyes).
- **Fix:** nothing is cut out. Its patch of the body's picture is painted as plain skin (`skin_tone.py`, tone `"fair": 1`); the
  strings painted on her skin elsewhere are painted over with the skin beside them (`unstrapped`).
- **Guard:** before cutting anything out of a library body, count its pieces (a ten-line check; it is in the entry's commit
  message). Written in "Know before you start".

### P-0022 A stout man was no stouter (2026-12-30)
- **Seen:** the belly's bone was scaled 1.16 times and the picture showed the same man.
- **Cause:** two things. A bone's scale set on a Humanoid is put back to the avatar's own when the Animator binds. And on this
  skeleton the lowest spine bone carries almost nothing: the belly hangs on the two bones above the hips.
- **Fix:** the girth is built into a copy of each of his meshes by changing the bind poses of `Spine` and `Spine1` (hips and chest
  by less), about the bone, wider and more so deeper: `PeopleFactory.Widen`. It costs nothing while the game runs.
- **Guard:** the preview `CharacterPreview.Men` puts the stout and the thin man beside the others: look at it after any change.
  **No test yet** measures a man's girth (to be written with N9's next part: waist width of `Man_Stout` against `Man_Mundu`).
- **Where:** `Editor/World/PeopleFactory.cs`.

### P-0007 Looking at one new movement took 55 minutes (2026-12-30)
- **Seen:** the owner: "55 minutes is just not acceptable at all. Maximum I can give you 5 minutes to 10 minutes."
- **Cause:** three things. It was filmed twice inside the whole running game, which has no graphics card here. A changed clip made
  `CharacterFactory` delete and recreate the animator, which gave it a new GUID, so every prefab had to be imported again (5 min).
  And the quick preview that existed was not used.
- **Fix:** the animator is rebuilt in place (same GUID; a changed clip needs only `CharacterPreview.Remake`, 33 s). The quick preview
  plays any clip on him as the game does and prints head heights (`IDUKKI_CLIPS=... CharacterPreview.Clips`, 40 s). Film scenes draw
  only him and every fourth frame.
- **Guard:** `docs/CHARACTERS.md`, "Looking at a clip: ten minutes at most" (the order of the three looks and their times).
- **Where:** commit `4d89c57`; `Editor/World/CharacterFactory.cs`, `CharacterPreview.cs`.

### P-0008 A clip's height correction went the wrong way, and the preview did not show it (2026-12-30)
- **Seen:** he sank deeper after a "lift" of the swim clip; the preview showed no change at all.
- **Cause:** Unity's `heightOffset` (clip "level") counts downward. And the preview sampled the clip with root motion, which the
  game does not use, so it did not show what the game shows.
- **Fix:** negative offsets lift; the preview plays clips through a PlayableGraph on his animator with root motion off.
- **Guard:** the preview prints his head height against the water line (`IDUKKI_PERSON clips ... head a-b m water w`): read the
  numbers, do not trust the sign.
- **Where:** `Editor/Art/AssetImportRules.cs`, `Editor/World/CharacterPreview.cs`.

### P-0010 A licensed movement nearly went into the public repository as a plain file (2026-12-30)
- **Seen:** the wish to commit Mixamo's FBX files so that the GitHub build has them.
- **Cause:** Adobe allows Mixamo movements in a game and forbids handing out the files; the repository is public.
- **Fix:** decision 0010: plain files only in `Art/Characters/Licensed/` (ignored by git); `LicensedAssets/` holds AES-256 copies;
  the build unlocks them with the secret `LICENSED_ASSETS_KEY`; without the key our own movement of the same name is used.
- **Guard:** `.gitignore` for the Licensed folder; `Tools/dev/licensed.sh lock` writes a manifest of hashes; the build prints
  `Licensed movements: unlocked N files` or `NO KEY`. New files: lock before the commit, and count the files in that line.
- **Where:** `docs/decisions/0010-licensed-movements-are-locked.md`.

## Water

### P-0004 He dived head first onto the jetty (2026-12-30)
- **Seen:** jumping while still on the jetty, he went head down and hit it.
- **Cause:** the depth check asked only "how deep is the water at this place" and the water lies under the jetty too.
- **Fix:** `WaterAround.Depth` gives 0 where something solid lies between him and the surface, and the dive looks only at the place
  he will be over in 0.7 s, not at where he stands.
- **Guard:** the film scene `dive` starts on a jetty over the water; the code test `NobodyGoesHeadFirstIntoShallowWater...` covers
  shallow, standing, flipping and dry ground. **Not guarded by a test yet: the solid-over-water case itself** (it needs the engine's
  ray; a play test is to be written with the water system's move in N13).
- **Where:** `Runtime/Player/WaterAround.cs`.

### P-0005 In the film he seemed to swim in the air (2026-12-30)
- **Seen:** from above the water line the film showed him making strokes over nothing.
- **Cause:** the test tank (`Tank()` in `WaterPlayTests`) is water to swim in with no surface drawn.
- **Fix:** the film scene lays a see-through sheet at the water line for its own length.
- **Guard:** written in "Know before you start". Any new film scene with water seen from above does the same.
- **Where:** `Tests/Play/MovementFilmTests.cs`, scene `dive`.

### P-0019 In a vehicle in the river he could not get out until it lay on the bed (found 2026-12-30, fixed the same day)
- **Seen:** the owner, playing: he drove into the river and sat locked in; only when the vehicle reached the bottom could he get out.
- **Cause:** two conditions written for land. `PlayerSession.CanGetOut` let him out only under 5 km/h, and a vehicle the river
  carries or that sinks is faster. And `GetOut` looked for ground within 1.6 m under the vehicle to put his feet on; over deep
  water there is none until it lies on the bed.
- **Fix:** a rule, `Rules/Vehicles/Alighting`: in water he can swim in he gets out at once, whatever the vehicle does, and comes
  out afloat beside the door (`WaterAround.Afloat`); on land the 5 km/h and the 1.6 m stay. The session only asks the rule.
- **Guard:** four code tests (`AlightingRulesTests`) and a play test for GitHub, `OutOfAJeepTheRiverCarriesHeGetsAndSwims`.
  Not yet played by the owner in the real river.
- **Where:** `Rules/Vehicles/Alighting.cs`, `Runtime/Player/PlayerSession.cs` (101 decisions down to 100), `WaterAround.cs`.

## Gameplay code

### P-0009 Two lines of glue made the architecture test fail (2026-12-30)
- **Seen:** `ArchitectureTests`: `PlayerBody` grew from 132 decisions to 134.
- **Cause:** a guard `if (seated || !_walker)` was written in the component around a call into a rule.
- **Fix:** the call was folded into a branch that already existed; later the choice itself moved into the rule and the component
  came down to 131.
- **Guard:** `ArchitectureTests` (never loosened). The way that always works: the component makes one call, the rule decides.
  When the count falls, lower the number in `docs/standards/components-holding-rules.txt` to exactly what the test reports.

### P-0011 An allocation test failed on code that allocates nothing (2026-12-30)
- **Seen:** `Is.Not.AllocatingGCMemory()` failed for a rule's step; and before that the constraint was "missing".
- **Cause:** the first call of anything is prepared by the runtime, which allocates. The constraint lives in
  `UnityEngine.TestTools.Constraints`.
- **Fix:** call once, then measure; `using UnityEngine.TestTools.Constraints; using Is = UnityEngine.TestTools.Constraints.Is;`.
- **Guard:** the pattern is in `WaterRulesTests.TheWaterRulesOfTheBodyAllocateNothing`: copy it.

## Tests

### P-0021 A world test broke when some men went bare-chested (2026-12-30)
- **Seen:** `PeopleStandOnTheGroundClearOfWallsAndVehicles`: "Sequence contains no matching element".
- **Cause:** the test took every person's part named `Clothes` among the parts that are drawn. The men moved onto the library's body
  keep every garment as a part and switch off what they do not have on; a man without a shirt has no `Clothes` drawn.
- **Fix:** the test reads the parts that are switched off too (`GetComponentsInChildren<SkinnedMeshRenderer>(true)`); what it asks
  ("they are not all dressed alike") is unchanged.
- **Guard:** the test itself now has bare-chested men in its world. Written in "Know before you start": a person's parts are found
  with `(true)`, because what he does not wear is there and switched off.
- **Where:** `Tests/Editor/WorldRulesTests.cs`.

### P-0017 The birds test failed for a bird that flies low by design (2026-12-30)
- **Seen:** "birds fly above 5 m" failed for the kingfisher.
- **Cause:** the test used one height for every kind; the kingfisher's own figures are 2.5 to 6 m.
- **Fix:** the test takes the least height from the kind's own `HeightMin`.
- **Guard:** the test itself. A test's number comes from the design figure of the thing tested.
- **Where:** commit `ad7daed`, `DrivingPlayTests` (birds).

## This workspace

### P-0012 A test chain died without a word (2026-12-30)
- **Seen:** a detached Unity run was gone; no result file.
- **Cause:** this cloud workspace restarts when a reply ends; every background process dies. Files stay.
- **Fix:** the turn is kept open while Unity runs (poll the result file inside the same turn).
- **Guard:** project skill, "Setting up a fresh cloud Linux workspace" and this page's "Know before you start".

### P-0013 `UNITY WAS RUNNING` and nothing happened (2026-12-30)
- **Seen:** `/tmp/u.sh` ended with exit code 1 and that line; the step after it used old results.
- **Cause:** the Unity of the step before had not ended yet (it writes its files for a few seconds after its "done" line).
- **Fix:** wait until no Unity process is left before the next one:
  `while pgrep -x "Unity|Unity Main Thre" >/dev/null; do sleep 3; done`.
- **Guard:** the wait is part of every chain script; a chain is one script with `&&`, never a second chain waiting for the first.

### P-0014 The built game's self-photographs never finished (2026-12-30)
- **Seen:** `Tools/dev/shots.sh` ran on and on.
- **Cause:** without a graphics card the Linux player draws at about 0.4 frames a second here.
- **Fix:** stopped after reading its log; the pictures it had made were right. Editor previews and the film are used instead.
- **Guard:** none possible here; on a machine with a graphics card the script is the right check. **Open** in that sense.

## GitHub build

### P-0058 "There was a problem parsing the package" on the owner's phone (2026-12-31, **to be confirmed by him**)
- **Seen:** iQOO Neo7 Pro, Android 16: the APK tapped inside the downloaded zip, in the RAR app.
- **Cause:** most likely the zip: GitHub wraps every download in one, and Android's installer could not read 460 MB out of it. The file
  itself was looked over and is sound (every part whole, signed for Android 7 and later, `resources.arsc` stored and aligned, arm64,
  Android 10 and later, its activity exported).
- **Fix:** the Android job uploads `IdukkiOpenWorld.apk` as it is (`archive: false`), so the phone downloads the package itself.
- **Guard:** the start check takes down that same bare file and looks it over with Android's own tools.

### P-0023 No full test round finished all day (2026-12-30)
- **Seen:** six pushes in one day; every run's `tests` job ended "cancelled". Faults in play tests stayed unknown.
- **Cause:** `concurrency: cancel-in-progress` stood on the whole workflow, so each push stopped the run before it, test round and
  all. A round takes longer than the time between two pushes of a working day.
- **Fix:** concurrency is set per job. `game`: the newest push stops an older build. `tests`: a round that is running is never
  stopped; of the rounds waiting, GitHub keeps the newest.
- **Guard:** the comment at the top of `.github/workflows/build.yml`. After a push, `gh run list` must show the older run's
  `tests` still in progress, not cancelled. First checked with the push that brought this change.
- **Where:** `.github/workflows/build.yml`.

### P-0015 The build ran without the new secret (2026-12-30)
- **Seen:** the owner added `LICENSED_ASSETS_KEY` while a build was running; that build had no key.
- **Cause:** a run reads its secrets when it starts. And `concurrency: cancel-in-progress` means a push cancels the run in progress.
- **Fix:** a new push (or `gh workflow run build.yml --ref main`) after the secret was saved.
- **Guard:** the build prints `Licensed movements: unlocked N files` or `NO KEY`: read that line on the run's page before telling
  anyone the build has the movements.

### P-0016 A local Linux build changes project settings (earlier, kept true)
- **Seen:** `git status` shows `Game/ProjectSettings` (and `Game/Assets/Settings`) changed after a build here.
- **Cause:** the editor rewrites them for the Linux target.
- **Fix and guard:** before every commit: `git checkout -- Game/ProjectSettings` (and `Game/Assets/Settings` after a Linux build;
  delete `Game/ProjectSettings/Packages` if it appears). Written in the project skill's commit steps.

## Other

### P-0018 "The Mixamo files cannot be fetched" was wrong (2026-12-30)
- **Seen:** signed in to Mixamo in the cloud browser, a download stayed on the browser's server and never reached this workspace.
- **Cause:** the cloud browser's downloads are not this workspace's files. The agent does not take logins out of a browser itself.
- **Fix:** the owner exported his own cookie file; only the Adobe and Mixamo lines are copied (outside the repository) and
  the owner's private Claude skill `idukki-game-logins` (never in this repository) uses them in an ordinary headless Chrome: `probe`, `search "<words>"`, `get "<Name>|<description>"`.
- **Guard:** `docs/CHARACTERS.md`, "Licensed movements"; the cookie file never goes into the repository and its values are never
  printed.

### P-0081 The check before a push said "clean" with an error in the code (2027-01-01)
- **Seen:** a class that could not be found (`FarForest`), told by another tool; `Tools/lint/lint.sh` said "ok C# types, clean" two times running.
- **Cause:** the errors went through `tee | grep -q .`. With `pipefail`, `grep -q` ends at the first line, `tee` then fails on the closed pipe, and the failing pipe was read as "nothing
  found". It depends on timing, so it had worked when it was tried.
- **Fix:** the errors are kept first and looked at after.
- **Guard:** `Tools/tests/test_checks.py` gives the check a wrong file and wants it refused. GitHub's Unity compile stands behind it.

### P-0080 The second man took the first one's skin (2026-12-31)
- **Seen:** by `CharacterTests` after another person had been tried as the player: "under cloth there is no skin that could come through it", 64,698 where 12,444 was the whole man.
- **Cause:** the parts of a body that the importer makes (what is left of the skin under each way of dressing) were written under one name for everybody. With one man that
  never showed; with a player and a village man of different bodies the later one overwrote the earlier.
- **Fix:** each person's parts lie in a folder of his own (`Generated/Characters/<Name>/`).
- **Guard:** the same test, for whoever the player is; trying a second person is part of `docs/CHARACTERS.md`, "A new person".

### P-0079 Forty-seven settings could no longer be stored (2026-12-31)
- **Seen:** while the files were being divided, not in the game: `[SerializeField] readonly float`.
- **Cause:** the clean-up of the same day followed an analyser's advice, "make it readonly", on fields only Unity writes to. Unity does not store a readonly field: a value set
  in the Inspector or by the world builder would have been lost without a word. None had been set, so the game played the same.
- **Fix:** `readonly` taken off all 47.
- **Guard:** the pattern `no-readonly-serialized` in `Tools/lint/rules`, before every push.

### P-0078 The scripts for people were broken by a tidying of Python (2026-12-31)
- **Seen:** when the women were made again with the divided scripts, to compare: an error about points that cannot be gone through.
- **Cause:** a linter's "`.keys()` is not needed" is true of a dictionary, not of Blender's list of a point's weights, which only looks like one. Dividing a long function also left
  one value behind (`hull`). Neither is seen by a check of form or types, and nobody had run the scripts after the change.
- **Fix:** the weights are read with `.items()`; the outline is handed on.
- **Guard:** `Tools/dev/same-models.sh` makes the models with the old and the new scripts and holds them side by side; `docs/standards/CHECKS.md` asks for it after any change to
  `Tools/blender`. The calculations that need no Blender have quick tests (`Tools/tests`), which run before every push.

### P-0076 A small function made in a loop used the loop's last value (2026-12-31)
- **Seen:** by the new check, not by eye: in the vessel shop five rows of pots should have five sizes; all had the last one.
- **Cause:** Python looks a loop's variable up when the function is called, not when it is made (`[lambda: pot(size) for size in ...]`).
- **Fix:** the value is bound as it is made (`lambda *q, size=size: ...`). The model in the game still has the old pots; it changes when the shops are next made.
- **Guard:** Ruff's rule B023, before every push.

### P-0077 On a bridge he dived at the railing and could not get over it (2026-12-31)
- **Seen:** GitHub's play test `OverABridgeParapetIsDownIntoTheRiverAndHeSwimsOut`, after the river was made wide: jump at the parapet left him walking.
- **Cause:** jumping towards deep water starts a dive (P-0075), and nobody asked whether anything stood before him: he leapt at the railing and slid down it.
- **Fix:** `HeadFirst.TakesOff` wants the way free; what can be climbed is climbed first.
- **Guard:** `RiverSizeTests` (the railing) and the play test that found it.

### P-0075 The river could not be swum in, and he never dived (2026-12-31)
- **Seen:** the owner, 19:58: "there is no way to swim in that ... and I didn't see any dive animation".
- **Cause:** the river was 14 m wide on paper, a road beside it squeezed it further, and the bed was cut 1 to 2 m deep: he stood everywhere. A dive asked for a run-up and for
  1.8 m of water ahead, so it could never begin.
- **Fix:** `Rules/Water/RiverSize`: 36 to 54 m from bank to bank (never under 28), 3.6 to 6 m deep; a road makes room for the river, not the other way round. Jumping while he goes
  towards deep water, or the key or button for diving on the bank, takes him in head first (`HeadFirst.TakesOff`).
- **Guard:** `RiverSizeTests`; every import writes for each square how broad the river is where a man must swim (`IDUKKI_RIVERS`); play test
  `FromTheBankOfTheRiverHeJumpsInHeadFirstSwimsAndTreadsWater`.

### P-0073 The first picture of a throw-away scene is unlit and black (2026-12-31)
- **Seen:** the layers test counted 39,517 points of innerwear on one woman, in the very first picture.
- **Cause:** not innerwear: the whole figure is black there, because the first render of a new scene has no light yet.
- **Fix:** none in the clothes. **Guard:** a count in picture `_0_0` alone is looked at before it is believed; preview tools render once before the first picture that is kept.

### P-0072 Play tests asked for what had been changed on purpose (2026-12-31)
- **Seen:** round 52961937803: "at the rim he runs" and "his shirt and his mundu" failed, though nothing was broken.
- **Cause:** the stick had been made to walk only (running has its button), and the folded mundu no longer is cloth (P-0071). The code tests went with the change; the
  two play tests, which run only on GitHub, were forgotten. The cloth test also trusted that the test before it had left the mundu down.
- **Fix:** they ask for what holds now: walking up to the rim, running by the button, running on after a slide; the cloth test lets the mundu down itself.
- **Guard:** when behaviour changes, search `Tests/Play` for its words in the same change (`grep -rn "<control or garment>" Game/Assets/_Project/Tests/Play`). A play test
  sets up what it needs and trusts nothing left by another.

### P-0020 The HUD is broken on the owner's PC (**open**, backlog N19)
- **Seen:** the owner, 2026-12-30: text over the screen at the start, worse after Esc.
- **Cause:** not known. Not reproduced here (the Linux game's log shows four UI documents with their style sheets loaded). Our own
  checks start with `-screen-fullscreen 0`, so full screen and choices saved by older builds are untested here.
- **Next:** the newest file from the `Logs` folder beside the `.exe`, with F8 pressed while the screen is wrong.
- **Guard:** none yet.
