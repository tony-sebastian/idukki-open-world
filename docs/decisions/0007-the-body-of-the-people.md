# 0007 The body of the people: keep the generator, rebuild what is on it

Date: 2026-12-29. Asked by the owner: "see whether we should improve it or try to get something good" from open source.

## What was compared

Measured here, same light, same camera (`/tmp/bodies/work/look.py`, pictures kept out of the repository):

| | Ours today (MakeHuman / MPFB2) | Microsoft Rocketbox, Male_Adult_01 |
|---|---|---|
| Licence | CC0 | MIT (LICENSE.md in the repository, read 2026-12-29) |
| Triangles | 25,750 in 6 parts | 7,440 in 1 part |
| Bones / finger bones | 64 / 30 | 80 / 31 |
| Face shapes | 5 | 0, or 176 in the `_facial` file |
| Skin picture | one soft 2048 sheet for the whole body, no relief map | 2048 for the head and 2048 for the body, each with relief and shine maps |
| Clothes | wrapped by code, plain picture | made by an artist, folds drawn into relief maps |
| Under the clothes | a whole body (legs, feet, chest) | nothing: the clothes are the body |
| Face | any face from about 900 sliders | fixed |

Looked at side by side, the Rocketbox man reads as a real man with a third of the triangles: veins and knuckles on the hand,
cloth that looks woven, natural proportions, fingers at rest. Ours looks like plastic. The difference is not the mesh; it is
pictures, proportions, clothes and the hand pose.

Also looked at: CharMorph (bases are CC BY or AGPL, the CC0 "Vitruvian" base is not in its data repository), Blender Studio
human base meshes (CC0, no rig, no skin), MetaHuman (best there is, may be used in Unity since June 2025, but is made in
Unreal's tools on a strong Windows PC and nothing says its files may sit in a public repository). The motion catalogue the
owner linked lists motion sets only; it holds no characters.

## Decision

1. **Keep the MakeHuman generator as the body of every person.** It is the only free source that gives a Kerala face of our
   own, bare legs, feet and chest for a mundu, one skeleton for all 18 people, and CC0 for a public repository and a sold game.
   No free ready-made man in a mundu exists; a scan of a real person is ruled out by the brief.
2. **Rebuild what is on it, with the Rocketbox man as the bar to beat**: skin with photographed detail and a relief map, head
   on its own sheet; proportions of a real Kerala man; shirt and mundu made as cloth (pattern, simulation, folds baked to a
   relief map, woven cotton); hands at rest; a natural standing pose.
3. **Nothing is shown to the owner until it beats the Rocketbox man in the same picture**, scored by us first.
4. **Take from Rocketbox what it is good for** (MIT, credit in ATTRIBUTION when used): its 471 animation files (turns, sitting
   down and standing up, talking with the hands, waiting) as a motion source, and its 25 animals (cows, goats, dogs, hens,
   ducks, a bull) for the animals item of the backlog.
5. MetaHuman stays a later option for the main character's head alone, if the owner has a PC for it and agrees the files stay
   out of the public repository.

## The mundu (owner, 2026-12-29; corrected by him the same evening)

His description, which replaces the first note below where they differ: one big rectangle. One end is brought round the body to
the front on his left and held at the hip; the part that comes round to his right is gathered into pleats (njurukku) and tucked
in at the waist on the right. It then hangs like a full skirt to the ankle, pleats showing, kara along the bottom and down the
edge, **under** the shirt. Madakki kuthu: the lower half is lifted and tucked at the waist **over** the shirt, so the shirt's
tail is under it, like a shirt tucked into trousers. Let down, it falls back with the kara where it belongs. Both are built
(`garments.mundu`, `folded=True/False`); the key G changes between them (`Idukki.People.Mundu`). He also asked that clothes
move with the body and the wind and are never rigid: backlog B6.

First note:

A white cotton mundu with a kara, worn properly: wrapped once round the waist, the kara down the front on his right and along
the hem. **Folded up (madakki kuthu) is how he wears it by default**: the hem lifted and tucked at the waist, so it ends at the
knee in a fold, two layers thick. Letting it down is a separate option, later.
