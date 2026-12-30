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
- [ ] The time stamp of every picture looked at is newer than the calculation it shows.

**6. When he marks a fault,** find what it has in common with the other steps and look for the same fault everywhere before sending again. Say back in
one sentence what he means before building it (above or below, inside or outside, level or upright, his left or the picture's left).

**7. Into the game as one recording** when hands hold something: body, fingers and thing together, played by one clock. A clip put on a body by Unity's
Humanoid shifts the hands by centimetres, and the fingers miss. When it begins, how long it takes and what ends it is a rule with tests.

**8. Write its entry below, in the same change.** What the film showed, how it was made, numbers that worked, what failed.

## The tools

| For | Use |
|---|---|
| Taking a film apart | `FPS=5 Tools/dev/study_video.sh <file>`; a depth picture (Depth-Anything-V2 small) where it is unclear what lies in front |
| Cloth | Our own solver (`fold_solver.py`, 25 to 40 s a run): no stretch along the threads, layers that push each other apart, his body as a distance field. Blender's cloth stretched to twice its length and trembled; it is not used for this |
| Body and hands | Blender 4.2, posed by code: two-bone arms and legs, `palm_in`, `grip_hand` (five fingers, each closed as far as asked), then the hand moved until the **pinch**, not the knuckle, is where the cloth is |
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
- **Numbers:** layers 7 mm apart; middle stretch 1.00 to 1.01; at rest under 0.2 mm a picture; fingertips 4 to 10 mm from the cloth.
- **What failed:** shaping the fold by formula; Blender's cloth; ends of the cloth in the wrong hands ("like pulling up pants"); lifting the back edge with
  no hand on it; tucking only the narrow end (the kara hung out like a strip); stopping the bunch below the edge (looked stuck on outside).

### Letting the mundu down, 2026-12-31

- **Seen in the real one:** the fingers find the two folded edges at the sides, just below the hips, run along them to the centre, pull both loose, let go.
- **How it is made:** the same solver, starting from the end of the folding. When it comes loose the edge is carried 7 cm outwards before it is free,
  as a tug does, and the rubbing between the layers is almost taken away. Without that, the cloth stood on its own fold at the waist for two seconds.
- **What failed:** opening the arms wide as in the folding: right, but not how it is done day to day.

### Swimming, treading water, diving, climbing out

- Licensed movements (Mixamo). What had to be known: `docs/CHARACTERS.md`, "Licensed movements", and P-0001 to P-0003, P-0008 in `docs/PROBLEMS.md`:
  the clip must not turn or lift a body that a rule already turns or lifts.

### Walking and standing

- Captured movements, put right by hand: `docs/CHARACTERS.md`, "What makes a captured walk look robotic".
