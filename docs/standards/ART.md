# Art standard (models, textures, materials)

## Look
Grounded and realistic, Kerala colours: laterite red, wet greens, whitewashed walls, clay roof tiles, painted
shop fronts and hand-lettered signs. Reference from real photos of the actual place.

## Units and orientation
- 1 unit = 1 metre. Real-world sizes (door 2.1 m, lane 3.5 m). +Y up, +Z forward. Apply all transforms before export.
- Pivot at the base centre for props and buildings, at the wheel-axle centre plane for vehicles.

## Files
- Models: `.fbx` (or `.glb`), one asset per file, source `.blend` kept in `Game/Assets/_Project/Art/_Source`.
- Textures: `.png` or `.tga`, power-of-two, square where possible. Albedo sRGB; normal, mask and height linear.
- Material workflow: URP Lit, metallic. Maps: `_Albedo`, `_Normal`, `_Mask` (R metallic, G occlusion, A smoothness).
- New vehicles, props, signs, machines and buildings are written in Three.js (`Tools/threejs/models/`, skill `threejs-models`) and come to Unity as FBX parts by way of `Tools/blender/bring_glb.py`.
  The script is the source and is kept; the FBX is made from it again after every change.

## Naming
`<Prefix>_<Category>_<Name>_<Variant>` in PascalCase.
| Prefix | Type | Example |
|---|---|---|
| `SM_` | static mesh | `SM_Building_TeaShop_A` |
| `SK_` | skinned mesh | `SK_Character_Farmer_A` |
| `M_` | material | `M_RoofTile_Clay` |
| `T_` | texture + suffix | `T_RoofTile_Clay_Albedo` |
| `PF_` | prefab | `PF_Vehicle_Jeep_A` |
| `TL_` | terrain layer | `TL_Laterite` |
Anything temporary ends in `_Placeholder` and is listed for replacement in the roadmap.

## Budgets (first pass, per asset at LOD0)
| Asset | Triangles | Texture | LODs |
|---|---|---|---|
| Hero vehicle | 60k-100k | 2 x 2048 | 3 |
| Traffic vehicle | 15k-30k | 1 x 2048 | 3 |
| House or shop | 5k-20k | 2048 shared atlas | 3 |
| Landmark (church, temple, mosque) | 30k-80k | 2 x 2048 | 3 |
| Prop | 200-3k | 512-1024 | 2 |
| Tree | 3k-8k | 1024 atlas | 3 + billboard |
| Character | 20k-40k | 2 x 2048 | 3 |
Every mesh needs LODs, a simple collision mesh and lightmap-safe UVs. Texel density target: 512 px per metre
for hero assets, 256 for the rest.

## Every new model: nothing of this is left out (owner, 2027-01-01)

What was worked out once, for trees, people or vehicles, holds for whatever comes after. A model is finished when each line is done, or its brief says why it does not apply.

1. **Looked at how others have it** (rule 15): free models, open Unity projects, photographs. What was found and taken is in its brief.
2. **Simpler shapes far off:** Mesh LODs at import (`AssetImportRules`), or for shapes made in code a far one (`UmbrellaShape.FarOff`). `NoHeavyModelIsWithoutSimplerShapes`.
3. **Gone when its owner is gone:** what somebody holds or wears is not drawn when he is not, and falls or goes with him.
4. **Shadow only near** (`Attention.CastsAShadow`, or the level's shadow distance).
5. **Drawn together:** one material for all of a kind, instancing on, one shared mesh; no mesh or material made for each copy.
6. **Wind, if wind would move it** (`IdukkiWind.hlsl`, or a few degrees of sway in code), and **rain**: wet, and dry under a roof (`IdukkiWet.hlsl`, `RoofsAround.IsOver`).
7. **Not all alike and not all at once:** colours, sizes and moments differ by the number of whoever has it (P-0061's trees, `WayOfWalking`, `UmbrellaHabit`).
8. **The phone:** measured on High there ("Measure this device"); what it costs is in the brief.
9. **In its own folder** under `Art/<Kind>/<Name>/` with its pictures, its movements in `Animations` inside it, the prefixes above, and its licence recorded.
10. **Held by a real hand:** fingers that go round it (`HandGrip.HoldOnTo`, `InTheFist`), looked at from close by before it is called done (P-0105).

## Licences
Only original work, CC0, or licences that allow commercial use and redistribution in a game. Record every
third-party asset in `docs/ATTRIBUTION.md` before committing it. No ripped models, no logos of real brands
without permission (one exception by the owner's word: the two state buses, decision 0011), no AI-generated assets unless the tool's licence allows commercial use and it is recorded.

## People and culture
Faces of real people are not used without their consent. Religious buildings and rituals are shown with
respect and accuracy; when unsure, ask someone who practises.

## Clothes

Every garment, on anybody, is made and checked by the seven steps in the project skill, "Characters: no compromise" (root cause:
`docs/PROBLEMS.md`, P-0031). A garment is not finished, and is not shown or put into the game, until:

- **the layers test** (`docs/ANIMATION.md` step 6b) finds nothing: every layer in its own test colour, all that is worn, eight sides, in Unity;
- **the see-through test** (`garments.through`) reports nothing: skin under it, every garment under it and its own folds, in all eight moves, in every way it is worn;
- it has been looked at close, sitting, in a high step, in a stride and from below;
- the body under it is whole, and the cloth has an inside at every edge;
- **if Unity's `Cloth` moves it, it has capsules to lie on** (P-0070; the owner, 2026-12-31: "a major rule"): one along each thigh and calf, spheres from leg to leg, and
  only one layer of cloth in a place. `CharacterTests.ClothThatMovesByItselfHasLegsToLieOn` fails without them. Cloth that only follows the bones needs none.
