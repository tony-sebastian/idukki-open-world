# Characters

How the people in the game are made, where every part comes from, and the mistakes that are easy to make and hard to see.
`Human_A` is the player; ten others live in the world ("Other people" below).

## A new person

Another body can take the player's place, or join him, without his clothes, his movements or the game's code being made again (the owner, 2026-12-31).

**What the model must be like** (Tripo 3D, Mixamo, Character Creator, MakeHuman, a sculptor):

- FBX, GLB, glTF or .blend, **with a skeleton**. Names do not matter: Mixamo's, Unreal's, 3ds Max's, VRM's and the image-to-3D services' are known (`Tools/blender/bone_names.py`).
  A model without one goes through Mixamo's auto-rigger first. A skeleton that does not lie in the body is refused, with the joints that stand outside.
- Standing with the arms out (T or A), fingers apart. Bare, or in tight shorts painted on; **no clothes, shoes or long hair joined to the body**: they would come through ours.
- One material and one picture for the body, up to 2048 px (more is made smaller). Eyes, hair, brows and lashes may be meshes of their own, named so.
- 10,000 to 30,000 triangles. An invented face, not a real person's (the movement brief). A licence that allows a game that is sold.

**What to do**

```bash
Tools/characters/new-person.sh ravi.glb Ravi --height 1.76 --source "Tripo 3D, made by the owner, 2027-01-05" --licence "Tripo, paid plan"
```

Some ten minutes. It turns him to face our way, scales him, stands him as our clothes were made to be put on, lays our skeleton in his joints, puts on him everything `Human_A` has
(`--clothes` names somebody else), presses his skin in under each way of wearing it, measures how thick he is, and writes `Art/Characters/Ravi/` with his model, pictures and
`person.json`. Then Unity makes him the player for a look: `Builds/Previews/person_round.png`, `person_face.png`, and the layers test standing, walking, running and sitting.
`QUICK=1` shows him dressed in a minute or two, without the pressing and without Unity.

To make him the player for good: `"player": "Ravi"` in `Art/Characters/cast.json`, a row in `docs/ATTRIBUTION.md`, and import the world. `CharacterTests` then test him.
`IDUKKI_PLAYER=Ravi` tries him in any run without changing anything.

**What goes with him by itself.** Movements: Unity's Humanoid carries every clip over. What a blade or a fist meets of him (`BodyShape`) and what holds the mundu off his legs follow his
bones and are as thick as he is (`person.json`, `build`). The camera of his own view stands at his eyes (`eyes`).

**What does not.**

- The folding of the mundu by hand was recorded on one body, fingers and cloth together. Somebody else folds it at once, until his own is made (`docs/ANIMATION.md`):
  `Licensed/Animations/MunduMoves_<Name>.bytes`.
- Faces: he blinks and speaks only if his model has the shapes `Blink`, `Speak`, `Smile` and `Frown`.
- A body very unlike the one the clothes were made on (a child, a very heavy man) needs looking at: the layers test says where.

**How the clothes find him** (`body_match.py`, `fit_clothes.py`): each limb of the body they were made on is brought to his length and girth, that skin is laid on his, and the
cloth goes where the skin beneath it has gone, keeping the distance from the skin that it had. So folds, layers and pictures stay what was approved.

## The player's body since decision 0008 (2026-12-30)

The player is the man in a boxer of the Microsoft Rocketbox library (`Professions/Sports_Male_01`, MIT), dressed by us. What follows in
this file about MakeHuman, the generated body and its captures still describes the **other people**, who move to library bodies later
(backlog N9); for the player read this section first.

```bash
git clone --filter=blob:none --sparse https://github.com/microsoft/Microsoft-Rocketbox <rb>      # then sparse-checkout add the folders named below
git -C <rb> sparse-checkout add Assets/Avatars/Professions/Sports_Male_01 Assets/Avatars/Adults/Male_Adult_11 Assets/Animations
Tools/dev/blender.sh -b --python Tools/blender/make_man.py -- <rb> <work> body        # his body in our frame and names; regions.json
python3 Tools/blender/skin_tone.py <rb>/Assets/Avatars/Professions/Sports_Male_01/Textures <work>/regions.json <work>/skin
Tools/dev/blender.sh -b --python Tools/blender/make_man.py -- <rb> <work> export      # shirt, mundu, chappals, parts, face shapes: <work>/out
cp <work>/human_a_rig.json Tools/blender/data/                               # the skeleton as numbers, for the three scripts below
Tools/dev/blender.sh -b --python Tools/blender/make_man.py -- <rb> <work> anims       # the library's walk, run, fast run and standing
Tools/dev/blender.sh -b --python Tools/blender/make_human_anims.py -- <captures> <work>/cap      # Drive, Sweep (and four clips the library's replace)
Tools/dev/blender.sh -b --python Tools/blender/make_action_clips.py -- <quaternius> <work>/cap   # jump, climb, swim, fight, sit ...
# copy <work>/out/* and <work>/cap/* into Art/Characters/Human_A (the library's four clips last), then import
```

**Parts** (all on one skeleton, one picture each). His body is whole and always drawn: `Head`, `Body`, and `Boxer`, a garment of its own
(owner, 2026-12-30: nothing hollow, boxer only, on the hip below the navel and below the mundu's waist). Worn: `Clothes` and `ClothesTucked`
(the shirt, hanging out or drawn in under a folded mundu), `MunduDown` (let down, as it lies under a shirt: cut away above the shirt's
hem), `MunduBare` (the same mundu whole, tied at the waist: what is seen when he wears no shirt), `Mundu` (folded up), `Shoes`; and
`ClothesSits` and `MunduSits`, the same pieces as they lie on his lap while he sits. `MunduAstride`, the folded mundu as a motorcycle has pushed it up (`docs/TWO_WHEELERS.md`, step 6). What is drawn for what he has on is a rule,
`Rules/Dress/Shown`; `People/Mundu` only does it. He starts with the mundu let down and the shirt out.

**Under clothes his body is pressed in a little**, so that no skin comes through (P-0031): body, head and boxer have a shape for each way he
can be dressed, `Worn_MunduAndShirt`, `Worn_ShirtAndMunduUp`, `Worn_Mundu`, `Worn_MunduUp`, `Worn_Shirt`; in his boxer alone none is on.
They are worked out by `garments.press_layers` when he is exported, and the see-through test is run on every one of the five.
Then the layers test in Unity (`docs/ANIMATION.md` step 6b).

**How the folded mundu sits** (owner, 2026-12-30): behind, the lifted half comes up to the waist, level with the cloth it lies on; in
front it is tucked a little lower; the hem's kara shows in front only, not as a line across his back (`plain` in `mundu_folded`). The
mundu is tied at `garments.WAIST` over the hip joints (0.140 m; the boxer's waist lies 2.6 cm lower). Look at it from
behind and from the side as well as from the front: film scenes `mundu_behind`, `mundu_beside`.

**Where cloth lies on cloth or on skin, both follow the same bones** (`as_his_skin` in `make_man.py`). The shirt came with the weights of
the body it was made on and the mundu has weights of its own; standing at ease, with his weight on one hip, the mundu and the boxer came
through the shirt's tail there. From the waist down the shirt now takes the weights of his own skin under it, and so does the band of the
let-down mundu that lies under the tail. The shirt's faces are each divided once, flat (4,530 triangles where the
library's had 755), and the tail's new points let out round his hips: between two of the library's points, eight centimetres apart, the
cloth ran straight through the curve of his hip. The shirt may also sink in only 3 mm as cloth (`ClothFactory`, `collisionSphereDistance`; other
cloth 12 mm): it hangs 6 mm off what is under it. Look at clothes with the film's near views (`IDUKKI_SCENES=clothes_near,clothes_near_right`):
none of this shows in the rest pose in Blender, and little of it from five metres.

**The shirt** is the library's own half-sleeve shirt, taken off `Adults/Male_Adult_11` (`library_shirt`): same skeleton, so it comes across
bone for bone; it is let out where our man is broader, and repainted as white cotton that keeps its folds, seams, buttons and pocket. The
material gives it its colour (`CharacterFactory.ShirtAsHeComes`; the shop's shirts are other colours of the same cloth). A shirt made by
moving the body's own faces outward, which is what most guides describe, gave boxes for sleeves on this body.

**Rules found on the way**
- A garment made on a raised arm stands off the shoulder like a box when the arm hangs. Take garments made in the body's own rest pose.
- The library's body is coarse (a point every few centimetres). Cloth is cut on a copy subdivided twice (`Tailor`).
- The mundu's top lies tight on his hips and under the shirt; the shirt's tail is let out evenly over it. Letting the shirt out over the
  bundle of pleats makes a bulge the owner refused; so does a mundu that stands off the hips more than the shirt does.
- Two layers of one garment that are not joined (a placket) must be moved together, or the under one comes through the upper.
- Every clip of going on foot begins on the same step (left foot forward). The blend tree plays walk, jog and run in step; two runs that
  begin on different feet cancel each other's legs out and he floats on tiptoe.
- The skeleton is called `Human_A` in every file. A skeleton called `Armature` is confused with the capture library's own, and its clips
  come out on the wrong bones.
- A part of the body must not be named like a bone. A part called `Hips` was taken for the hips bone by every lookup that asked for a name ending in "Hips": culling boxes sat at his feet and the cloth had no waist. Bones are looked up by their whole name (`:Hips`).
- A root bone that only travels sits over the hips. Without it Unity hangs each part's box on the tilted pelvis.
- When the character's skeleton changes, Unity first imports the clips against the old avatar and logs "Rig Error ... mis-match" for each,
  then imports the character and the clips again. Read the end of the log, not the first screen of it.

## What a character is made of

| Part | Where it comes from | Licence |
|---|---|---|
| Body, face, proportions | MakeHuman base mesh and shape targets, set through the MPFB2 add-on | CC0 |
| Skeleton and skin weights | MPFB2 built-in rig `mixamo_unity` (64 bones, fingers included) | CC0 |
| Skin (a light and a dark skin of the pack mixed), eyes, eyebrows, hair | MakeHuman system assets pack | CC0 |
| Shirt, mundu, chappals | made here as cloth by `Tools/blender/garments.py` | ours |
| Walk, jog, run and seated movement | CMU Graphics Lab Motion Capture Database, BVH conversion by B. Hahne | free for research and commercial projects |
| Standing | 100STYLE (I. Mason, S. Starke, T. Komura), style "Neutral" | CC BY 4.0 |

Nothing is traced or copied from a photograph of a real person, and no asset without a recorded licence is used.
`docs/ATTRIBUTION.md` has the rows and the acknowledgment CMU asks for.

`Human_A`: a man of about 35, 1.71 m, built and dressed by `Tools/blender/make_man.py` (the first man, of MakeHuman's body, and his
script `make_human.py` are gone since 2026-12-31; `git log` has them).
Look at `CharacterPreview.Round` (five sides and three portraits) after any change to him: his back and his face are where it went wrong.
About 55,000 triangles in seven parts (the build script prints the exact count; the cloth is still at the density it was simulated
at and is to be thinned), textures up to 2048 px. Clothes for Kerala are not in the MakeHuman pack: `garments.py` makes his,
`make_people.py` those of the others (to be moved onto `garments.py`).

## His clothes (`Tools/blender/garments.py`)

Decision 0007 says why the body stays and the clothes are made here. How they are made, and what went wrong on the way:

- **Made on a standing man, kept in the rest pose.** The body is posed with its legs under it, the cloth is made and let fall
  there, and `follow()` takes every point back to the rest pose through the bones it follows. Made on the rest pose itself
  (legs apart) a mundu is a tent.
- **The mundu is a rectangle.** Every row of the cloth is the same length (the girth of the seat plus the lap). Where the body is
  narrower the cloth laps further over itself, so the outer end runs at a slant down the front on his right, as on a real one.
  The waist is held to the body, the outer corner is drawn across and up (the tuck), the rest falls by Blender's cloth solver
  without self-collision, and `calm()` takes out the small crumples a solver leaves and keeps the outer end clear of the start.
  That is the mundu let down (`folded=False`, the part `MunduDown`): to the ankle, kara along the hem and down the outer end,
  the last stretch of the cloth gathered into the njurukku and tucked on his right.
- **Folded up (`mundu_folded`, the part `Mundu`)** is drawn, not simulated: what hangs from the waist to the knee is the upper
  half of the cloth, and the lower half is turned up over it, its hem with the kara tucked at the waist in front and sagging to
  the seat behind, with ridges that fan out from the tuck. It lies over the shirt.
- **The shirt is there twice.** `Clothes` is the shirt as made: its tail hangs outside the let-down mundu (after the solver it
  is pushed back out to where it was cut to hang: the solver knows only the body). `ClothesTucked` is the same shirt drawn in
  to the body from a hand above the waist down, its tail left out, for when the mundu is folded over it. Two parts and not a
  shape key, because cloth that moves in the game starts from one shape. `Idukki.People.Mundu` shows one mundu and one shirt.
- **Let down is how he goes about; only the player's key folds it** (the owner, 2026-12-31; G, or the button "Mundu" on a phone). At the ankle he runs at
  70 % of his pace, folded at all of it (`Rules/Dress/Wearing`). Folding and letting down are both seen: he stands for it, and does it quicker when he is
  told to go on. While he climbs, rolls or swims it is up for that long, and then as it was.
- **Skin under his clothes is not drawn** (`CoveredSkin`, P-0070), but he has his whole body: with the clothes off, on a seat and while he folds the
  mundu all of it is there. It is also pressed in under cloth, as before.
- **The solver works on twice the points the eye needs.** The let-down mundu keeps every second point; the shirt is not
  subdivided unless `fine=True`. He is about 45,000 triangles with both mundus in the file, some 30,000 on screen.
- **The shirt is the skin of the trunk and upper arms moved out to where a shirt hangs**: the outline of the chest and of what is
  worn under it, carried straight down; sleeves as tubes hanging from the top of the arm. Under the arm the cloth is smoothed
  into a plain membrane (taken from the skin of the armpit it comes out crumpled). Below the hips the body is two legs, so the
  tail is drawn straight down from a level cut. Neck, open front, tail and sleeves are cut clean with planes; collar, placket,
  buttons, pocket and hems are added after the fall. Slivers left by the cuts are merged before the solver runs, or it blows up.
- **Sleeves and armholes are held in the solver**; only the trunk falls. Between arm and ribs the solver only crumples them.
- **Skin under cloth is removed** (`bare()`), or it comes through the cloth the moment he moves. Below the seat the mundu follows
  the thighs, not the hips, for the same reason; the tail of the shirt follows the hips alone.
- **Pictures made in memory are written to a file and read back** (`picture()`): Blender copies an unsaved picture as black.
- The shirt's pictures repeat by the metre (checks, and the relief of the weave); the mundu's picture covers the whole cloth
  (kara along the lifted hem and down the outer end) and gets the weave as a repeating detail in Unity (`CharacterFactory`).

Judge them with the man posed as he stands (`CharacterPreview.Round`), never in the rest pose, and beside the Rocketbox man of
decision 0007.

### Cloth that moves (owner, 2026-12-29: "not rigid")

In the game the player's shirts and mundus carry Unity's Cloth (`Editor/World/ClothFactory`, added when the scene is made).
For every point of the cloth it says how far the point may leave the place the skeleton puts it: nothing at the collar, the
shoulders and the waist, where cloth is held; up to 1 cm at a sleeve's end, 1.6 cm in the fullness of the tucked shirt, 3.5 cm
at the tail of the shirt worn out, 5.5 cm at the fold of the mundu folded up, 7.5 cm at the hem of the mundu let down. No point
may sink more than 1.2 cm into the body under it, which is what keeps the cloth off his legs without colliders on them.
`People/ClothInWind` pushes the cloth with the wind where he stands: `World/WindField` is the same three patterns, to the
number, as the shader that bends the grass (`IdukkiWind.hlsl`), so the gust in the grass round him is the gust in his shirt;
none under a roof or in a vehicle; and it lets go of the cloth's speed when he is put somewhere else. Only the player has it:
cloth costs processor time for every wearer. Checked by `HisClothesMoveInTheWindAndStayOnHim` (free points move more than
held ones, nothing flies off) and by `MovementFilmTests` with `IDUKKI_WEATHER=Downpour`. Measured on the standing man, as
change between pictures of the mundu: 0.9 without cloth, 2.5 in a breeze, 3.0 in a downpour (the head, which has none: 0.5
in all three).

## Tools (workspace setup, once)

Blender **4.2 LTS** is required: MPFB2 is an extension and needs 4.2 or later. The 4.1 build used for trees and the jeep cannot run it.

```bash
# Blender 4.2 LTS (check the published checksum)
curl -fsSLO https://download.blender.org/release/Blender4.2/blender-4.2.23-linux-x64.tar.xz
# MPFB2: build the extension from source and install it
git clone --depth 1 https://github.com/makehumancommunity/mpfb2
blender --command extension build --source-dir mpfb2/src/mpfb --output-dir .
blender --command extension install-file -r user_default mpfb-*.zip
# MakeHuman system assets (CC0, 281 MB): unpack into the MPFB user data folder
curl -fsSLO https://files.makehumancommunity.org/asset_packs/makehuman_system_assets/makehuman_system_assets_cc0.zip
# CMU motion capture as BVH (only the subjects used)
git clone --depth 1 --filter=blob:none --sparse https://github.com/una-dinosauria/cmu-mocap && git -C cmu-mocap sparse-checkout set data/009 data/014 data/016 data/039
# 100STYLE: only Neutral/Neutral_ID.bvh is used (1.4 GB zip on zenodo.org, record 8127870)
```

None of these downloads is committed. Only the results are: `Game/Assets/_Project/Art/Characters/Human_A/`.

## Rebuilding

```bash
blender -b --python Tools/blender/make_human_anims.py -- <folder with the BVH files> <out dir>
# copy the FBX, textures and materials.json into Art/Characters/Human_A/ (clips into Animations/), then import the world
```

Clips: Walk 39_04 (two different strides, 2.1 s), Jog 16_36, Run 09_09, Idle Neutral_ID (10 s of standing), Drive 14_30 (a
seated stretch). `Tools/blender/find_gaits.py` ranks a folder of captures by speed, straightness and how well they loop. Each is cut to a loop and then **carried over to the character's own skeleton in Blender**
(`make_human_anims.py`): every limb of the character is made to point where the captured limb points, the hips travel in
proportion to leg length, and the whole clip is turned so the figure faces forward. The script rebuilds the character's
skeleton from `Tools/blender/data/human_a_rig.json`, which `make_man.py body` writes, and prints how closely the limbs follow
the capture (it refuses anything over 4 degrees; the clips are at 0.0).

### Standing at ease (`ease` in `make_human_anims.py`, for Idle and Walk)

An actor in a capture suit stands with his head down, his wrists cocked out and his palms to the back. Each habit is measured over
the clip and taken out by one fixed amount, so the movement itself is untouched: the chest is brought upright and the head level,
arms that hang more than 8 degrees off the body are brought in, the forearm and hand are rolled until the palm faces the thigh,
and a hanging hand is put in line with its forearm. Fingers curl by `RELAXED`: least at the index, most at the little finger,
the thumb in toward the index. Running and jogging are left alone: there the lean and the bent arms are the movement.

### What makes a captured walk look robotic (each of these was in the game)

- **Every clip must use the character's own avatar** (`CopyFromOther`, with `preserveHierarchy`). Unity otherwise guesses a neutral pose
  for each file: stiff knees, feet on their side, feet in the air. `CharacterTests` guards this.
- Each file is saved from frame 0, the character at rest, not from the middle of a stride.
- Back, neck, head and collarbones take the captured *movement* and keep the character's own posture. Pointing them exactly where the
  actor's bones point makes a plank with raised shoulders. Limbs are pointed; feet are matched only in the direction they face.
- The hand is rolled so the palm faces the thigh, and the fingers are half bent. Open flat hands are a doll's hands.
- The lowest ankle of a clip is the character's resting ankle: feet touch the floor whatever shoes the actor wore.
- Judge from pictures: `CharacterPreview.Strips` (eight moments side by side) and `CharacterPreview.Film` (a moving film, a line every
  metre). Outside play mode set `AlwaysAnimate` and bake each pose, or the limbs look frozen when they are not.

## In Unity

- Anything under `Art/Characters/` imports as **Humanoid** (`AssetImportRules`), with the bone mapping worked out afresh
  on every import. Clips under `Animations/` take their name from the file, loop, and keep their own forward speed so
  the game can read how fast the walk and run really are. Because a clip is already on the character's skeleton, Unity
  works out the same avatar for the clip as for the character and nothing is lost between them; another character with a
  different skeleton can still play the clip through Humanoid.
- `CharacterFactory.CreateHuman` builds the prefab: one material per part, the `AC_Human` controller (Idle, Walk, Jog and Run
  blended by `Speed`; `Drive` while `Driving` is set), inverse kinematics on. It measures the gait (walk 1.5 m/s, jog 2.7, run
  3.5) and refuses a model that is the wrong height or has a scaled bone.
- `FootPlacement` puts each foot on the ground that is really there, slopes and steps included, for the player and everybody else.
- On foot the body turns to where it is walking, not to where the camera looks.
- `PlayerBody` puts the body where the player is: walking and running in step with the ground speed, or in the driver's
  seat with the wrists on the steering wheel rim at nine and three (or on a handlebar's grips: the vehicle's
  `SteeringWheel` says where). The hands go round with the rim for 55 degrees and let it slide beyond that. The clips have
  no finger movement, so the fingers are closed after the animation has run (`CloseHands`), each joint turned towards the palm;
  a play test reads Unity's own finger muscles to make sure they close the right way and not backwards. Through the driver's eyes the head is shrunk to nothing so the arms and knees can be seen
  without a face in the lens.

### Moves

**A new or hard movement: `docs/ANIMATION.md` first** (how it is done, the list it must pass, and the book of those already made).

`PlayerWalker.Now` (the `Doing` list) says what he is doing; `PlayerBody.Act` plays the state of that name; `CharacterFactory.Actions` lists clip, speed and
looping. Beyond a person, a little: a second jump in the air is a flip (`Spin` turns the whole body round its middle), a running jump leaves at 5.6 m/s, Ctrl rolls or, at a run, slides (0.92 m high),
and a jump beside a wall at a run becomes up to 0.95 s of running along it, with a kick off on jump. A new move is a clip `ANIM_Human_[Name].fbx`, a line in `Actions` and a `Doing`. Climbs are 0.45 to 2.15 m; anything thinner than 0.6 m is gone over. In
water deeper than 1.3 m he swims; wet banks up to 66 degrees can be scrambled up. All pictures of clips: `CharacterPreview.Clips`.

### Licensed movements (Mixamo; decision 0010)
Some movements come from Adobe's Mixamo: allowed in the game, not to be handed out as files. They are never committed plainly.
- **Fetch:** `mixamo_fetch.py get "<name>" ...` of the private skill `idukki-game-logins` (signed in with the owner's own exported Adobe session; the script's
  head says how). Files arrive in `/tmp/mixamo/dl`.
- **Use:** copy one to `Game/Assets/_Project/Art/Characters/Licensed/Animations/ANIM_Human_<Name>.fbx` (git never sees that folder).
  It is imported as a Humanoid clip on its own skeleton, and Unity carries it to our man (this works for Mixamo's skeleton; it did
  not for the capture skeletons, which is why those are carried over in Blender). `CharacterFactory` takes it in place of our own
  clip of that name and says so in the log (`IDUKKI_HUMAN the movement Swim is the licensed one`).
- **Keep:** `Tools/dev/licensed.sh lock`, then commit `LicensedAssets/`. The GitHub build unlocks with the secret
  `LICENSED_ASSETS_KEY`. Our own clip of the same name stays in `Human_A/Animations`: without the key the game is built with it.
- **Judge:** film before and after (`IDUKKI_SCENES=swim` in `FilmOfHowHeMoves`; the swim is filmed in deep water with no water
  drawn, so all of him is seen) and look at both before it goes to the owner.

| Movement | Mixamo's name | How it is used | Since |
|---|---|---|---|
| `Swim` (along the surface) | Swimming ("Swimming Underwater") | its first stroke, frames 1 to 63; lifted 0.28 m to our water line. "Swimming To Edge" was used before: it lifts one foot out of the water (P-0137) | 2027-01-02 |
| `SwimUnder` (head under) | Swimming ("Swimming Underwater") | whole; lifted 0.22 m | 2026-12-30 |
| `Tread` (staying where he is) | Treading Water | whole; lifted 0.08 m | 2026-12-30 |
| `SwimOut` (his feet find the ground) | Swimming To Edge | its second half, frames 42 to 96: from the stroke he brings his feet under him and rises; lowered 0.33 m like `Swim` | 2026-12-30 |
| `Dive` (running, he jumps over deep water) | Run To Dive | frames 17 to 20 only: the moment he is stretched out level, arms before him. The clip's own leap, tip and fall are **not** used; lifted 0.95 m so that he turns about his middle | 2026-12-30 |

**Struck, falling, getting up, limping (2026-12-31).** Fetched without skin (`MIXAMO_SKIN="Without Skin"`, a quarter of the size). Which is played is the rule
`Rules/People/ShownHarm`; which pictures of a clip are used stands in `AssetImportRules.Kept`; without the key our own `Struck`, `Death`, `Rise`, `Walk`, `Run` and `Idle` stand in.

| Movement | Mixamo's name |
|---|---|
| `HitHead`, `HitHeadLeft`, `HitHeadRight` | Head Hit, "a big hit to the head" from a straight punch, a right punch (it meets his left side), a left punch |
| `HitChest`, `HitBack`, `HitLeft`, `HitRight` | Standing React Large From Front, Back, Left, Right |
| `HitBelly`, `HitBellyHard` | Big Stomach Hit; Livershot Knockdown (on his knees, and up again) |
| `FallLeg`, `FallBack`, `FallForward` | Sweep Fall; Knocked Out, to his back and to his stomach |
| `Thrown`, `ThrownForward`, `DieThrown` | Flying Back Death (also for one who lives); Getting Thrown |
| `DieBack`, `DieForward`, `DieBelly` | Falling Back Death; Falling Forward Death; Dying, "shot to the chest falling on two knees" |
| `RiseBack`, `RiseFront` | Getting Up, from the back and from the stomach |
| `LimpIdle`, `LimpWalk`, `LimpRun` | Injured Hurting Idle; Injured Walk; Injured Run |
| `ArmIdle`, `ArmWalk`, `ArmRun` | Injured Idle; Injured Walking, "with arm injury"; Injured Jog |

**The jump (2026-12-31).** `Jump` and `JumpLand` are one clip, Unarmed Jump, pictures 25 to 43 (in the air, 0.6 s, as long as the game's own jump) and 43 to 68 (the knees); `Leap` is
Running Jump, "jumping from a sprint", pictures 2 to 21. The bending before the jump is not shown: he leaves the ground when it is asked. Their rise is the game's, so their height is not
baked in. Look: `JumpPreview.Run` (`jumps.png`).

**To look at all of it in the running game:** `HurtInPlay.Begin` with `-idukki-hurt`: twenty blows, cuts and vehicles, a row of pictures each (`hurt_1.png` to `hurt_4.png`).
A fall ends lying some way round, and getting up begins another way round: he is turned under his own pose and eased over (`EasedPose`), so nothing jumps.

Which of the three swims he makes is a rule (`Rules/Water/Strokes`). When he rises is a rule (`Rules/Water/Landfall`: for 1.2 s after
his swim ends in water at least 0.6 m deep). When a jump is a dive, and how he is turned in it, is a rule (`Rules/Water/HeadFirst`).
Without the key `SwimUnder` is played with our own `Swim`, `SwimOut` with `Tread` and `Dive` with `Fall`.

**A clip that turns him and a game that turns him turn him twice** (learned with the dive, 2026-12-30: he went in on his back). Where
the game turns his body by a rule (a dive follows his flight; a swim follows his lean), take from the clip only a pose or a stroke that
does not turn, write in the rule how the pose lies (`HeadFirst.MovementLies`: 90 degrees, level) and add only the difference, and
only as far as the pose is shown: the body component hands the rule the share the cross-fade has reached (`MovementShown.Share`),
so that he is not turned for a pose he has not reached yet (at 15 frames a second that was a man thrown onto his back for a frame). Look at the clip
alone first (`person_clips.png`): what it shows at each moment decides which frames can be used.

### Looking at a clip: ten minutes at most (owner's rule, 2026-12-30)
The first swim took 55 minutes to look at, because it was filmed twice inside the whole running game on a machine with no graphics
card, and because a changed clip meant a new import of the world. Neither is needed:
1. **The quick look, 40 s:** `IDUKKI_CLIPS=Swim,SwimUnder,Tread /tmp/u.sh Idukki.Editor.World.CharacterPreview.Clips` writes
   `Game/Builds/Previews/person_clips.png`: each clip in eight moments from the side, played as the game plays it (through his animator,
   on the spot), our own clip and the licensed one of the same name in neighbouring rows, with the water line drawn for swims. The log
   line `IDUKKI_PERSON clips` gives each clip's length and the height of his head beside the water's, which is how a lift is set.
   `IDUKKI_MOMENTS=30` lays one clip out finely and traces hand and foot, to find where a stroke repeats.
2. **A changed clip, 20 s:** `CharacterPreview.Remake`. The animator is made again in place and keeps its identity, so no import of
   the world is needed any more.
3. **In the game, 5 minutes with the code tests:** `IDUKKI_FILM=<label> IDUKKI_SCENES=swim` in `FilmOfHowHeMoves` films 18 s in deep
   water at 12.5 pictures a second, drawing only him. Once, at the end.

## Other people

**The men, since 2026-12-30 (backlog N9, first part):** eight of the village's men (`Man_Mundu`, `Man_Stout`, `Man_Thin`,
`Man_Lungi_Home`, `Man_Young`, `Man_Old`, `Man_Drummer`, `Man_Drummer_Old`) are no longer MakeHuman bodies. Each is the player's
body (the library's, with its hands) in the player's clothes, made his own man by `PeopleFactory.LibraryMan` from a table
(`LibraryMen`): height, girth (built into his meshes, `Widen`), skin, grey in hair, stubble and eyebrows (`Greyed`), a shirt in his
colour or none, the mundu let down or folded up, a lungi (the mundu's cloth in a ground colour with checks woven in, `Checked`),
chappals or bare feet. They keep the names of their prefabs, so nothing else changed. Look at them with
`/tmp/u.sh Idukki.Editor.World.CharacterPreview.Men` (40 s): `Builds/Previews/people_men.png`, front and back.
**The women, since the same evening (N9, second part):** six women (`Woman_Saree`, `Woman_Stout`, `Woman_Young`, `Woman_Churidar`,
`Woman_Nightie`, `Woman_SetMundu`) stand on the library's woman (`Professions/Sports_Female_01`, MIT), repainted to a Kerala brown
with black hair in her bun, in the clothes `make_people.py` tailors (its `dress`, now importable), written in the same form as the
MakeHuman people so that the game reads them unchanged:

```bash
git -C <rb> sparse-checkout add Assets/Avatars/Professions/Sports_Female_01
export IDUKKI_BODY=Professions/Sports_Female_01 IDUKKI_HEIGHT=1.58
Tools/dev/blender.sh -b --python Tools/blender/make_man.py -- <rb> <work> body
echo '{"fair": 1}' > <work>/tone.json          # her hair is fair: found by colour and made black; swimsuit painted over
python3 Tools/blender/skin_tone.py <rb>/Assets/Avatars/Professions/Sports_Female_01/Textures <work>/regions.json <work>/skin <work>/tone.json
for w in Woman_Saree Woman_SetMundu Woman_Stout Woman_Young Woman_Nightie Woman_Churidar; do
  Tools/dev/blender.sh -b --python Tools/blender/make_man.py -- <rb> <work> person $w          # <work>/people/$w, with look_front.png and look_back.png
done          # then copy each folder's .fbx, T_*.png and materials.json over Art/Characters/People/$w (remove pictures no longer named)
```

**The saree is one cloth** (owner's brief, `docs/briefs/womens-dress.md`; `Tools/blender/womens_wear.py`): 5.3 m long, laid round
her station by station as it is worn: the plain end tucked in at the right of the waist and once round her, six pleats a hand wide
folded at the navel and fanning to the floor, on round her back to her right side, up across her chest to the left shoulder with
its width gathered, and the pallu folded narrow down her back. Its picture runs along it, so the border follows its lower edge
all the way. Under it: the blouse (still `make_people.py`'s sewn top) and a pavada. Each layer is laid clear of what was laid
before it (`Laid`) and of her skin; her skin under the pavada is taken away. Worn by `Woman_Saree` and `Woman_Stout`. The **set-mundu** (`Woman_SetMundu`) is laid by the same code as its two cloths (`two=True`): a
mundu wrapped and pleated at the front, and the neriyathu tucked in at the right of her front and laid over the left shoulder; no
pass round the back joins them. **Not yet:** they are laid, not let fall by the cloth solver, so they have few small folds; the pleats
do not open as she walks; the churidar and the nightie are still the stand-ins. The churidar has what makes it one all the same:
the kameez's side seams are open from the hip down, the legs reach the hip and gather in rings above the ankle (`make_man.py`,
`person`); its skirt bulges a little over the top of the legs at the hip.

In the stage `person` her arms are lowered to where MakeHuman's hang and that pose is made her rest (the tailoring cuts sleeves
for such arms), cloth is let out over skin and over the garment under it, and skin under cloth is taken away. `PeopleFactory`
gives each her height (`LibraryWomen`). Each has skin pictures of her own (`skin_tone.py` with a tone file giving `skin` and `grey`,
written to `<work>/skin_<name>`; the stage reads the folder named in `IDUKKI_SKIN`): six tones of brown, grey in the hair of two.
Look at them with `CharacterPreview.Women`. **Not right yet:** one face and one build for all six, and the old woman in
set-mundu has grey hair on a young face; the print is still a little stretched across the yoke of the
nightie and the churidar (their sleeves carry it properly since the evening of 2026-12-30: round the arm and along it); a small patch of skin at the back of the short sleeves' ends; they walk with the man's movements.
**What is not right yet, said plainly:** all eight have the same face (the face waits for the owner's choice, decision 0008); the
body under a bare chest is an athlete's on every one of them, the old drummer too; the old man has no thorthu on his shoulder;
nobody has a moustache or another haircut. The police, the women and the children are still MakeHuman bodies: the police need
trousers, the women the library's woman and her clothes (saree, set-mundu, churidar, nightie), the children a child's body.
What follows describes those who are still MakeHuman bodies.

After a school child is made anew, run `Tools/blender/go_round.py` on it (P-0088).

`Tools/blender/make_people.py` makes sixteen people, each a body of its own (age, build, height, skin, hair) with the player's skeleton, so every clip plays on all of them:
men in mundu and shirt, in lungi and T-shirt, at home in a lungi without a shirt, an old man with a thorthu on his shoulder; women in saree, set-mundu, churidar and nightie; a boy and
a girl in school uniform. What MakeHuman does not have is made from the body itself: `wrap` (a cloth that hangs from the widest line above it and falls in folds: mundu, lungi, saree,
skirt, nightie), `sew` (the body's own surface moved outwards: blouse, shirt, trousers), `drape` (a long cloth over the shoulder: pallu, shawl, towel), `slippers`. Skin under cloth is
removed so that it cannot show through. MPFB gives every body the bones of an average man: `fit_bones` moves them with the flesh. `PeopleFactory` dyes some of the clothes another
colour and puts people at shops, on the roads and in front of their houses; auto and jeep drivers are the player's character in khaki.
**Children** (`Person.IsChild`, set by the importer) can never be hurt by anything. `People/Person` is somebody
standing or walking a beat; he turns to a player on foot within 4.5 m, is solid, and is neither drawn nor animated beyond
110 m. `Player/Talk` (on the player) finds whoever the player is facing within 2.8 m and, on `E`, shows that person's next
line (`People/Lines`: as said, and what it means). The lines were written by a non-speaker and need the owner's correction.

## Rules learned the hard way

Each of these produced a figure that looked right in one check and wrong in the game.

1. **Never let MPFB put the feet on the ground** (`feet_on_ground=False`). With it on, MPFB moves the body's vertices up
   and then fits the skeleton to the shape as it was before the move: every bone ends up 0.87 m below the flesh it
   drives. A script fits first and lifts body and skeleton together at the end.
2. **Export rigs with `bake_space_transform=False`**, and import without baking the axis conversion. Baking it stretches
   limbs under Humanoid animation.
3. **One plain frame at export**: skeleton and every mesh at the origin, no rotation, scale 1, meshes parented to the skeleton.
4. **Keep the A-pose.** Unity makes its own T-pose for the avatar. Re-posing in Blender mangles the clothes.
5. **Give every part a culling box on the hips** (`CharacterFactory.Reach`). The importer's box is the rest pose; a seated
   or bending figure leaves it and parts vanish from some views (the driver's arms, from the driver's seat; the hair, face on).
6. **Hair gets no direct highlight.** Black hair cards with a specular highlight read as grey in the sun.
7. **No teeth until the mouth opens.** With the mouth shut they are invisible, except where they poke through a cheek.
8. **Do not ask Unity to carry capture data across skeletons.** The CMU skeleton has joints Humanoid has no name for (hip
   sockets, a second neck joint); Unity guesses a T-pose for it and reports "Inbetween bone rotation ... does not match"
   (76 degrees at a hip socket). Carry the movement over in Blender, where the result can be measured.
9. **Turn each clip to face forward.** The actor in the standing clip faced 90 degrees off; the player stood sideways.
10. **Never keep a bone mapping between imports.** A mapping saved for an earlier skeleton names bones the new file does
   not have and the avatar silently fails to build; the clip then imports with no animation at all.
11. **Pose in the editor through the Animator** (`Rebind`, `Play`, `Update`), not `SampleAnimation`, which does not apply a Humanoid clip.

## Tests

- `CharacterTests` (edit mode): in Idle, Walk, Run and Drive, no part of the skin is farther than 22 cm from a bone and
  the figure is a person's size; no part leaves its culling box; in every clip the hips face forward; standing still the
  arms hang at the sides; the grip on the wheel is where it should be for any steering angle.
- Play tests: the body keeps human proportions while walking; the driver sits under the roof, on the right-hand seat,
  wrists on the rim either side of the hub.
- By eye: `-idukki-shot` writes `player_front.png` (driver through the windscreen), `player_onfoot.png`,
  `player_person.png` (face on) and `player_driver.png` (arms on the wheel). Look at all four after any change here.

## Not done yet

The thumbs do not move; doors do not open; lips move while somebody speaks but do not follow the words; getting in and out is a short glide between the seat and the ground, not a captured movement.

## Faces

`Tools/blender/face_keys.py` puts four shapes on every head (Blink, Speak, Smile, Frown), combined from MakeHuman's expression units. `People/Face` plays them: a blink every few seconds, speech while a line is
said, a frown when he fights or is afraid. Blend shapes must be switched on in the importer (`AssetImportRules`).
