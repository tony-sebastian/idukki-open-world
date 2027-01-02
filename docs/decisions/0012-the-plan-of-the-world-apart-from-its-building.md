# 0012 The plan of the world stands apart from its building

Date: 2027-01-02. Part 5 of the refactor the owner ordered (N65): "what the world builder decides into rules with quick tests, as decision 0009 did for the game."

## Where the code stood

`Scripts/Editor/World` held 32,500 lines. What is decided (where a road runs and how high, where a bridge stands, how the ground is cut, which house goes on which plot, what a sign says) and what is done about it (meshes, materials,
terrain, scenes, files) lay in the same classes. To try any of it, the editor had to start and often the world had to be built: minutes for a question of arithmetic.

## Decision

1. **An assembly of its own, `Idukki.Planning`** (`Scripts/Planning`): about 10,000 lines. It knows `Idukki.Rules` and the engine's vectors, and builds nothing: no `GameObject`, `Mesh`, `Material`, `TerrainData` or `AssetDatabase`.
   `ArchitectureTests.ThePlanOfTheWorldBuildsNothing` refuses them by name.
2. **Why not in `Idukki.Rules`,** which cannot see the engine at all? The plan is `Vector2` and `Vector3` from end to end, and the builder that reads it is too. Another kind of vector would mean turning some hundred thousand points round
   on the way for nothing: this code never ships in the game, and another engine would want its world built by its own tools from the same plan.
3. **The plan hands over, the builder builds.** `WorldPlan` (the whole world), `WorldWindow` (one square with its margin), `Sheet` (a surface: points, triangles, its place in the picture). `WorldBuild` is the window with what the builder
   makes of it; `Sheets.ToMesh` turns a `Sheet` into a mesh.
4. **What the plan needs from outside it is given**: the lettered names for the signs in the constructor, `Told.To` for the words in the log, `Noise.Of` for the engine's noise.
5. **Tests in `Tests/Planning`**, run two ways from the same files: `dotnet test Tools/quick/planning` in seconds where Unity is installed (part of `Tools/lint/lint.sh`), and by Unity's own runner.

## The guard

The world has to come out the same. Before and after: `world-fingerprint.txt` (ground to the millimetre, every road surface), and `SceneListing` (every component of the main scene and the squares round the start), compared line by line.

## What is left in the builder on purpose

The electric lines, drains and posts by the road feel for what has been built (rays against walls and eaves), so they can only be decided while it is being built.

**The same night:** which plant stands where (`Plants/`), which shop is which (`Sites/ShopTrades`) and the course and surface of the off-road track (`Roads/Track`) followed.

## A world that exists nowhere

`Tests/Planning/SmallWorld.cs` plans two squares of invented hillside from beginning to end in a second: a road, a side road, a stream with its bridge, a village, a garden. `SmallWorldTests` asks of it what must be true of every world: the same
map gives the same world, the squares meet, no ground shows through a road, water runs downhill and under the bridge, nothing grows on a road, in the water or in a house, a village has its tea shop. A new rule about the world gets its line there.
