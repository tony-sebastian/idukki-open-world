# Open World Core

What any open-world game can use, made for one game and kept apart from it: nothing here knows that game (the compiler sees to it).

| Folder | Assembly | What is in it |
|---|---|---|
| `Rules` | `OpenWorld.Rules` | What is decided, in plain C# that cannot see the engine: driving and gears, walking, jumping, falling, swimming, water, weather and hour, levels of graphics, touch controls, how people take a blow, the log's lines |
| `Runtime` | `OpenWorld.Runtime` | The components that carry it out. In layers, each using only those before it: `Core`, `Controls`, `World`, `Rendering`, `Audio`, `Vehicles`, `People`, `Cameras`, `Player` |
| `Shaders` | | What it is drawn with: water, rain and wet ground, wind in leaves and grass, trees from near to far, roads, sky, skin, paint of vehicles, windows, lamps. Names `OpenWorld/...`, what all of them share `_World...` |
| `Tests/Rules` | `OpenWorld.Tests.Rules` | The tests of the rules. In Unity (`testables` in the project's manifest), or without it in seconds |

## A new game on it

1. Put this folder into the new project's `Packages`, and `"testables": ["com.tonysebastian.openworld"]` into its `manifest.json` if its tests are to run there.
2. Give `Rules/ThisGame.cs` the new game's marks, **before the first player starts it**: his settings are kept under them.
3. Say who the player is: one class that is `IHim` (`Runtime/Core/Him.cs`) and, if the game keeps anything, one that is `IKept` (`Runtime/Core/Kept.cs`).
4. New vehicles are figures: `Rules/Vehicles/VehicleSpec.Models.cs`.

## What it still takes from the game

- Pictures, sounds and models, and what makes materials of them (`Scripts/Editor/Art`).
- The vehicles of this game stand in `VehicleSpec.Models`, because tests, builder and game all ask for them by name.
- The player as a whole (`PlayerSession`) is the game's: he goes home, dresses and works. His walking, swimming, climbing, getting in and out are here.
