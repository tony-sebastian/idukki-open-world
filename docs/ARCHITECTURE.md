# Architecture

## Layers
```
Open data  ->  Tools/geo  ->  WorldData/<region>  ->  Unity importer  ->  Generated assets + scene  ->  Game
(DEM, OSM)     (Python)       (raw + json, neutral)   (Editor C#)         (Assets/_Project/Generated)
```
World data is engine-neutral on purpose: another engine can read the same heightmap and JSON.

## Unity project (`Game/`)
- `Assets/_Project/Scripts/Runtime` (assembly `Idukki.Runtime`): game code, by feature folder
  - `Vehicles/` `VehicleSpec` (the real vehicle's figures), `VehicleController` (physics driven by the spec), `VehicleInput` (the only class that reads devices)
  - `Cameras/` `FollowCamera` (third-person chase and first-person driver views)
  - `World/` `WorldPlace` (named real locations), `Ground` (height of the ground when several terrains are
    loaded), `EnvironmentLighting` (owns the scene's sky light)
  - `Rendering/` `DisplayMode` (full screen, `F11`), `QualityLevels` (five levels, settings panel on `F2`, Auto mode driven by measured frame rate)
  - `UI/` `DevHud` (temporary overlay)
  - `DevTools/` `GodMode`, `AutoScreenshot` (`-idukki-shot`)
- `Assets/_Project/Scripts/Editor` (assembly `Idukki.Editor`): tools that never ship
  - `World/WorldImporter` builds the region scene from `WorldData`, using `WorldData` (file model),
    `HeightField` (heights and carving), `RoadNetwork` (roads, junctions, water runs, meshes),
    `SkyAndLighting`, `VegetationFactory`, `BuildingFactory`, `VehicleFactory`
  - `Art/AssetImportRules` (import settings by file name), `MaterialLibrary`, `MeshBuilder`
  - `Build/BuildScript` (one method per platform), `Build/PreviewCapture`
- `Assets/_Project/Tests/Editor` (assembly `Idukki.Tests.Editor`): EditMode tests for the carving code and the world rules
- `Assets/_Project/Generated/<Region>` and the region scene: output of the importer. Not in git, never edited
  by hand; re-run the importer. Hand-placed content will live in separate authored scenes loaded on top.
- `Assets/_Project/Scenes`, `Prefabs`, `Art`, `Audio`: authored content. `Art/ThirdParty/<Source>/` holds downloaded
  CC0 assets; `Art/Vegetation`, `Art/Vehicles`, `Art/Environment` hold assets built by the scripts in `Tools/`.
- `Assets/Settings`: URP assets. `PC_RPAsset` and `Mobile_RPAsset` are the quality tiers.

## Rules that keep it portable
- Gameplay code does not call platform or store APIs directly. Store features (achievements, cloud saves)
  go behind an interface in a `Platform/` folder with one implementation per store.
- Input is read only in `*Input` classes through the Input System.
- Game state that will matter online (position, money, mission progress) lives in plain C# data classes,
  not scattered across MonoBehaviours, so it can be saved and later synchronised.
- Coordinates: 1 unit = 1 metre. Region origin = south-west corner. +X east, +Z north, +Y up.
  Y = 0 is the region's `minHeight` above sea level (stored in `world.json`).
