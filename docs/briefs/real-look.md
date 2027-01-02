# A real look at little cost (N39)

The owner, 2027-01-01 00:07: mirrors on all water, light through skin, light in the air, blur of what moves, film colours, hands by IK: "without increasing the GPU"; first see
who has done it already. This is the first look round (2027-01-01). Each point gets its measurements before and after when it is built. Licences are read in full before a line is taken.

## What was found

| Point | Open projects and what Unity itself has | First thought |
|---|---|---|
| Mirrors on water and puddles | **Unity 6.7's own screen space reflections in URP** (shown by Unity on the water of its Oasis scene; `SampleScreenSpaceReflection` in URP's shader library, which our own shaders can call): github.com/Unity-Technologies/Graphics. Planar from the screen's picture, after Ghost Recon Wildlands, with a puddle material: github.com/Steven-Cannavan/URP_ScreenSpacePlanarReflections. Marched in the screen, MIT: github.com/alexmalyutindev/urp-ssr | The planar mirror we have (`WaterMirror`) stays for the river close by. Puddles and brooks: Unity's own first, on the higher levels; on phones the screen's picture mirrored at one height, one cheap pass |
| Light in the air | github.com/CristianQiu/Unity-URP-Volumetric-Light (render graph, sun and lamps, up to Unity 6.5); github.com/sinnwrig/URP-Fog-Volumes (half and quarter size) | Half or quarter size, few steps, only from Medium up; on phones a shaft from the sun's place in the picture |
| Light through skin | The look-up picture of Eric Penner (2011), which paid shaders for URP use too; for the Quest at 72 pictures a second: red-dinosaur.squarespace.com, "Fast Subsurface Scattering for the Unity URP" | One more picture read per point of skin: cheap enough for phones. Only for people close by |
| Blur of what moves | URP has it for the camera and for objects | On High and Ultra, with a switch |
| Hands by IK | Unity's Animation Rigging package; we have our own (`SeatedPose`) | Ours, with more places to hold |

**Beware:** Unity's drawing of many things by the graphics chip itself (GPU Resident Drawer) does not go with a mirror whose view is cut at the water (told by the makers of a
mirror asset for Unity 6). If we ever switch that on, look at `WaterMirror` first.

## What was built (2027-01-01)

| Point | How | Where | Cost |
|---|---|---|---|
| Puddles and wet roads | Our own road shader (`OpenWorld/Road`): one picture of clouds says where water stands, only where the road is level (within about 3 degrees); the wetter, the more. What stands by the road: Unity 6.7's Screen Space Reflection, a volume of its own (`Rendering/WetMirror`), quarter or half size, 16 or 32 steps | Medium, High, Ultra on computers; phones mirror the sky | None when dry: the shader asks one number and the reflection pass is not drawn. Only `OpenWorld/Road` is built with its keyword (`ShaderStripping`), or every lit shader would be built twice |
| Brooks and ponds | A ray of 6 to 12 growing steps in the water's own shader (`Mirror.hlsl`), through the depth and the picture that the water needs anyway for its bed | All levels but the two lowest on phones | Only the points of the water, only where it is looked at flat |
| Light in the air | `Rendering/AirLight`, `OpenWorld/AirLight`: the sun's shadows asked at 8 to 16 places along each look, a quarter of the size each way, laid over without crossing edges; how strong is a rule (`SunInTheAir`) | Medium, High, Ultra on computers | A sixteenth of the points; nothing at night or under dark cloud. Unity's own volumetric fog lies in URP 6.7 but is not released (`VOLUMETRIC_FOG`): look again with each new version |
| Blur of what moves | URP's Motion Blur, camera and things | High, Ultra on computers | It uses what the smoothing over time works out anyway |
| Skin | `OpenWorld/Skin`: each colour of the light reaches round the edge into the shade by its own amount, after the curve of Penner's look-up picture but as sums; two highlights; short dark hair has none | Everybody, every level, phones too | As URP's Lit |
| Materials | Dirt by where a point lies, from one picture: houses (`OpenWorld/Weathered`, far ones the same), what stands at junctions (`OpenWorld/Stands`). Cloth from one picture of creases: clothes, hoods, seats, the bed | All levels | Counted in looks at a picture for each point, not measured in milliseconds yet: houses as before (5), junction things 6 where there were 3, clothes and hoods 1 to 2 more. No new draws but one (the shed's board) |

## Umbrella and petty shop: what others have (2027-01-01)

Searched after the first umbrella had been made without searching (the owner asked; rule 15 was not kept there).

| Found | Licence | Taken |
|---|---|---|
| Mint, "Open Black Umbrella", 18,606 triangles, one shell | CC0 | The dome, the rim cut in between the ribs, the brown handle, by eye. Not the file: it cannot open and is some ten times ours |
| Mint, "Indian Tea Stall" and "Indonesian Warung Stall", 19,000 each | CC0 | Looked at only: jars and goods are painted blobs close up. From the warung: corrugated iron roof, frame of posts, awning |
| github.com/flint21c1996/Umbrella, Unity 6 | none given | Nothing: no licence |
| 3dassets.dev, "Indian Bazaar Street and Temple", light models of stalls and glasses | CC0 | Not reached from the workspace |
| Sketchfab, "Indian Blue Snack Kiosk" | CC BY | Needs an account there |

**What people do with umbrellas in rain, in other games:** openOMSI (bus simulator): half the grown-ups, up first and then open, folded under a roof and at a bus's door, carried
closed. "Any NPCs" (Unreal): half of them, others hurry to a shelter within 60 m. GTA V: eight people in three seconds change to rain. Taken: the ideas, no code. Not done yet:
those without one hurry to the next roof.

**Petty shop, what was taken:** from an environment artist's account of a kiosk of this kind (80.lv, "Texturing Kiosk Inspired by East European Towns", 2026): corrugated iron as a real wave with thickness, not a picture of one.
From one of a potion shop (80.lv, 2025): glass jars whose content is a solid thing with the goods drawn on it, clear glass only round it. Free kiosks (Mint, Grab3D, Carve; CC0) were looked at: single shells
or toy-like, none a Kerala box on legs, so none is used. Scanned planks of Poly Haven (CC0). Cost: 12,000 triangles near, two draws, simpler shapes further off.
