---
name: idukki-game
description: Develop the Idukki Open World game (Unity 6 URP open-world game set in Idukki, Kerala). Use for any work in this repository - code, world data, art, audio, builds, docs.
---

# Idukki Open World - project skill

Open-world game set in the real hills of Idukki, Kerala. Owner: Tony Sebastian. Repository:
`tony-sebastian/idukki-open-world`. Read this whole file before changing anything.

## What the project is
- Vision and pillars: `docs/VISION.md`. Milestones and known gaps: `docs/ROADMAP.md`.
- Why Unity, and what that costs: `docs/decisions/0001-engine-and-pipeline.md`.
- Quality bar: studio practice. Every change is documented, named by the standards, reproducible from the
  repository, and leaves `main` building. Nothing is "temporary" unless its name says `Placeholder`.

## Where things are
| Path | What |
|---|---|
| `Game/` | Unity project, editor `6000.3.31f1`, URP, Input System |
| `Game/Assets/_Project/Scripts/Runtime` | game code, namespace `Idukki.*`, by feature |
| `Game/Assets/_Project/Scripts/Editor` | importer, build and preview tools |
| `Game/Assets/_Project/Generated/<Region>` | importer output - not in git, never hand-edit; run the importer after cloning |
| `WorldData/<region>` | heightmap + `world.json` (engine-neutral) |
| `Tools/geo/build_world_data.py` | builds `WorldData` from Copernicus DEM + OpenStreetMap |
| `docs/standards/` | CODING, ART, AUDIO, GIT - binding for people and agents |

## Rules that are never broken
1. Open data only. No Google Maps, Google Earth or Street View data, tiles, elevation or traced geometry.
2. No licences, passwords, tokens or `UnityEntitlementLicense.xml` in the repository or in chat logs.
3. No third-party asset without a row in `docs/ATTRIBUTION.md`.
4. Gameplay code never calls store or platform APIs directly (see `docs/ARCHITECTURE.md`).
5. `CHANGELOG.md` `[Unreleased]` and affected docs are updated in the same change.
6. Say plainly what is placeholder and what was not tested. Never describe grey-box art as finished.

## Standard loop for any change
1. Read the relevant standard and the files you will touch.
2. Make the change on a branch (`docs/standards/GIT.md`).
3. Compile and re-import if world code changed (commands below). Fix every `error CS`.
4. Capture previews and look at them. Check the jeep is on a road, roads sit on the terrain, nothing floats.
5. Build Windows. Confirm `IDUKKI_BUILD Succeeded`.
6. Update changelog and docs, commit, push, and send the owner the build zip plus what is still wrong.

## Commands (run from the repository root)
```
U=/opt/unity/Editor/Unity          # or the Hub install path on a developer PC
# import the region scene from WorldData
$U -batchmode -nographics -projectPath Game -executeMethod Idukki.Editor.World.WorldImporter.ImportPerinjamkutty -logFile import.log
# previews on a machine without a GPU
LIBGL_ALWAYS_SOFTWARE=1 xvfb-run -a -s "-screen 0 1600x900x24" $U -batchmode -force-glcore -projectPath Game -executeMethod Idukki.Editor.Build.PreviewCapture.Capture -logFile shot.log
# Windows build -> Builds/Windows
$U -batchmode -nographics -projectPath Game -buildTarget StandaloneWindows64 -executeMethod Idukki.Editor.Build.BuildScript.BuildWindows -logFile win.log
grep -E "error CS|IDUKKI_" import.log shot.log win.log
```
Success markers in the logs: `IDUKKI_IMPORT_OK`, `IDUKKI_PREVIEW_OK`, `IDUKKI_BUILD Succeeded`. Failure: `IDUKKI_FAIL`.
Only one Unity process may have the project open at a time.

## Setting up a fresh cloud Linux workspace
1. Editor: get the release list from `https://services.api.unity.com/unity/editor/release/v1/releases?stream=LTS&platform=LINUX&architecture=X86_64`,
   download the Linux editor `Unity-6000.3.31f1.tar.xz` (about 4.2 GB) and extract to `/opt/unity`.
2. Windows build support: download the `windows-mono` module (`UnitySetup-Windows-Mono-Support-for-Editor-6000.3.31f1.pkg`
   from the same release entry). It is a xar archive holding a gzip cpio `Payload`; extract the payload into
   `/opt/unity/Editor/Data/PlaybackEngines/WindowsStandaloneSupport`.
3. Unity CLI: `curl -fsSL https://public-cdn.cloud.unity3d.com/hub/prod/cli/install.sh | bash` then
   `mkdir -p ~/Unity/Hub/Editor && ln -sfn /opt/unity ~/Unity/Hub/Editor/6000.3.31f1`.
4. Sign-in: run `unity auth login --insecure-storage`, send the printed link to the owner at once (it lasts
   about 5 minutes) and wait. The owner signs in in their own browser. Never ask for or type their password.
5. Licence: after the owner says yes to accepting the Unity Personal terms, run
   `unity license activate --personal --accept-eula`; check with `unity license status`.
   The licence is bound to the machine. A licence file copied from another computer is refused, and the stored
   sign-in cannot be moved between workspaces. If `license status` shows none later, activate again.
6. Python for world data: `pip install numpy scipy tifffile imagecodecs`.
The workspace has 2 CPU cores and no GPU: imports take 1-3 minutes, the first Windows build much longer.

## World pipeline in one paragraph
The home region `perinjamkutty` is 11.0 km x 10.5 km and covers Perinjamkutty, Melechinnar, Manjappara, Karithodu,
Kailasam, Ponnamala, Parathodu, Panickankudy and Mullarikudy. `Tools/geo/build_world_data.py` resamples the
Copernicus 30 m elevation to a 2049 x 2049 16-bit heightmap and
converts OpenStreetMap ways to local metres (origin south-west, +X east, +Z north). `WorldImporter` reads that,
resamples roads every 2 m, smooths each road's height profile, carves the terrain 0.30 m below the road
surface, builds road meshes with colliders, lays water ribbons, puts placeholder buildings on OSM footprints,
paints terrain layers by slope and spawns the jeep on the widest road near the region's main hamlet. Details
and formats: `docs/WORLD_DATA.md`. To add a region, follow "Adding a region" there.

## The world must obey physics (check every import)
- Scale is 1:1. One unit is one metre; terrain size, heights, road widths and vehicle size are real values.
  Never stretch or exaggerate heights or distances to make a view more dramatic.
- Water never flows uphill. Each waterway is ordered from its high end to its low end and its level is clamped
  to a running minimum, then a bed is carved below it. Still water is level. In this region the river runs from
  Melechinnar through Perinjamkutty towards Murickassery.
- Roads sit on the ground, have a level cross-section and a smooth height profile; nothing floats or is buried.
- Buildings stand on level ground with their base below the surface, never hanging over a slope.
- Vehicles have real mass, suspension travel and tyre grip; tune with real numbers, not feel alone.
- When local knowledge from the owner contradicts the data (a flow direction, a road that does not exist),
  local knowledge wins: fix it in the data source and note it in the changelog.

## Code, art and audio
- Code: `docs/standards/CODING.md`. Input only in `*Input` classes; physics in `FixedUpdate`; no magic numbers.
- Art: `docs/standards/ART.md`. Metres, naming prefixes (`SM_`, `M_`, `T_`, `PF_`, `TL_`), LODs, budgets, licences.
  Detailed real models are required for anything the player looks at closely; primitives are placeholders only.
- Audio: `docs/standards/AUDIO.md`. Original Kerala-rooted score composed and rendered in code as adaptive
  stems; build on the owner's music workflow creatively, never copy references.
- Dev tools: god mode (`F1`) and the dev HUD ship in builds for now; keep them independent of gameplay code.

## Talking to the owner
- Plain English, short, lead with the result. Send the build zip and previews as soon as they exist, with a
  list of what is still wrong.
- Ask before: accepting terms, spending money, publishing anything, adding a paid tool. He does not pay for tools.
- When something he asks for breaks a rule above (for example using Google map data), say so and offer the open alternative.

## Decided direction (full record: `docs/decisions/0002-direction-from-owner.md`)
- Present day. Malayalam speech with English subtitles. Realistic, never cartoonish.
- Driving must feel real before anything else is added: physics, camera, first-person (`V`) and third-person views.
- Art: CC0 libraries now, friends' Blender models later, agent-built Blender models allowed; all to the art standard.
- Google Maps and Street View are a visual reference only. Nothing is extracted, measured or stored from them.
- Build detailed from the start: do not ship a crude version of a feature and call it done.

## Open decisions (ask the owner, then record the answer in `docs/decisions/`)
- Game title, and whether the repository will be public and under which licence.
- Player character and story premise; first three missions.
- Git LFS for art and audio once real assets arrive.
