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

## Licences
Only original work, CC0, or licences that allow commercial use and redistribution in a game. Record every
third-party asset in `docs/ATTRIBUTION.md` before committing it. No ripped models, no logos of real brands
without permission, no AI-generated assets unless the tool's licence allows commercial use and it is recorded.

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
