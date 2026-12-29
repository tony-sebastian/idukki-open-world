# Characters

How the people in the game are made, where every part comes from, and the mistakes that are easy to make and hard to see.
`Human_A` is the player; ten others live in the world ("Other people" below).

## What a character is made of

| Part | Where it comes from | Licence |
|---|---|---|
| Body, face, proportions | MakeHuman base mesh and shape targets, set through the MPFB2 add-on | CC0 |
| Skeleton and skin weights | MPFB2 built-in rig `mixamo_unity` (64 bones, fingers included) | CC0 |
| Skin, eyes, eyebrows, eyelashes, hair, shirt and trousers, shoes | MakeHuman system assets pack | CC0 |
| Walk, jog, run and seated movement | CMU Graphics Lab Motion Capture Database, BVH conversion by B. Hahne | free for research and commercial projects |
| Standing | 100STYLE (I. Mason, S. Starke, T. Komura), style "Neutral" | CC BY 4.0 |

Nothing is traced or copied from a photograph of a real person, and no asset without a recorded licence is used.
`docs/ATTRIBUTION.md` has the rows and the acknowledgment CMU asks for.

`Human_A`: a man of about 35, 1.70 m, lean and strong (`BUILD` in `make_human.py`), black hair, moustache and a day's stubble
(painted into the skin by the same script), thick brows, no added lashes, striped shirt, jeans, leather shoes.
Look at `CharacterPreview.Round` (five sides and three portraits) after any change to him: his back and his face are where it went wrong.
About 30,000 triangles in seven parts (the build script prints the exact count), textures up to 2048 px. Clothes for Kerala are not in the
MakeHuman pack; `make_people.py` makes them.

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
blender -b --python Tools/blender/make_human.py       -- <mpfb user dir> <out dir> [preview.png]
blender -b --python Tools/blender/make_human_anims.py -- <folder with the BVH files> <out dir>
# copy the FBX, textures and materials.json into Art/Characters/Human_A/ (clips into Animations/), then import the world
```

`make_human.py` prints `HUMAN skeleton: hips ... head ... foot ...` and refuses to export if the bones are not inside the body.

Clips: Walk 39_04 (two different strides, 2.1 s), Jog 16_36, Run 09_09, Idle Neutral_ID (10 s of standing), Drive 14_30 (a
seated stretch). `Tools/blender/find_gaits.py` ranks a folder of captures by speed, straightness and how well they loop. Each is cut to a loop and then **carried over to the character's own skeleton in Blender**
(`make_human_anims.py`): every limb of the character is made to point where the captured limb points, the hips travel in
proportion to leg length, and the whole clip is turned so the figure faces forward. The script rebuilds the character's
skeleton from `Tools/blender/data/human_a_rig.json`, which `make_human.py` writes, and prints how closely the limbs follow
the capture (it refuses anything over 4 degrees; the clips are at 0.0).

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

`PlayerWalker.Now` (the `Doing` list) says what he is doing; `PlayerBody.Act` plays the state of that name; `CharacterFactory.Actions` lists clip, speed and
looping. Beyond a person, a little: a second jump in the air is a flip (`Spin` turns the whole body round its middle), a running jump leaves at 5.6 m/s, Ctrl rolls or, at a run, slides (0.92 m high),
and a jump beside a wall at a run becomes up to 0.95 s of running along it, with a kick off on jump. A new move is a clip `ANIM_Human_[Name].fbx`, a line in `Actions` and a `Doing`. Climbs are 0.45 to 2.15 m; anything thinner than 0.6 m is gone over. In
water deeper than 1.3 m he swims; wet banks up to 66 degrees can be scrambled up. All pictures of clips: `CharacterPreview.Clips`.

## Other people

`Tools/blender/make_people.py` makes sixteen people, each a body of its own (age, build, height, skin, hair) with the player's skeleton, so every clip plays on all of them:
men in mundu and shirt, in lungi and T-shirt, at home in a lungi without a shirt, an old man with a thorthu on his shoulder; women in saree, set-mundu, churidar and nightie; a boy and
a girl in school uniform. What MakeHuman does not have is made from the body itself: `wrap` (a cloth that hangs from the widest line above it and falls in folds: mundu, lungi, saree,
skirt, nightie), `sew` (the body's own surface moved outwards: blouse, shirt, trousers), `drape` (a long cloth over the shoulder: pallu, shawl, towel), `slippers`. Skin under cloth is
removed so that it cannot show through. MPFB gives every body the bones of an average man: `fit_bones` moves them with the flesh. `PeopleFactory` dyes some of the clothes another
colour and puts people at shops, on the roads and in front of their houses; auto and jeep drivers are the player's character in khaki.
**Children** (`Person.IsChild`, set by the importer) can never be hurt by anything. `People/Person` is somebody
standing or walking a beat; he turns to a player on foot within 4.5 m, is solid, and is neither drawn nor animated beyond
110 m. `People/Talk` (on the player) finds whoever the player is facing within 2.8 m and, on `E`, shows that person's next
line (`People/Lines`: as said, and what it means). The lines were written by a non-speaker and need the owner's correction.

## Rules learned the hard way

Each of these produced a figure that looked right in one check and wrong in the game.

1. **Never let MPFB put the feet on the ground** (`feet_on_ground=False`). With it on, MPFB moves the body's vertices up
   and then fits the skeleton to the shape as it was before the move: every bone ends up 0.87 m below the flesh it
   drives. `make_human.py` fits first and lifts body and skeleton together at the end.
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
