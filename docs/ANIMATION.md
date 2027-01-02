# Animations: how a hard movement is made, and every one we made

Open this first, before any new movement of a person: especially one where hands hold something (cloth, a rope, a tool, a child's hand, a door).
Asked for by the owner on 2026-12-31, after the folding of the mundu took a whole evening and far too many messages from him.
It has three parts: **how to do it** (binding), **the tools**, and **the book of movements**, where every hard one gets its entry when it is done.

Related: `docs/CHARACTERS.md` (the bodies, clips, how to look at one), `docs/PROBLEMS.md` ("Any movement"), decision 0010 (what is kept locked).

## Why the first one took so long (the root cause, so that it is not repeated)

**It was built before it was understood.** The owner's words were turned into a guess of the movement, and the guess was built, shown and
corrected, again and again. When his own video was at last read picture by picture, noting which hand has which part of the cloth at every
moment, most of it came right in one run. That study was the first step and was done last.

What made it worse:

1. The steps as understood were never written down and shown to him **before** building. He could only correct finished work.
2. It was judged as a whole man from a distance. The faults were at the hands and the tuck, and are only seen close.
3. The calculation held cloth in places where no hand was. It looked plausible, was wrong, and he had to find it.
4. One fault was repaired and sent at a time. Every step should have been laid beside the real one first, all of them, and then sent.
5. Old pictures were looked at as if they were new, and films were made before single pictures were right. Both cost time he waited through.

6. **One thing was mended and another broken by it** (the owner, 02:17: "you are breaking things when fixing something else"). The same distances stood in
   three files, and only the mended place was looked at. See step 6a; the whole story is P-0037.

## How to do it (binding)

**1. See it really done.** A film of a real person doing exactly this, whole body, hands visible. If there is none good enough, ask the owner to film
himself or somebody: one minute of film saves hours. It is used to learn from, never traced, never put into the project.

**2. Read it, before any tool is opened.** Five pictures a second, in sheets with the time on each picture (`FPS=5 Tools/dev/study_video.sh <file>`).
Look at **all** sheets, to the end: the second time somebody shows a thing is usually the real one. Is it filmed in a mirror? Check left and right
against his words. Then write the table, one line for each moment something changes:

| time | right hand: where, holding which part | left hand: the same | feet, trunk, head | what the cloth (or thing) does, and which hand causes it |
|---|---|---|---|---|

**3. Show him the table in plain words, and go on.** "This is what I understood: 1 … 2 … 3 …". Corrections to a list cost a minute; corrections to a film cost an
hour. He does not have to answer for the work to continue.

**4. Build it in pictures, not in films.** Ten to twelve key pictures, front and back, and **a close look at every place where a hand meets something**
(`tuck_zoom` in the mundu's folder is the pattern: 36 cm across the picture). A film is made only when every key picture is right.

**5. Pass these before he sees anything:**

- [ ] Every line of the table laid beside the same moment of the real film.
- [ ] Nothing is up, held or moving that no hand (or foot, or its own weight) holds or moves. Ask of every raised part: *who has it?*
- [ ] Fingertips on what they hold: measured, under 10 mm in the middle of every hold (`finger_gap.py`).
- [ ] Palms face the way a real one does (at the waist: to the body). Fingers close, slide, roll and push; no open claw near the cloth.
- [ ] Hands and arms do not pass through each other, the body or the cloth. When they cross, one goes over and one under.
- [ ] What goes *inside* something is seen to: it covers the edge it goes over and is gone behind it. An unbroken edge above it reads as "stuck on outside".
- [ ] It ends at rest: nothing trembles (under 0.2 mm a picture), nothing hangs in the air before it falls.
- [ ] The see-through test, if clothes are in it, in every way he can be dressed.
- [ ] **The layers test (6b), wherever one thing lies over another: every layer its colour, eight sides, all moments, no fault left.**
- [ ] The time stamp of every picture looked at is newer than the calculation it shows.

**6. When he marks a fault,** find what it has in common with the other steps and look for the same fault everywhere before sending again. Say back in
one sentence what he means before building it (above or below, inside or outside, level or upright, his left or the picture's left).

**6a. Nothing approved is ever broken again.** Every movement has one check that holds **everything he has asked of it**, a line each, with the time he
said it, measured over all pictures (`fold_check.py` is the pattern: 34 lines). A new wish becomes a new line first, is seen to fail, and is then built.
The check runs by itself at the end of every calculation, and **nothing is written for the game while one line is broken**. A line is never loosened to get
through; if its measure is wrong (compare with the version he approved), say so in it. After the numbers, the quick view (`fold_quick.py`, 2 seconds,
first part tan and folded part white) and the close view in Unity (`IDUKKI_CLOSE=1`) are both looked at, all pictures, not only the mended one.
**6b. The layers test. Mandatory for every movement and every garment where one layer lies over another** (the owner, 2026-12-31 02:38 and 02:56: "this kind of test is
mandatory going forward"). On the real person in Unity, wearing **everything** that belongs to that way of dressing, each layer gets a flat colour of its own, and cloth
that can be seen from both sides gets one for each side. The colours are for the test only; the real textures do not change.

| Layer | Colour | Where it may be seen |
|---|---|---|
| Skin | brown | where no cloth lies |
| Innerwear: boxer, brief, brassiere | black | **never**; one exception, the owner's (2026-12-31): seated with the mundu folded up, the boxer from straight in front is normal |
| Shirt, outside / inside | blue / cyan | outside always; inside only up the open tail or sleeve |
| Mundu or kaili, first part, outside / inside | red / pink | below the shirt; **never over the shirt, never through the fold** |
| Mundu or kaili, lower half, outside / inside | orange / yellow | orange let down; yellow when folded up, over the shirt |
| Pavada, outside / inside (never folded up) | green / light green | under the saree only: a rim at the hem at most |
| Blouse, outside / inside | violet / lilac | above the saree; inside never |
| Saree, one side / the other | white / grey | grey only where a fold really turns |

How: photograph eight sides and at least fourteen moments, and all once more without the outer garment, so that it is known what should be covered. For the mundu:
`IDUKKI_MOMENTS=14`, `LayersPreview.Run`, then `Tools/dev/layers_check.py <pictures> <results> 14`. It counts the wrong places, makes a heat map and enlarges the worst.
**Every colour out of its place is a fault, not only the worst one** (the owner, 03:10 and 03:11: "I don't want to repeat myself and mark the images again"). A patch
of any colour inside another one counts, however small: red or black in blue, cyan anywhere, orange in yellow once he folds, yellow in red. The test must know every kind of
patch; when he marks one it did not count, **the test is mended first, then the cloth**. All of them are found, listed and mended by us, round after round, until the list is
empty; he is never asked to mark a picture and never sent one with faults in it that are not named.
**Old pictures are deleted before a test,** so that a test that did not run cannot look like one that did.
**Look at the enlarged places, not only at the count.** Find and mend every one without waiting to be told; then run the whole test again. He sees the movement only when
it finds nothing, or when what is left is named to him. A new garment gets its row here and its colours in the test **before** it is made.
**Cloth that the engine moves is tested in the running game** (`ClothesInPlay.Begin`, `-idukki-clothes`; with `-idukki-as-he-is` in his real clothes): `Cloth` stands still
while the game does, and all tests passed on a man whose legs came through on the owner's phone (P-0070).
A test without everything he or she wears proves nothing: the first one had no shirt and missed the worst fault (P-0038).
**A number that two steps need stands in one place** (`Tools/blender/hull.py` for the layers of clothes).

**7. Into the game as one recording** when hands hold something: body, fingers and thing together, played by one clock. A clip put on a body by Unity's
Humanoid shifts the hands by centimetres, and the fingers miss. When it begins, how long it takes and what ends it is a rule with tests.

**8. Write its entry below, in the same change.** What the film showed, how it was made, numbers that worked, what failed.

## The tools

| For | Use |
|---|---|
| Taking a film apart | `FPS=5 Tools/dev/study_video.sh <file>`; a depth picture (Depth-Anything-V2 small) where it is unclear what lies in front |
| Cloth | Our own solver (`fold_solver.py`, 25 to 40 s a run): no stretch along the threads, layers that push each other apart, his body as a distance field. Blender's cloth stretched to twice its length and trembled; it is not used for this |
| Body and hands | Blender, posed by code: two-bone arms and legs, `palm_in`, `grip_hand` (five fingers, each closed as far as asked), then the hand moved until the **pinch**, not the knuckle, is where the cloth is |
| Pictures | `fold_keys.py` (key pictures), `tuck_look`, `tuck_zoom` (close), `fold_film.py` (film, only at the end) |
| Measuring | `finger_gap.py`; the solver prints stretch, trembling and how low the cloth hangs |
| Into Unity | `record.py` writes `MunduMoves.bytes`; `ClothRecording` reads it, `MunduMovement` plays it, the rule is `Rules/Dress/Folding` |
| Looking in Unity | `CharacterPreview.Folding` (40 s); `CharacterPreview.Clips` for all other movements (`IDUKKI_FOLDED=1`, `IDUKKI_CLIPS=Swim,Run`) |

The scripts and recordings of our own movements are locked like the bought ones (decision 0010): `Licensed/Making~/<movement>/`, opened with the key by
`Tools/dev/licensed.sh`. This file says how; the locked folder holds the thing itself.

**Working fast:** pose only the hands when only the hands changed (`HANDS=1`, 20 s instead of minutes); keep a copy of every version he liked
(`keep/`); start long films apart from the work and go on meanwhile; new pictures into a new folder, so that no old one is among them.

## The book of movements

One entry for every movement that was hard. Newest first.

### Folding the mundu (madakki kuthu), 2026-12-30 and 31

- **Asked:** `docs/briefs/mundu-folding.md`, with every correction and its time. **Kept in:** `Licensed/Making~/mundu/`.
- **Seen in the real one:** the kick lifts one side only; the other hand goes behind the back **to the first hand** and runs along the edge to its end;
  arms wide with one end of the cloth in each hand; right end past the navel; left end across it; its end rolled and pushed to the centre, over the
  tight edge of the right piece and down inside it, a little below the waist; the fingers from above.
- **How it is made:** 118 x 101 points of cloth, 1.9 m by 1 m, 194 pictures at 30 a second. The hands' ways are written as keys (time, place); the cloth
  is held where the pinch really is, also when the arm does not reach as far as planned. The sliding hand holds only the 15 degrees of edge it is
  passing. The lifted edge is laid on the mundu's own waist line from wherever it is by then, 6 cm lower in front. The end is rolled
  about an upright axis, 14 cm of it, moving to the centre by as much as it winds up; the hanging corner is folded into the same bunch.
- **What does not move:** the front, 30 cm down from the waist, stays wrapped round him through the kick, the spreading and the letting down
  (`stay` in the solver); only what hangs below moves (the owner, 02:07). Left free it opened to the hip and showed his boxer.
- **Layers:** measured from the tightest band round him and his boxer, not from his skin, for cloth spans a hollow: first part to 3.5 mm, shirt from 8, folded
  part from 12.5, 18 while the tail hangs free (`hull.py`). In the solver the first part is a wall the fold cannot go through.
- **The tuck takes only a hand's breadth of the corner** (25 rows of 101). The whole corner drawn in pulled the fold up and bared his left thigh.
- **His hips stand where the cloth was made.** His idle clip carries them 7.5 mm to his left; the cloth was made round the middle, and his left hip came through all
  he wears. `MunduMovement` puts the hips where the recording has them, and gives them back afterwards.
- **Cloth hangs straight downwards too:** past the boxer's leg to the thigh, no bump where the leg ends (`hull.py`, the upper envelope).
- **Air beside him must not count as inside him:** the distance field had its side wrong round his hands and pushed cloth out of the fingers (`sane`).
- **Numbers:** layers 7 mm apart; middle stretch 1.00 to 1.01; at rest under 0.2 mm a picture; fingertips 4 to 10 mm from the cloth.
- **What failed:** shaping the fold by formula; Blender's cloth; ends of the cloth in the wrong hands ("like pulling up pants"); lifting the back edge with
  no hand on it; tucking only the narrow end (the kara hung out like a strip); stopping the bunch below the edge (looked stuck on outside).

### Letting the mundu down, 2026-12-31

- **Seen in the real one:** the fingers find the two folded edges at the sides, just below the hips, run along them to the centre, pull both loose, let go.
- **How it is made:** the same solver, starting from the end of the folding. When it comes loose the edge is carried 7 cm outwards before it is free,
  as a tug does, and the rubbing between the layers is almost taken away. Without that, the cloth stood on its own fold at the waist for two seconds.
- **What failed:** opening the arms wide as in the folding: right, but not how it is done day to day.

### Getting on a motorcycle, the kick-start, the side stand: what the films show (2027-01-02, not built yet)
Seen picture by picture, only looked at, not kept: youtube.com/watch?v=HmDPx-YycDM (from 0:33: getting on, in a white dhoti worn like a lungi) and v=G1ncc35i1Po (from 1:02 and 1:20: a Malayali starts his Bullet of 1998).

**Getting on, about 3 s.** He comes from the **left**, the machine leaning to him on its stand. Left hand to the near grip, right hand to the cloth or the seat's back edge. Weight on the left leg, which stays straight on the ground.
Trunk bows forward over the tank; the **right** knee comes up bent and passes low over the seat, foot last (no high swing: the cloth does not let it). He lands on the right foot, sits, then the right hand goes to its grip; he rocks the
machine upright between his legs, and only now the stand is free.

**The stand (the owner's words, 2027-01-01, 23:43; not in the films).** Up: the ball of the left foot, behind the big toe, flicks it and a spring takes it the rest. Down: pushed with the back of the heel, before he gets off.

**Kick-start of the old single, about 3 s and a second try now and then.** Both hands on the grips, he stands half out of the seat, weight on the left foot.
1. Right foot, the **arch** and not the toes, on the pedal at the top (0.3 s). Slowly down until the engine holds against it; left hand on the small decompression lever, a little further, lever free. The needle of the ammeter stands in the middle.
2. Foot up again with the pedal (0.4 s), knee well bent, hips rise and the trunk comes forward over the tank.
3. **The kick, 0.25 to 0.3 s:** the whole weight drops onto it, the knee goes straight, the pedal all the way down, the foot nearly to the ground beside the machine; hips sink with it, head nods.
4. The foot stays down for a moment and goes back up **with** the pedal (never off it: it strikes back), then onto the rest. The pedal folds in. The engine catches at the lowest point, and the right hand gives a little throttle.

### Swimming, treading water, diving, climbing out

- Licensed movements (Mixamo). What had to be known: `docs/CHARACTERS.md`, "Licensed movements", and P-0001 to P-0003, P-0008 in `docs/PROBLEMS.md`:
  the clip must not turn or lift a body that a rule already turns or lifts.
- **The breast stroke at the surface:** both legs do the same at every moment, the feet stay under the water line, the head is out of it. Looked at from the side **and** from behind (P-0137).
- **Check after every change:** `SwimmingBothHisLegsDoTheSameAndHisHeadIsOut`, and `CharacterPreview.Clips` with `IDUKKI_CLIPS=Swim,SwimUnder` (the line in the picture is the water).

### Walking and standing

- Captured movements, put right by hand: `docs/CHARACTERS.md`, "What makes a captured walk look robotic".
- **Everybody's own walk** (2027-01-01): one captured walk for all, made his own on the bones (`PersonGait`) by a rule (`WayOfWalking`) from his number. What it is taken from:
  steps a minute 110 give or take 9, more for the small (doi 10.3390/s25020581); the left arm swings more in two of three people, right-handed or not (Arm swing asymmetry in overground
  walking, Sci Rep 2018); 33 and 29 degrees, give or take 11 (PMC12023011); feet 5.6 degrees about the mean (PMC4886808). The captured man swings 46 degrees: that is why all swing less than he.
  Not measured but chosen: how far the old bend (8 degrees) and how much slower they go (0.84).
- **Check after every change:** `NobodysFeetSlideOverTheRoad`, `WayOfWalkingTests`, and a film of six people side by side from the front.
