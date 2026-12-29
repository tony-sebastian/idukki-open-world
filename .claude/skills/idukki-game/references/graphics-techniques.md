# Graphics techniques by name, and what each one means for this game

Source: two short videos the owner sent on 2026-12-29 (`kaivo_edits`, "say these ten words", a dragon over a river valley; `smartduke.studio`, "use these 8 keywords", a camper van), heard, and
looked at frame by frame. Their point: "make it epic" or "make it realistic" changes nothing; naming the technique does. Both add one technique at a time to the same scene, so what each one gives can be seen.
Their scenes are made for the web, not Unity: take the technique, not the code. "Have it" was checked in this repository and in the URP package of 6000.3.31f1 on that day; check again before building.

**State:** the first of the order below, time of day with lamps at night, was built on 2026-12-29 (`docs/WORLD_LIFE.md`, "The time of day"); the table shows the state before it.

**What the frames show that the words do not say.** Most of the change in the first video comes when the sun goes low and gold (from "soft shadows" on), and the haze after it is lit by that sun. In the second it is again the
low sun, then night with lamps. Our sun stands still at one height. That, not a missing effect, is the largest difference between their pictures and ours.

## The eighteen techniques

| Technique | What it does in the video | In our game now | What to do with it here |
|---|---|---|---|
| Displacement | flat hills become layered cliffs | terrain has real heights at 2 m; rock is a flat picture | Real geometry on rock close to the player: the arch gorge, crags, cut rock, rubble walls. Bake it into meshes in the importer (URP terrain has no tessellation). Never on roads, and never more than about half a metre: heights stay the real ones |
| Normal maps | every scale gets an edge | have it: ground, walls, bark, roads | Missing on people other than the player, and on vehicle parts: cloth weave, skin, canvas, seats, tyre side |
| Roughness | wet rock shines, dry rock is dull | have it on scans; tar and earth turn glossy in rain | Wet rock at streams, under dams and in rain; a wet line along every bank |
| Ambient occlusion | shade in every crack | have it (screen space, 0.4 at 0.3 m), Medium and up | Nothing new; Low and Extra Low could have it painted into model corners |
| Soft shadows | puts the dragon on the ground | have it, high quality, up to 4 cascades | Nothing new |
| Subsurface scattering | sun glows through the wings | leaves only (`Idukki/Foliage`, `_Through`) | Ears, noses and fingers against the sun; cloth of mundu and saree, paper flags, jeep canvas, banana leaves |
| Volumetric fog | light shafts, a valley with depth | plain haze by distance, and mist weather | The one that suits Idukki best: morning mist lying in valleys, shafts between trees. URP has none, so it is our own full-screen pass at half size or less that reads height and the sun's shadow map |
| Depth of field | tells you where to look | none | Only while talking to somebody, in a shop, in mission scenes and photo mode. Never while driving or walking: the player looks where he likes |
| Motion blur | makes it fast | none | Weak, camera only, from about 50 km/h, with a switch in Settings (it makes some people ill). High and Ultra |
| Bloom | fire glows | have it (0.22 above 1.1) | Enough by day; look again when there are lamps at night |
| Procedural geometry | one box bends into a van | have it: roads, dams, walls, shops, trees, vehicles | The auto, bus and jeep could take rounder edges and panel gaps, as the van gets at this step |
| PBR materials (clear coat, glass, chrome) | paint looks like paint | PBR yes, clear coat no | A clear coat in `Idukki/Coachwork` (a second, sharp highlight over the colour), less of it where there is dirt |
| GPU instancing | thousands of trees and grass | have it | Nothing new |
| Procedural textures | gravel road drawn by code | dirt, trail and water are; ground is scanned | Scans stay better for ground. Use code for what changes: puddles, tyre marks, moss, damp on walls |
| Shadow mapping (low sun, long shadows) | long shadows over the road | shadows yes, low sun no | Comes with the time of day |
| Scroll animation | floor, kitchen and bed fly in | does not apply (a web page) | The idea can serve menus: a vehicle or a bought house shown piece by piece as things are chosen |
| Emissive materials | lamps glow at night | lamp of the police jeep, indicators faintly; headlamps do not light the road | Headlamps, tail lamps, shop signs, windows, street lamps, the festival's lights. Needs night |
| Night sky | stars behind the van | none | With the time of day |

The second video ends on a page where the van's colours and fittings are chosen with prices: a good pattern for a workshop where the player paints his jeep and buys fittings (`Player/Wardrobe` and `UI/DressShop` do the same for clothes).

## Order for this game (most change for the work first)
1. **Time of day**: the sun rises and sets; gold mornings and evenings with long shadows, a real night with stars and lamps. Emissive lamps and headlamps belong to it. Everything that assumes one sun must follow it:
   sky picture, sky light, haze, reflections, far trees' pictures, birds, shops' hours. `Weather` already moves sun, sky and haze: build on it. Additional-light shadows stay off until a lamp needs them.
2. **Volumetric mist** in the valleys, lit by the low sun.
3. **Rock with real shape** near the player.
4. **Clear coat** on vehicles, **light through cloth and skin**.
5. **Wet edges**: banks, rock, walls, puddles.
6. **Motion blur** weak, and **depth of field** for talk and missions.
Costs: 2 and 6 are for Medium or High and up, never Extra Low or Low (the owner's laptop). Each gets its value in `QualityLevels`. Time of day must work on every level.

## Words to use when asking for a picture
Name the technique, the thing it is on, and what must be seen when it is right. Never "make it better", "epic" or "realistic" alone.
- "Low sun 12 degrees above the ridge, warm, shadow mapping with long soft shadows across the road; the shaded side of the jeep still shows its colour."
- "Volumetric fog in the valley under 40 m above the river, thickest at the water, light shafts where the sun comes between trees; the far ridge fades, the road ahead stays readable."
- "Displacement baked into the rock of the gorge, 10 to 40 cm, layers lying as in the photograph; wet rock with low roughness below the spray line, dry rock dull above it."
- "PBR paint with clear coat on the jeep: a sharp sun highlight over a softer one, sky reflected on the bonnet, both dull under red dust."
- "Subsurface scattering on a white mundu and on ears against the sun; never on the shaded side."
- "Emissive headlamps with a real light in front: 40 m of lit road, grass at the edge catching it, bloom only round the lamp."
- "Depth of field in the talk view: both eyes sharp, the shop behind soft; off as soon as he walks."
Then judge it as these videos do: same place, same camera, one technique switched on at a time, before and after side by side.

## HDRP: does it run here? (tried on 2026-12-29)
Yes, slowly. HDRP refuses OpenGL, so it needs Vulkan on the processor: `apt-get install mesa-vulkan-drivers`, set the project's Linux graphics API to Vulkan, and start Unity with `-force-vulkan -force-device-index 0` (without the
index Unity rejects a device that is a processor and drops back to OpenGL). An empty test scene with physical sky, volumetric fog and soft shadows: first picture 110 s, then 4.9 s a picture at 960 x 540. Enough for stills; play tests,
which need thousands of frames, would have to run without drawing. Ray tracing cannot be tried here. Not tried: the real world in HDRP, and a build on GitHub.
Unity adds no new features to HDRP and puts its new light (real-time bounced light, reflections, physical sky) into URP: weigh that before moving. The decision (`docs/decisions/0001`) is still URP; the owner is ready to give up weak PCs
for a better picture. Moving would mean new versions of our 11 shaders and all materials, the ground, the weather and the night.
