---
name: threejs-models
description: Build a 3D model for the game in Three.js code and carry it to Unity as FBX parts - vehicles, furniture, tools, signs, buildings, machines, and movements of their stiff parts. Use before any new model that is not a person, an animal, a garment or a plant.
---

# Models built in Three.js

A model is a JavaScript file that draws it from measures. One command builds it and takes pictures of the finished file in some seconds, so it is looked at and mended many times in
the time one slow round would take. No paid tool, no downloaded parts, nothing made by an AI picture model: original work, so the licence is ours.

## Three.js or Blender
| The model | Made in |
|---|---|
| Vehicle, machine, furniture, tool, shop fitting, sign, stall, gate, bridge, house, temple or church of straight and turned shapes | **Three.js** (this skill) |
| Anything with lettering or painted patterns (livery, boards, labels) | **Three.js**: the picture is drawn on a canvas in the same file |
| People, animals, clothes, cloth, hair, anything with a skeleton or bent by one | Blender, as the project skill says |
| Trees, grass, leaves | Blender (`make_trees.py`): their wind and far shapes hang on it |
| A model that exists and is good | stays as it is. Nothing is made again only to change the tool |

Blender stays in the chain: it puts corners together, turns the axes and writes the FBX. Nobody has to open it.

## The three commands
```bash
npm install --prefix Tools/threejs                                                     # once on a machine (Three.js, MIT)
python3 Tools/threejs/make_model.py hand_cart /tmp/cart                                # GLB, figures (.json), five pictures: look at every one
Tools/dev/blender.sh -b -P Tools/blender/bring_glb.py -- /tmp/cart/SM_Prop_HandCart_A.glb Game/Assets/_Project/Art/Props/HandCart
```
- Needs Chrome and Python's playwright (`pip install playwright`; without Chrome also `playwright install chromium`). It draws without a graphics card.
- `--look cab=-0.1,2.3,3.2,-0.7,1.5,4.6` takes one picture more, from a place to a place (metres in the model): the driver's eyes, a passenger's seat, a hinge from close by. Four of them take 20 seconds.
- `--set name=value` hands an option to the model: `--set kind=fast`. `--no-pictures` when only the file is wanted.
- `bring_glb.py --share 0.35` keeps about a third of the triangles (traffic); `--moves` adds an FBX with the movements; `--blend file.blend` keeps a Blender file to edit by hand.
- A picture sheet comes out as `T_..._Livery_Albedo.png`: copy it beside the FBX.

| File | What it does |
|---|---|
| `Tools/threejs/models/hand_cart.js` | the shortest whole example: **copy it to begin** |
| `Tools/threejs/models/state_bus.js` | the large example: Minnal and Super Fast, seats, door, livery, lights |
| `Tools/threejs/lib/kit.js` | `assemble` (parts, slots, sheet), `bake` (movements), `exportGlb`, `picture` |
| `Tools/threejs/fonts/` | five fonts for lettering, SIL Open Font License, their texts beside them |

## How a model is written
1. **Look first** (rule 15 and the list in `docs/standards/ART.md`): photographs of the real thing from every side, its real measures. Photographs are only looked at, never put on the model.
2. **Write the measures at the top**, in metres. +Y up, **+Z front, +X the model's left**, ground at y = 0. Vehicles: origin on the ground midway between the axles.
3. **Build it from groups**, one for each thing that moves. Turned shapes `LatheGeometry`, bent pipes `TubeGeometry`, cut plates `ExtrudeGeometry` of a `Shape`, boxes `RoundedBoxGeometry`:
   a sharp edge catches no light and looks like a toy. Repeat with a loop. One function for each piece, no function longer than 60 lines in a new model, a file of at most 400.
4. **What makes it real is the small things:** gaps between panels, rubber round the glass, hinges, screws, the underside, the inside of everything one can look into, worn paint. Nothing is a plain box.
5. **Few materials.** `slot(material)` gives each one a name; all of one name become one mesh and one draw call. Names that the game knows already are used again
   (`Paint Trim Stripe Rubber Rim Metal Glass Seat Dark Floor Lights Amber RedLight Plate Board`). Never more than 20 for a vehicle one sits in, 1 to 4 for a prop.
6. **Pictures on one sheet** (`sheet`: size and a place for each canvas), widths and heights powers of two, at most 4096. Slot `Livery`; `LiveryCut` where holes are cut out.
   Malayalam: `ctx.font` with the Baloo font, and read every word on the picture: joined letters must be joined.
7. **Thin sheets** get `side: THREE.DoubleSide`; the kit then makes a real second side, because URP Lit draws only one. Closed bodies stay one-sided: half the triangles.
8. **`build(options)` returns** `name` (`SM_...`), `parts` (each with `source` and `origin`, the place of its hinge or hub), `slot`, and if there are any `sheet`, `points` (seat, eye, lamps) and `clips`.
   A part that is the mirror of another is called `WheelFR` or `WheelRR`: it is in the GLB and its pictures, not among the FBX files.
9. **Budget** (ART.md): hero vehicle 60k-100k, traffic 15k-30k, house 5k-20k, prop 200-3k. The command prints the number.

Only shape, flat colours, pictures, names, places of the parts and baked movements reach Unity. Shaders, lights, shadows, glow and anything Three.js works out while drawing do not.

## Into the game
- In Unity `SM_X_Body` is turned 180 degrees (`Part("Body", ..., 180f)`), `Wheel` 180 on the left and 0 on the right. Nothing else has to be turned.
- **The .json beside the GLB holds the numbers the factory needs**, in the game's axes (x right, y up, z forward, from the ground midway between the axles): `parts.*.at`, `points`,
  `materials` (colour, smoothness, metallic of every slot). Take them from there, never by eye. The prefab's own origin is `Ride` higher: subtract it from y.
- Materials are made by the factory from the slot names (`MaterialLibrary`). `Livery`: `Plain(name, picture, smoothness)`. `LiveryCut`: the same picture with alpha clipping on.
- Simpler shapes for far off are made by `AssetImportRules` at import; check that they hold (`NoHeavyModelIsWithoutSimplerShapes`). A bus of the traffic uses the `--share` file.
- A new vehicle then is: the model script, a `VehicleSpec`, a factory method, a `VehicleCabin`.

## Movements
`clips: (root) => [bake(root, "DoorOpen", 1.5, { Door: (t) => [0, angle(t), 0] })]` writes keys, 30 a second. Only for **stiff parts** (door, lid, fan, gate, sign in the wind).
- In the game wheels, steering and doors are turned by code: take the hinge from `parts.*.at` and the angle from the clip, and no clip is needed. `AssetImportRules` also switches animation off for all
  that is not a character.
- For a clip in Unity: `--moves`, and a line in `AssetImportRules` that allows `Generic` animation for that folder. The moving FBX keeps its own axes; look which way it faces.
- People are never moved this way: `docs/ANIMATION.md`.

## Before it is called done
- [ ] All five pictures looked at, and one from close by of every side that the player can stand beside or sit in.
- [ ] No hole when seen from inside; no two faces in one plane (they flicker); wheels touch the ground; nothing floats.
- [ ] Triangles and slots within budget; the line `THREEJS ...` copied into the brief.
- [ ] **Seen in Unity**, in daylight, at night and in rain, near and far, and measured on every level (rule 15).
- [ ] Row in `docs/ATTRIBUTION.md`, line in `CHANGELOG.md`, `Tools/lint/lint.sh` clean.
- [ ] No name or badge of a real company, unless the owner said so. He did for the two state buses (decision 0011): they are built with `--set realNames=true`. The maker of the chassis stays off (`maker`).

## Known
- The pictures of `make_model.py` are drawn by Three.js. They show the shape truly, not Unity's light.
- The corners of the two sides of a thin sheet are 0.6 mm apart on purpose: nearer, Blender takes them for one and a side is lost.
- `state_bus.js` (with `state_bus/`: measures, livery, shapes) is still longer than a new model may be: it came from a film of the owner's.
- UVs overlap. If light is ever baked on such a model, let Unity make the second set (`generateSecondaryUV`).
- The Unity package glTFast would read the GLB directly; it is not used, because every other model here is FBX and a package more is a thing more to keep up.
