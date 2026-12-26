# Idukki Open World

An open-world game set in the real hills of Idukki district, Kerala, India. The world is built from real elevation
and real roads; the goal is a Kerala-first game with driving, exploration and missions around Perinjamkutty,
Melechinnar, Nedumkandam, Kattappana and Adimali.

**Status:** pre-alpha, milestone 0.1 "Real Ground". One 11.0 km x 10.5 km region (Perinjamkutty, Melechinnar,
Manjappara, Karithodu, Kailasam, Ponnamala, Parathodu, Panickankudy, Mullarikudy) is drivable at true 1:1 scale
on real terrain and the real road network. Buildings, vehicle and textures are grey-box placeholders.

| | |
|---|---|
| Engine | Unity 6.3 LTS (`6000.3.31f1`), Universal Render Pipeline |
| Language | C# |
| Platforms | Windows first; Linux, macOS and Android planned |
| World data | Copernicus DEM GLO-30 + OpenStreetMap (open data only) |

## Play a build

Unzip a build and run `IdukkiOpenWorld.exe`.

| Action | Keys |
|---|---|
| Drive | `W` `S` / arrow keys, steer `A` `D`, brake `Space`, recover `R` |
| View | `V` switches third-person and first-person |
| God mode | `F1` toggles free flight: `WASD` move, `E`/`Q` up/down, hold right mouse to look, `Shift` fast, `Ctrl` slow, `T` drops the jeep under the camera |
| Quit | `Esc` |

## Repository layout

```
Game/                 Unity project (open this folder in Unity Hub)
  Assets/_Project/    everything we author: Scripts, Scenes, Prefabs, Art, Audio, Generated
  Assets/Settings/    URP quality tiers (PC, Mobile)
WorldData/<region>/   engine-neutral world data: heightmap + roads/water/buildings/places
Tools/geo/            scripts that build WorldData from open sources
docs/                 vision, architecture, standards, decisions, roadmap
.claude/skills/       the agent skill for this project (read by Claude and other coding agents)
.github/workflows/    CI builds
```

## Get started (developers)

1. Install Unity Hub and editor **6000.3.31f1** with Windows build support. A free Unity Personal licence is enough.
2. Clone this repository and open the `Game` folder in Unity Hub.
3. Build the world from data: menu **Idukki > World > Import Perinjamkutty** (a few minutes; the generated
   terrain, meshes and scene are not stored in git).
4. Open `Assets/_Project/Scenes/Perinjamkutty.unity` and press Play.
5. Build: menu **Idukki > Build > Windows 64-bit** (output in `Builds/Windows`).

Read [CONTRIBUTING.md](CONTRIBUTING.md) before your first change. Coding agents start at [AGENTS.md](AGENTS.md).

## Documentation

- [Vision](docs/VISION.md) and [Roadmap](docs/ROADMAP.md)
- [Architecture](docs/ARCHITECTURE.md), [World data pipeline](docs/WORLD_DATA.md), [Build and release](docs/BUILD.md)
- Standards: [code](docs/standards/CODING.md), [art](docs/standards/ART.md), [audio](docs/standards/AUDIO.md), [git](docs/standards/GIT.md)
- [Decision records](docs/decisions/) and [Changelog](CHANGELOG.md)
- [Data and asset attribution](docs/ATTRIBUTION.md)

## Licence

Not yet chosen. Until a licence file is added, all rights are reserved by Tony Sebastian. World data keeps its
source licences (see [ATTRIBUTION](docs/ATTRIBUTION.md)).
