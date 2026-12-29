# Speed and size techniques by name, and what each one means for this game

Source: a short video the owner sent on 2026-12-29 ("don't type fix the lag, use these 12 words"): a pink seaside city with a police chase, seen from behind the car above and from the air below, with a counter that goes from 6 to 60 frames a
second and from 186 to 1.8 MB while one technique after the other is switched on. Heard, and looked at second by second. Made for a web game, so its numbers are not ours. Seven of its words are about speed, five about size.
"In our game" was checked in this repository, and sizes in GitHub's build log of the same day.

| # | Technique | What the video shows | In our game now | What to do with it here |
|---|---|---|---|---|
| 1 | Frustum culling | what is outside the camera's view is not drawn | Unity does it by itself for everything with bounds | Keep pieces small enough to be left out (roads, walls and flags are cut into pieces). `Graphics.RenderMesh` needs true `worldBounds` |
| 2 | Occlusion culling | what stands behind buildings is not drawn | **none** | The hills here hide a great deal. Unity's baked data does not suit squares that come and go; the GPU kind (GPU Resident Drawer) needs static batching off and shaders made for it. Worth a trial after 3 |
| 3 | Draw call batching | 1,240 calls become 1 | SRP Batcher on, GPU instancing on; static batching was on and was the biggest thing in the game (off since 2026-12-29), see below | Leave it off; the SRP Batcher and instancing do it |
| 4 | Level of detail | a taxi of 60,000 triangles becomes 500 | have it: houses, shops, people, vehicles, trees, with fading | Nothing new |
| 5 | Billboard impostors | far towers are flat pictures | trees: 256 views with facing and depth on one card (`World/FarTreeBaker`, 2026-12-29); far towns are one plain shape | Nothing new |
| 6 | Light baking | 40 live lamps become 0, their glow is painted on | nothing is baked: it does not fit in the workspace's memory, and the light changes with the hour | Half of it: the pool of light under each street lamp as a painted decal or in the tar's own colour, so that every lamp shows its light and only the nearest few are real (`NightLights`) |
| 7 | Object pooling | raindrops are used again, not thrown away | rain, birds, traffic, night lights, clods and dust are used again; walkers are destroyed and made anew | Keep walkers (`Passersby`) and police jeeps and hand them on. No new lists, `RaycastAll` or Linq in anything that runs every frame |
| 8 | Mesh quantization | points of 32 bits become 8 | directions, tangents and colours in 8 bits, triangle lists in 16 (`Art/MeshPacker`, 2026-12-29); painted ground in BC7 | Positions stay at 32 bits: a wall of a house may not open a gap |
| 9 | Trim sheets | one picture dresses every shop | have it: shop boards one sheet, all goods and rooms one picture | Nothing new. New shop things go on the same sheet |
| 10 | Tree shaking | unused code falls off | engine code stripped, shader variants stripped (`ShaderStripping`) | Managed stripping to Medium is possible; saves little here |
| 11 | Audio synthesis | the engine sound is made from maths | **not for us**: the owner marked the generated engine 1 out of 100 and the birds 0 | All our sounds together are 6.4 MB. Recordings stay |
| 12 | Procedural generation | a whole city from one number | have it, from open data and seeds; but the results are stored in the game, not made on his PC | Long term: grass, stones and small roadside things made when a square loads |

## What the build log says
Windows game of 2026-12-29: 4.1 GB, 7.8 GB before packing. By cause:

| What | Before packing | Share |
|---|---|---|
| Glued copies of meshes (`Combined Mesh`, static batching), a second copy of what is in the next two rows | 4.07 GB | 52% |
| Ground of the 127 squares (`Terrain_Tile_*`: heights, painted layers, grass and tree positions) | 1.69 GB | 22% |
| Houses and shops (`Tile_*_Buildings`) | 0.87 GB | 11% |
| Roads, walls, rock, water (`Tile_*_Meshes`) | 0.80 GB | 10% |
| Pictures of the large map | 0.17 GB | 2% |
| Everything else: people, vehicles, trees, textures, sounds | about 0.25 GB | 3% |

All meshes together are 73%; the glued copies alone are 52%. Unity stores such a copy of everything marked static in each square. It costs download, disk, memory and the time a square takes to load, and with the SRP Batcher it gives
little back. So the size comes from the world, but more than half of it is the world stored twice.

**After static batching went off** (build of commit 1ce3e74, measured on GitHub): 4.1 GB became **2.5 GB**; before packing 7.8 became 4.6 GB: meshes 2.5, textures 1.1, other (the ground) 1.0. Not one `Combined Mesh` is left.

## Order for this game
1. **Static batching off** (Player settings): switched off on 2026-12-29, the same 24 day and night pictures compared, only traffic, wind and clouds differ. Never switch it on again. Still to compare: build size, memory, seconds until a square is ready, pictures before and after, and frames a second on the owner's laptop. One line, and the largest gain in the list.
2. **Packed meshes and ground**: done on 2026-12-29. One square: meshes 24.3 to 18.1 MB, ground 14.0 to 9.8 MB; nothing to be seen. What only has to be drawn is no longer kept a second time in ordinary memory. Weigh with `Build/WorldWeight.Print`.
   Largest kinds left: houses, guard stones, road markings; of the ground the heights, the grass map and the trees' places.
3. **Walkers and patrols used again** instead of made anew; then look for what is still thrown away every frame with the Profiler.
4. **Painted light under street lamps.**
5. **Occlusion culling** on the graphics card, as a trial.

## Words to use when asking
Name the technique, the thing, and the number that must change. Never "fix the lag" or "optimise it" alone.
- "Turn static batching off and rely on the SRP Batcher and GPU instancing; report build size, memory with nine squares loaded and draw calls in Kattappana before and after."
- "Pool the walkers: no Instantiate or Destroy after the first minute, and no garbage each frame from `Passersby`."
- "Quantize building meshes to 16-bit positions; no corner may move by more than a millimetre and the size of the buildings file must halve."
- "Level of detail for the bus: 60,000 triangles near, 2,000 beyond 60 metres, the outline within a pixel."
- "Bake the light of the street lamps into the road as a decal; two real lights on Extra Low, the same look from 50 metres."
Measure first, change one thing, measure again, and keep the pictures the same.

**Build of commit 6256b05 (2026-12-29, first on Unity 6000.7.1, measured on GitHub):** the Windows artifact is 1,443 MB. The run took 70 minutes
against 56 for the build before: every asset imported afresh for the new Unity (351 s against 34 s in each job, one time), the world built
anew because the character is art (1231 s against 952 s for the same 127 squares), play tests 32 minutes against 25 (the sunset, lamps and
morning test 374 s against 155 s). Whether the slower world and tests are the new Unity on machines with no graphics card or the machine
GitHub gave is not known; compare the next run's `import.log` and `test-results-play.xml`, and look into that one test if it is still slow.

**Build of 149f635 (the run after):** the one-time parts were gone (first import 41 s) and it still took 63 minutes: world 1194 s, play tests 1897 s, the
sunset test 360 s. So the slowness is lasting, not a slow machine: backlog N12. **Build of e15924f (new order of jobs):** the game was uploaded 25 minutes
after the push (world used again, shaders from the store); the tests then ran 38 minutes on that same world without building it again.

## What each rule costs (decision 0009: measured, then optimised only if slow)

Measured by the rule's own code test in the editor (Mono, not the faster player build), logged as `IDUKKI_COST`. A frame at 60 fps is
16,700,000 ns.

| Rule | A step costs | Allocates | Measured | Verdict |
|---|---|---|---|---|
| `Rules/Water/Swimming.Step` | about 800 ns | nothing | 2026-12-30 | one swimmer a frame: nothing to optimise |
