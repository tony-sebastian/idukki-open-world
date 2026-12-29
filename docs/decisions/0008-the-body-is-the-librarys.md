# 0008 The body is the library's: the Rocketbox man in a boxer, dressed by us

Date: 2026-12-29 (night). Replaces point 1 and 2 of decision 0007. Asked by the owner, in his words: "the hand, I want the hand to look
like the other reference you took... the entire body also, if it looks like the one you showed, from Microsoft, I'm okay. Only the
colours, Kerala brown is required... that character looks much better than this... under the mundu there should be a boxer, so try to
find a character like that. Even the female character also... then on top of that we can wear anything."

## What went wrong with 0007

0007 measured that the Microsoft Rocketbox man reads as a real man and ours as plastic, and still kept our generated body, for three
reasons: no legs under the library's clothes, a fixed face, and eighteen people already on our skeleton. A day of work on skin, hands
and clothes did not bring the generated body to the library's level, and the library's 471 movements, made for its own skeleton, stayed
on the list as "later" while old captures were bent onto the old body. The first reason was also simply not checked far enough: the
library has a man and a woman modelled whole, in underwear.

## Decision

1. **The player's body is `Professions/Sports_Male_01` of Microsoft Rocketbox** (MIT, commit 0943055 of 2022-10-02): a man in trunks,
   barefoot, the whole body modelled, 7,358 triangles, 80 bones, 175 face shapes. The woman's base is `Professions/Sports_Female_01`,
   the same way. Children stay clothed as the library has them; no child is undressed.
2. **A body in a boxer, and everything else worn on top**: mundu let down or folded up, shirt, chappals, later lungi, trousers, sari. The
   dress shop changes what is worn, never the body. Clothes are made by `Tools/blender/garments.py` on a finer copy of him and move as
   cloth in the game (`People/ClothInWind`).
3. **Changed from the library's file, and nothing else** (`Tools/blender/make_man.py`, `Tools/blender/skin_tone.py`): metres and our
   axes; our bone names; thighs hung from the hips and collar bones from the chest; limb bones pointed at the next joint; a root bone
   that only travels; skin repainted to a Kerala brown by what melanin changes (one gain per colour, palms and soles lighter), hair,
   brows and stubble black, irises dark brown; the trunks, which carried lettering, a plain boxer.
4. **Movements: the library's own first.** Walk, jog, run and standing are the library's clips, carried over bone for bone (same
   skeleton, so exactly). What the library does not have (jump, fall, climb, swim, fight, driving) stays from the captures and the
   Quaternius set, carried onto this skeleton by the existing scripts, until better is found or made.
5. **The other people** move to library bodies after the player is right, by the same script.

## Open, and the owner's to decide

- **The face.** The library's faces are painted from photographs and look like particular people; this base's face is European. The
  brief says the main character's face is an original face of a man from Kerala and that a real face is used only with that person's
  written consent. Microsoft publishes these under MIT, but nothing in the library says who the faces are or what they agreed to. Until
  the owner decides, the recoloured library face is a stand-in, to be replaced or reshaped in milestone MF.
- Hair is painted on the scalp in the library. Hair with volume is MF as well.

## Credit

MIT asks that the licence text and copyright line go with the files: `docs/ATTRIBUTION.md`, and the credits screen of the game.
