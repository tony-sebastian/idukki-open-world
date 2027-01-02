# Idukki Open World

An open-world game set in the real hills of Idukki district, Kerala, India. The world is built from real elevation
and real roads; the goal is a Kerala-first game with driving, exploration and missions across the whole Idukki district.

**Status:** pre-alpha, milestone 0.2 "Feels Real" in progress. A large part of Idukki district (120 squares of about 2 km, some 500 square kilometres, with its towns, villages, reservoirs and dams) is drivable at
true 1:1 scale on real terrain and the real road network, with scanned ground textures, a photographed sky, forest
placed from satellite land cover, grass, streams in real channels, a modelled hill jeep and generated houses and
shops. The surrounding 11 km of hills is drawn as backdrop. Driving physics follows the real vehicles' figures; sound is being replaced piece by piece, the jeep first.

| | |
|---|---|
| Engine | Unity 6.7 LTS (`6000.7.1f1`), Universal Render Pipeline |
| Language | C# |
| Platforms | Windows first; Linux, macOS and Android planned |
| World data | hills from Copernicus DEM GLO-30 and ESA WorldCover (open data only); roads, places and names our own |

## Play a build

Unzip a build and run `IdukkiOpenWorld.exe`.

| Action | Keys |
|---|---|
| Drive | `W` `S` / arrow keys, steer `A` `D`, handbrake `Space`, horn `H`, recover `R` (all can be changed in Settings) |
| On foot | `F` gets out of the vehicle and back in; `W` `A` `S` `D` walk, `Shift` runs, `Space` jumps, mouse looks |
| View | move the mouse to look around; `V` switches third-person and first-person at the wheel |
| On screen | minimap, health and the nearest place bottom left; speed, gear and revs bottom right |
| Display | starts full screen; `F11` switches to a window |
| Menu | `Esc` pauses and opens the menu: Resume, Settings, Quit. Settings has Graphics (Auto, Extra Low, Low, Medium, High, Ultra, full screen), Controls (change any key, mouse sensitivity) and Sound (volumes). Everything is saved |
| God mode | `F1` toggles free flight with no limits: mouse looks, `W`/`S` along the view, `A`/`D` sideways, `E` or `Space` up, `Q` down, mouse wheel sets speed, `Shift` fast, `Ctrl` slow, `T` drops the jeep under the camera |

## Repository layout

```
Game/                 Unity project (open this folder in Unity Hub)
  Assets/_Project/    everything we author: Scripts, Scenes, Prefabs, Art, Audio, Generated
  Assets/Settings/    URP quality tiers (PC, Mobile)
WorldData/<region>/   engine-neutral world data: heightmap + roads/water/buildings/places
Tools/geo/            scripts that build WorldData from open sources
Tools/dev/            check.sh: import, edit tests and play tests in one command
docs/                 vision, architecture, standards, decisions, roadmap
.claude/skills/       the agent skill for this project (read by Claude and other coding agents)
.github/workflows/    CI builds
```

## Get started (developers)

1. Install Unity Hub and editor **6000.7.1f1** with Windows build support. A free Unity Personal licence is enough.
2. Clone this repository and open the `Game` folder in Unity Hub.
3. Build the world from data: menu **Idukki > World > Import round the Start Only** (4 minutes), or **Import the Whole World** (about 25 minutes; the generated
   terrain, meshes and scene are not stored in git).
4. Open `Assets/_Project/Scenes/Idukki.unity` and press Play.
5. Build: menu **Idukki > Build > Windows 64-bit** (output in `Builds/Windows`).

Read [CONTRIBUTING.md](CONTRIBUTING.md) before your first change. Coding agents start at [AGENTS.md](AGENTS.md).

## Documentation

- [Hand-over](docs/HANDOVER.md): where things stand, the next tasks and what goes wrong. Start here.
- [Problems met, their causes and their fixes](docs/PROBLEMS.md): read before starting on an area, search when something breaks.
- [Vision](docs/VISION.md) and [Roadmap](docs/ROADMAP.md)
- [Architecture](docs/ARCHITECTURE.md), [World data pipeline](docs/WORLD_DATA.md), [Build and release](docs/BUILD.md),
  [Vehicles](docs/VEHICLES.md), [Two-wheelers](docs/TWO_WHEELERS.md), [Characters](docs/CHARACTERS.md), [Animations](docs/ANIMATION.md), [Houses, traffic, saving](docs/WORLD_LIFE.md)
- Standards: [code](docs/standards/CODING.md), [art](docs/standards/ART.md), [audio](docs/standards/AUDIO.md), [git](docs/standards/GIT.md), [checks](docs/standards/CHECKS.md); [newer versions](docs/UPGRADE.md)
- [Decision records](docs/decisions/) and [Changelog](CHANGELOG.md)
- [Data and asset attribution](docs/ATTRIBUTION.md)

## Licence

Not yet chosen. Until a licence file is added, all rights are reserved by Tony Sebastian. World data keeps its
source licences (see [ATTRIBUTION](docs/ATTRIBUTION.md)).
