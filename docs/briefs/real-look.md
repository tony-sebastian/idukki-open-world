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
