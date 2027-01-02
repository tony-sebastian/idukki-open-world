# Architecture

## Layers
```
Open data  ->  Tools/geo  ->  WorldData/<region>  ->  Unity importer  ->  Generated assets + scene  ->  Game
(DEM, OSM)     (Python)       (raw + json, neutral)   (Editor C#)         (Assets/_Project/Generated: one scene per square)
```
World data is engine-neutral on purpose: another engine can read the same heightmap and JSON.

## Unity project (`Game/`)
- **`Packages/com.tonysebastian.openworld`: the core** (decision 0013; its `README.md`): what any open-world game can use, `OpenWorld.Rules` and `OpenWorld.Runtime`, two thirds of the code. It knows nothing of this game. The folders below are found in both:
  in the core what is general, under `Assets/_Project/Scripts` what speaks of this land, its people and its story.
- `Assets/_Project/Scripts/Rules` (assembly `Idukki.Rules`, **no engine references**): what the game decides, in plain C# with
  `System.Numerics`, by feature folder (`Water/` first). Nothing here can name `UnityEngine`; everything here has code tests.
  The components below are glue (decision 0009, finished 2026-12-31): none decides more than 25 things, and a test refuses one that does. A component's
  larger jobs are parts of its own in a `...Parts` folder beside it: plain classes that know the engine but are no components.
- `Assets/_Project/Scripts/Runtime` (assembly `Idukki.Runtime`): game code, by feature folder
  - `Vehicles/` `VehicleSpec` (the real vehicle's figures), `VehicleController` (physics driven by the spec), `VehicleInput` (what the driver is asking for), `SteeringWheel` (the wheel or handlebar the driver holds, and where the hands go on it), `VehicleCabin` (where a person fits in this vehicle: seat, eyes, door side, steering)
  - `People/` `Person` (somebody who lives here), `Talk` (speaking to them), `Lines` (what they say)
  - `Nature/` `BirdLife` (the birds seen: soaring and crossing parties around the camera). Sounds are in `Audio/` (`NatureSound`, `WildlifeSchedule`)
  - `Player/` `PlayerSession` (at the wheel or on foot: getting in and out, who has the cameras and controls, where to come round), `PlayerWalker` (walking, running, jumping, falling), `PlayerHealth` (impact and fall damage, recovery, knock-out), `PlayerBody` (the visible person: in step with the ground on foot, seated with hands on the wheel when driving)
  - `Controls/` `GameControls` (every input action, defined once; keyboard keys can be rebound and are saved; the only class that names devices)
  - `Core/` `GameSettings` (saved player choices: mouse, volumes), `GameState` (is a menu open)
  - `Audio/` `VehicleVoice` (what a vehicle sounds like), made by `VehicleSoundSampler` (recorded loops from a `VehicleSoundBank`) or `VehicleSoundSynth` (generated, for a vehicle without one), `VehicleAudio` (plays it from a vehicle), `GameAudio` (mixer groups and volume sliders)
  - `Cameras/` `FollowCamera` (third-person chase and first-person driver views), `OnFootCamera` (first person on foot)
  - `World/` `WorldStreamer` (loads the squares round the player) and `WorldTile` (one of them), `RoadGraph`, `Route`, `Traffic`, `WaterMap`, `House`, `WorldPlace` (named real locations), `Ground` (height of the ground when several terrains are
    loaded), `EnvironmentLighting` (owns the scene's sky light), `RoadSamples` (every road's centre line as built,
    kept in the scene so tests and later traffic can ask where the roads are)
  - `Rendering/` `DisplayMode` (full screen, `F11`), `QualityLevels` (six levels (a phone has five), Auto mode driven by measured frame rate; chosen in Settings)
  - `UI/` `PauseMenu` (pause and settings, UI Toolkit: `Assets/_Project/UI/Menu/PauseMenu.uxml` + `.uss`), `Hud` (minimap, health, place, speed, gear, revs: `UI/Hud/Hud.uxml`), `MapProjection` (world to map), `GearIcon`, `MapArrow`; shared look in `UI/Tokens.uss`
  - `DevTools/` `GodMode`, `AutoScreenshot` (`-idukki-shot`)
  - `Diagnostics/` the game's own log: `GameLog` (the file beside the game), `Diary` (keeps it through a run, F8), `StartReport`, `Pulse`, `UiReport` (what is on the screen); see `docs/BUILD.md`, "The game's log"
- `Assets/_Project/Scripts/Planning` (assembly `Idukki.Planning`, editor only; decision 0012): **what the world is to be**, before anything is built. `World/` (`WorldRegion` the data, `WorldPlan` all of it planned together,
  `WorldWindow` one square with its margin, `Sheet` a surface), `Roads/` (course, height, crossings, junctions, surfaces, paint), `Ground/` (`HeightField`, `GroundShaper`, lakes, dam), `Water/` (levels, widths, pools), `Sites/` (plots, houses,
  landmarks, shops, the hidden plantation), `Plants/`, `Signs/`. Vectors of the engine, but no object of it: a test refuses `GameObject`, `Mesh` and the like.
- `Assets/_Project/Scripts/Editor` (assembly `Idukki.Editor`): tools that never ship
  - `World/` in folders by what is built: `Ground`, `Water`, `Roads`, `Plants`, `Buildings`, `Vehicles`, `People`, and `Looking` (films and listings to judge it by); the importer itself lies above them.
  - `World/WorldImporter` builds the world from `WorldData` (`docs/WORLD_DATA.md`). It is only the order of the steps: the plan (above), then for each square the steps that share one `WorldBuild`: `RoadPlanner` (course and height of roads and water), `GroundShaper` (relief, channels, road beds,
    pads, cuttings), `TerrainBuilder` (the terrain and its paint), `RoadAndWaterBuilder` (roads, junctions, paint, water,
    bridges), `VegetationPlanter`, `BackdropBuilder`, `ScenePopulator` (buildings, player, cameras, people, screens, sound)
    and `AutoStands`. To change what is built, open the step; to add something, add a step. `WorldFingerprint` and
    `SceneListing` say whether a change altered the world.
  - What the steps use: `Sheets` (a planned surface made into a mesh), `SkyAndLighting`, `VegetationFactory`, `BuildingFactory`, `VehicleFactory`, `MapBaker` (the minimap's picture)
  - `Art/AssetImportRules` (import settings by file name), `MaterialLibrary`, `MeshBuilder`
  - `Build/BuildScript` (one method per platform), `Build/PreviewCapture`
- `Assets/_Project/Tests/Editor` (assembly `Idukki.Tests.Editor`): EditMode tests for what needs Unity's types
- `Assets/_Project/Tests/Planning` (assembly `Idukki.Tests.Planning`): the plan of the world: carving, junctions, paint, edges
- `Assets/_Project/Generated`, the squares in it and `Scenes/Idukki.unity`: output of the importer. Not in git, never edited
  by hand; re-run the importer. Hand-placed content will live in separate authored scenes loaded on top.
- `Assets/_Project/Scenes`, `Prefabs`, `Art`, `Audio`: authored content. `Art/ThirdParty/<Source>/` holds downloaded
  CC0 assets; `Art/Vegetation`, `Art/Vehicles`, `Art/Environment`, `Art/Characters` hold assets built by the scripts in `Tools/`
  (people: `docs/CHARACTERS.md`).
- `Assets/Settings`: URP assets. `PC_RPAsset` and `Mobile_RPAsset` are the quality tiers.

## Rules that keep it portable
- **Rules and glue** (decision 0009, `docs/standards/CODING.md`): the game's rules are in `Idukki.Rules`, which cannot see the
  engine; components pass numbers in and apply what comes back; the engine keeps physics, animation, cloth, rendering and audio.
  Enforced by the compiler and by `ArchitectureTests`.
- Gameplay code does not call platform or store APIs directly. Store features (achievements, cloud saves)
  go behind an interface in a `Platform/` folder with one implementation per store.
- Input is read only in `*Input` classes through the Input System.
- Game state that will matter online (position, money, mission progress) lives in plain C# data classes,
  not scattered across MonoBehaviours, so it can be saved and later synchronised.
- Coordinates: 1 unit = 1 metre. In the data the origin is the world's south-west corner; in the scenes it is the corner of a square near the first village (`WorldPlan.ToScene`). +X east, +Z north, +Y up.
  Y = 0 is the region's `minHeight` above sea level (stored in `world.json`).
