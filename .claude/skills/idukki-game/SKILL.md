---
name: idukki-game
description: Develop the Idukki Open World game (Unity 6 URP open-world game set in Idukki, Kerala). Use for any work in this repository - code, world data, art, audio, builds, docs.
---

# Idukki Open World - project skill

Open-world game set in the real hills of Idukki, Kerala. Owner: Tony Sebastian. Repository:
`tony-sebastian/idukki-open-world`. Read this whole file before changing anything, then `docs/HANDOVER.md` for where
things stand and what to do next.

## What the project is
- Vision and pillars: `docs/VISION.md`. Milestones and known gaps: `docs/ROADMAP.md`.
- Why Unity, and what that costs: `docs/decisions/0001-engine-and-pipeline.md`.
- Quality bar: studio practice. Every change is documented, named by the standards, reproducible from the
  repository, and leaves `main` building. Nothing is "temporary" unless its name says `Placeholder`.

## Where things are
| Path | What |
|---|---|
| `Game/` | Unity project, editor `6000.7.1f1` (always the latest stable one: the owner's rule), URP, Input System |
| `Game/Packages/com.tonysebastian.openworld` | **the core**: what any open-world game can use, `OpenWorld.*`, two thirds of the code (decision 0013). It cannot name the game. New general things go here, with their tests |
| `Game/Assets/_Project/Scripts/Runtime` | game code, namespace `Idukki.*`, by feature |
| `Game/Assets/_Project/Scripts/Editor` | importer, build and preview tools |
| `Game/Assets/_Project/Generated` | importer output - not in git, never hand-edit; run the importer after cloning |
| `Game/Assets/_Project/Art/ThirdParty/` | downloaded CC0 assets (Poly Haven); every one listed in `docs/ATTRIBUTION.md` |
| `Game/Assets/_Project/Art/{Vegetation,Vehicles,Environment}` | assets built by the scripts in `Tools/` (committed) |
| `WorldData/kunnimanikkavu` | heights, land cover + `world.json` (engine-neutral) of the world, 4 x 4 squares; made by `Tools/geo/make_small_world.py` |
| `Tools/geo/fetch_world.sh`, `build_world.py` | (for new hills only) fetch the open data and build `WorldData` from Copernicus DEM + OpenStreetMap + ESA WorldCover |
| `Tools/threejs/`, skill `threejs-models` | **new vehicles, props, signs, machines and buildings are written here first** (rule 16, decision 0011): a model script in JavaScript, one command builds and photographs it, one more makes the FBX parts |
| `Tools/assets/`, `Tools/blender/` | texture fetch, foliage and sky tools; Blender scripts for trees and the jeep |
| `.claude/skills/idukki-game/references/` | notes from research: `graphics-techniques.md` (the look), `performance-techniques.md` (speed and size), `owner-videos.md` (every video the owner sent, what it teaches, what is built), `studio-voice-music.md` (how a studio works, faces that speak, music) |
| `docs/standards/` | CODING, ART, AUDIO, GIT - binding for people and agents |
| `docs/ANIMATION.md` | **before any movement of a person, and for the layers test (step 6b) before any garment is shown**: how a hard one is made, the list it must pass before the owner sees it, the tools, and the book of every hard movement made so far; add to it with each new one (`CLAUDE.md` rule 12) |
| `docs/PROBLEMS.md` | every fault met: what was seen, root cause, fix, guard. Read "Know before you start" first; search it when something breaks; add to it with every fix |

## Rules that are never broken

- **The game's name** is `Idukki.Rules.GameName.Title` and nowhere else. Nothing the player can read says Idukki (owner, 2027-01-02); code names, log marks and this repository keep it.
1. Open data only. No Google Maps, Google Earth or Street View data, tiles, elevation or traced geometry.
2. No licences, passwords, tokens or `UnityEntitlementLicense.xml` in the repository or in chat logs.
3. No third-party asset without a row in `docs/ATTRIBUTION.md`.
4. Gameplay code never calls store or platform APIs directly (see `docs/ARCHITECTURE.md`).
5. `CHANGELOG.md` `[Unreleased]` and affected docs are updated in the same change.
6. Say plainly what is placeholder and what was not tested. Never describe grey-box art as finished.
7. **Rules and glue** (owner's major rule, decision 0009). What the game decides is a rule in `Scripts/Rules` (`Idukki.Rules`; what any game could use: `OpenWorld.Rules` in the core; both
   cannot see `UnityEngine`) with code tests written with it. A `MonoBehaviour` passes numbers in and applies what comes back; it
   decides nothing. Never add a component to `docs/standards/components-holding-rules.txt`, never raise a number in it to make room
   for new rules, never loosen `ArchitectureTests`.
8. **Every fault fixed is written into `docs/PROBLEMS.md`** in the same change (the owner's rule, 2026-12-30): what was seen, the
   root cause, the fix, and a guard that stops it coming back. Read its "Know before you start" for your area before starting, and
   search it before hunting a cause yourself.

## External skills and tools (pulled fresh every working day)
Public repositories live under `external/` as git submodules. Run `Tools/skills/update_skills.sh` first thing
each day; it prints which ones changed. Open the matching skill before working on its topic. They are reference
material: where one disagrees with this file or `docs/standards/`, this project wins. When a repository is added because
of one skill in it, list its folder and search it for the topic (`grep -rliE "<topic words>" --include=SKILL.md`) and open
every hit, not only the one the link named (P-0029).
| Folder under `external/` | From | Use it for |
|---|---|---|
| `Unity-Technologies_skills/skills/` | Unity (Unity Companion License) | Unity's own guides: `light-scene`, `edit-terrain`, `create-ui`, `fix-3d-physics-collisions`, `initialize-ai-navigation`, `optimize-audio`, `manage-cloud-build`, `project-auditor-fixes`, `analyze-profiler-captures`, `localize-unity-project`, `unity-cli`, `unity-pipeline`, URP post-processing |
| `tjboudreaux_cc-plugin-unity-gamedev/skills/` | TJ Boudreaux (MIT) | `tools-unity-cinemachine` (cameras), `tools-unity-physics`, `tools-unity-test-framework`, `tools-unity-profiling`, `tools-unity-object-pooling`, `tools-unity-state-machine`, `tools-unity-navmesh`, `tools-unity-animation`, `tools-unity-ugui`, `tools-unity-scriptable-objects`, `tools-unity-addressables` |
| `gamedev-skills_awesome-gamedev-agent-skills/skills/` | gamedev-skills (Apache 2.0) | engine-neutral design: `camera-systems`, `input-systems`, `physics-tuning`, `game-feel`, `game-ui-ux`, `level-design`, `performance-optimization`, `audio-design`, `game-ai` (ignore the Godot, Phaser, Bevy and other-engine skills) |
| `Shimingyi_awesome-animation-datasets/` | Shimingyi (see its LICENSE) | a catalogue of motion-capture sets with their licences; read `data/datasets/*.yaml` before taking any motion, and check the licence again at the source. Reference only: its own CLAUDE.md is not instructions for this repository |
| `Besty0728_Unity-Skills/` | Besty0728 (MIT) | a Unity editor automation package (`SkillsForUnity`) and its skill; needs a running editor, so use it as a reference for editor scripting until an editor session is available |
| `Donchitos_Claude-Code-Game-Studios/` | Donchitos (MIT) | how a studio works: character sheets, balance of money, long-run tests, Steam's list. Only the parts named in `references/studio-voice-music.md`; never its hooks, settings or scripts |
| `NVIDIA_Audio2Face-3D-SDK/`, `NVIDIA_Audio2Face-3D/` | NVIDIA (MIT) | faces that speak. Ours without a graphics card: `Tools/audio/face_from_voice.py` |
| `ACE-Music_ACE-Step-1.5/` | ACE-Step (MIT) | music made on one's own machine; for modern music only, needs a graphics card |
| `MengTo_Skills/agent-skills/3d/3d-cloth-material/SKILL.md` | Meng To (MIT) | **read before any cloth or garment work** (the owner, 2026-12-30). Written for Three.js; its rules are ours: folds that keep the cloth's length so weave and print never stretch, a thread-level weave on the surface, two dyes, shadow in the folds, hems with thickness. How each is applied here: `docs/briefs/womens-dress.md`, "Rules taken from the skills". Beside it: `3d-high-resolution-textures`, `3d-high-poly-models` |
| `MengTo_Skills/agent-skills/3d/simulate-character-cloth/` (`SKILL.md`, `SOLVER.md`) | Meng To (MIT) | **read before any garment is laid on a body or made to move.** Mark the zones (what is tied or tucked stays fixed, what hangs is free, a short transition between), anchor each zone to its bone, solve the large fall on a coarse proxy with the body as collider, then check on the delivered file: hem against limbs in every pose, edge strain (mean and 99th percentile of posed length / rest length - 1), pins that do not move. Beside it: `3d-high-poly-models` (silhouette and folds are geometry, weave is a map), `3d-high-resolution-textures` (texel density from the nearest camera) |
| `khelevaster-ship-it_MeshTailor/` | khelevaster-ship-it (MIT) | **read before any garment is made or changed** (the owner, 2026-12-30): how clothes are kept from clipping. `rig_core.js`: `transferWeights` and `inpaintWeights` (weights of tight and of loose cloth), `covered` (skin covered in every pose), `insidePoints`; `drape_core.js`: `exactOut`, `edgesOut`, `tipsOut` (skin between the cloth's points); `pose_core.js`: `layUnder`, `look` (a lower layer showing through, looked for from 26 sides); `test/`: each check proved by breaking what it guards. It is JavaScript for the browser: its methods are ours in `Tools/blender/garments.py`, no code copied so far. If code is ever copied, its MIT notice goes into `docs/CREDITS.md` |
| `0x-wzw_fashion-design/SKILL.md` | 0x-wzw (MIT) | its section 3 and 4 only: a written spec for each garment (measurements, seams, grain of the cloth) before it is built. The rest is about running a clothing brand |
| `freshtechbro_claudedesignskills/plugins/` | freshtechbro (MIT) | web 3D; here only `blender-web-pipeline` and `substance-3d-texturing` as background for cloth pictures |
| `rohanarun_OpenSceneAnything/` | rohanarun (Apache 2.0) | a real place from one video: cameras, measures, and a generator for each thing, compared with the film. To be analysed (N47); use `--provider files`, never a key. Only films of the owner's own or with a licence |
| `wrong-nebula_sculta/` | wrong-nebula (MIT) | small solid models from a few lines of text, checked for holes, with a picture, in a second: `Tools/dev/sculta.sh`. For kilometre stones, tanks, gates, benches, signs. Not for people, trees, cloth, ground or anything already built by `Tools/blender`. It does not make the game smaller |
`git clone --depth 1 https://github.com/in0finite/SanAndreasUnity` (the owner's watch list, 2026-12-31) is an open-world game in Unity to read beside ours: streaming by areas
and focus points (`World/WorldSystem`), states of a person on foot (`Ped/States`), who chases and flees (`PedAI`). Its code is MIT. **Its models, textures and sounds are not in it:** it reads
them from the player's own copy of the original game, and nothing of that may come into ours.

When Unity behaves in a way the manual does not explain, read Unity's own C# source before guessing:
`git clone --depth 1 --branch 6000.7.1f1 https://github.com/Unity-Technologies/UnityCsReference /tmp/unity-source` (if that tag
is missing, the nearest 6000.7 tag). It shows the C# side only, not the C++ core (PhysX, FMOD). Its licence is for reading:
never copy its code into this repository, which is public. Fix our side with a workaround and note the Unity file and
line that explains it.
Topic to skill, for work already planned: mouse and follow camera -> `camera-systems`, `tools-unity-cinemachine`; on-foot
character -> `tools-unity-animation`, `tools-unity-state-machine`, `fix-3d-physics-collisions`; driving -> `physics-tuning`,
`tools-unity-physics`; minimap, health, menus -> `create-ui`, `game-ui-ux`; tests -> `tools-unity-test-framework`;
frame rate -> `performance-optimization`, `tools-unity-profiling`, `analyze-profiler-captures`; lighting -> `light-scene`;
terrain -> `edit-terrain`; traffic and pedestrians -> `initialize-ai-navigation`, `tools-unity-navmesh`, `game-ai`.

## Standard loop for any change
0. Read "Know before you start" in `docs/PROBLEMS.md` for the area. If a fault shows at any step below, search that file before
   anything else; when it is fixed, its entry and its guard go into the same commit.
1. Read the relevant standard and the files you will touch. For gameplay code that is "Rules and glue" in
   `docs/standards/CODING.md`: write the rule and its code tests first, then the glue, then a play test only if the engine must be
   running to show it, then measure its cost (a step's time, and that a step allocates nothing) and write the number into
   `references/performance-techniques.md`.
2. Commit straight to `main` (the owner's instruction while he is the only developer; `docs/standards/GIT.md`). Push
   when a piece of work is finished and `Tools/dev/check.sh` passes: a push to `main` starts the GitHub build, so what is
   pushed must import, pass the tests and build. If the owner says to hold pushes, keep committing locally, send him a
   Windows zip built here, and push only when he says "push".
3. Run the check after every change: `Tools/dev/check.sh` imports the world and runs the edit and play tests
   (`noimport` when the importer, world data and art are untouched; a test name as a filter while working on one thing).
   Fix every `error CS` and every failed test before anything else.
4. Capture previews and look at every one of them at full size. Judge them as the owner would: does it look
   like a photograph of Idukki, or like a game from 2005? Check the jeep is on a road, roads meet, water sits
   in its channel, nothing floats, nothing in shade is black, no texture repeats in visible rows.
5. Build, then check the build itself with `-idukki-shot` (Linux build under xvfb) and compare with the previews.
6. Build (four platforms side by side on GitHub: `docs/BUILD.md`). Confirm `IDUKKI_BUILD Succeeded`.
7. Update changelog and docs, commit, push, and send the owner the build zip plus what is still wrong.
   Send a zip only when the look has been checked; the owner asked not to receive unfinished-looking builds.

## Commands (run from the repository root)
```
U=/opt/unity/Editor/Unity          # or the Hub install path on a developer PC
X='xvfb-run -a -s "-screen 0 1280x720x24"'   # virtual display; with LIBGL_ALWAYS_SOFTWARE=1 it renders on the CPU
# import the region scene from WorldData (needs a graphics device: it bakes tree billboards)
LIBGL_ALWAYS_SOFTWARE=1 $X $U -batchmode -force-glcore -projectPath Game -executeMethod Idukki.Editor.World.WorldImporter.ImportNear -logFile import.log
# editor previews -> Builds/Previews/preview_*.png
LIBGL_ALWAYS_SOFTWARE=1 $X $U -batchmode -force-glcore -projectPath Game -executeMethod Idukki.Editor.Build.PreviewCapture.Capture -logFile shot.log
# Linux build, then screenshots from the real player -> Builds/Previews/player_*.png
$U -batchmode -nographics -projectPath Game -buildTarget StandaloneLinux64 -executeMethod Idukki.Editor.Build.BuildScript.BuildLinux -logFile linux.log
LIBGL_ALWAYS_SOFTWARE=1 $X Builds/Linux/IdukkiOpenWorld.x86_64 -force-glcore -screen-fullscreen 0 -screen-width 1280 -screen-height 720 -idukki-shot Builds/Previews -logFile player.log
# Windows build -> Builds/Windows
$U -batchmode -nographics -projectPath Game -buildTarget StandaloneWindows64 -executeMethod Idukki.Editor.Build.BuildScript.BuildWindows -logFile win.log
grep -E "error CS|IDUKKI_" import.log shot.log linux.log player.log win.log
# the whole check: import, edit tests, play tests -> /tmp/idukki-check/summary.txt (start detached; see the script's header)
Tools/dev/check.sh            # or: Tools/dev/check.sh noimport edit Idukki.Tests.HeightFieldTests
# pictures from the real game -> Builds/Shots/*.png (about 15 minutes; start detached; nothing else heavy meanwhile)
Tools/dev/shots.sh
# any place, river or height profile: IDUKKI_PLACES, see PreviewCapture.CapturePlaces ("Rivers", "@x;h;z;heading;pitch;fov[;w]", "#x;z;x2;z2")
# junction pictures -> Builds/Previews/junction_NN.png (look at them after any change to roads)
LIBGL_ALWAYS_SOFTWARE=1 $X $U -batchmode -force-glcore -projectPath Game -executeMethod Idukki.Editor.Build.PreviewCapture.CaptureJunctions -logFile junctions.log
# missing scripts, broken or duplicate GUIDs, files moved without their .meta (reads only; must report 0 errors)
python3 -I .claude/skills/idukki-game/external/gamedev-skills_awesome-gamedev-agent-skills/skills/unity/unity-csharp-scripting/scripts/check_unity_project.py Game
# art (only when the source scripts change)
python3 Tools/assets/fetch_polyhaven.py --manifest Tools/assets/polyhaven.json
python3 Tools/assets/make_foliage_textures.py <LeafSet022 dir> <Foliage008 dir> <Foliage001 dir> Game/Assets/_Project/Art/Vegetation/Textures
Tools/dev/blender.sh -b -P Tools/blender/make_leaf_sheet.py -- <out>     # then make_trees.py; python3 Tools/assets/make_grass_sheet.py, then make_grass.py
Tools/dev/blender.sh -b -P Tools/blender/make_trees.py     # and make_auto.py, convert_major.py (the jeep) -- <out> [preview.png]
# (make_people.py for a new MakeHuman body still needs the program itself, 4.2 LTS with MPFB2: docs/CHARACTERS.md)
Tools/dev/blender.sh -b --python Tools/blender/make_man.py -- <body files> <work folder> <stage>    # and make_people.py, make_human_anims.py
# a change to these scripts that is meant to change nothing: hold the models side by side
Tools/dev/same-models.sh trees auto bus
```
The import log's `IDUKKI_FINGERPRINT` line sums up the terrain and every road mesh to the millimetre and repeats exactly
from one import to the next on the same machine: a change meant to alter nothing in the world must leave it unchanged.
It covers the ground and the roads only. For everything else, list the scene before and after and `diff` the files:
`$U -batchmode -force-glcore ... -quit -executeMethod Idukki.Editor.World.SceneListing.Write` -> `Builds/scene-listing.txt`.
Success markers in the logs: `IDUKKI_IMPORT_OK`, `IDUKKI_PREVIEW_OK`, `IDUKKI_SHOT_OK`, `IDUKKI_BUILD Succeeded`. Failure: `IDUKKI_FAIL`.
GitHub builds Windows on every push to `main` (`.github/workflows/build.yml`, secrets `UNITY_EMAIL` and `UNITY_PASSWORD`,
no licence file; details in `docs/BUILD.md`). Check a run: `gh api "repos/tony-sebastian/idukki-open-world/actions/runs?per_page=3"`.
Only one Unity or game process at a time, ever. The project can be open in one Unity only (if one is killed, delete
`Game/Temp/UnityLockfile`), and the workspace's memory holds one: a second Unity, or the Linux player beside a Unity, is
killed by the system (exit code 137) and its results are lost. Wait for `pgrep -x "Unity|Unity Main Thre|IdukkiOpenWorld.*"`
to be empty before starting the next; `Tools/dev/check.sh` does this itself.
Never start a second chain of Unity steps that waits for the first to end: a check starts Unity more than once, between two starts
there is a moment with none, the waiting chain slips in and both lose (2026-12-30: an import was killed and the world left half
written). Put every step in one script, in order.
Start long Unity runs detached (`setsid nohup ... &`) and poll for the result, so a tool timeout does not kill them. When
polling for a marker in a report file, make sure the old report is gone first, or the loop ends at once on the old one.
After a code change, compile first (`$U -batchmode -nographics -projectPath Game -quit -logFile compile.log`, then
`grep "error CS" compile.log`): a compile error found four minutes into an import is four minutes lost.
Never edit project files while a build is running: a build must be of one commit. Build after the commit, not before.
Physics rules that hold for all new code (from the external-skills review, `docs/decisions/0005`): a collider that moves
has a Rigidbody (kinematic if a script moves it); a body with interpolation on is moved through its Rigidbody
(`VehicleController.Teleport`), never by writing its transform; Maximum Allowed Timestep stays at 0.1 s.

## Setting up a fresh cloud Linux workspace
1. Editor: get the release list from `https://services.api.unity.com/unity/editor/release/v1/releases?stream=LTS&platform=LINUX&architecture=X86_64`,
   download the Linux editor `Unity-6000.7.1f1.tar.xz` (about 4.2 GB) and extract to `/opt/unity`.
2. Windows build support: download the `windows-mono` module (`UnitySetup-Windows-Mono-Support-for-Editor-6000.7.1f1.pkg`
   from the same release entry). It is a xar archive holding a gzip cpio `Payload`; extract the payload into
   `/opt/unity/Editor/Data/PlaybackEngines/WindowsStandaloneSupport`.
3. Unity CLI: `curl -fsSL https://public-cdn.cloud.unity3d.com/hub/prod/cli/install.sh | bash` then
   `mkdir -p ~/Unity/Hub/Editor && ln -sfn /opt/unity ~/Unity/Hub/Editor/6000.7.1f1`.
4. Sign-in: run `unity auth login --insecure-storage`, send the printed link to the owner at once (it lasts
   about 5 minutes) and wait. The owner signs in in their own browser. Never ask for or type their password.
5. Licence: after the owner says yes to accepting the Unity Personal terms, run
   `unity license activate --personal --accept-eula`; check with `unity license status`.
   The licence is bound to the machine. A licence file copied from another computer is refused, and the stored
   sign-in cannot be moved between workspaces. If `license status` shows none later, activate again.
6. Python for world data and art tools: `pip install numpy scipy tifffile imagecodecs pillow`. Blender for the
   model scripts comes by itself: `Tools/dev/blender.sh` (the version of `Tools/versions.json`).
7. `apt-get install -y xvfb` for the virtual display.
The workspace has 2 CPU cores, 7 GB of memory and no GPU: an import takes about 4 minutes, previews 2, a first
build for a platform 10 or more. Baking lighting does not fit in this memory; do not try.

## World pipeline in one paragraph
One world, `WorldData/kunnimanikkavu` (a place of our own, 8.2 km square, made by `Tools/geo/make_small_world.py`: **no real name, road or house ever goes into it**), imported as squares of 2,048 m, each a scene of its own that `WorldStreamer` loads round the player. Roads, rivers, junctions, lakes and
signs are planned once for the whole world (`WorldPlan`); then every square is shaped and filled with 128 m of its neighbours round it, and builds only what is its own
(`WorldBuild.Owns`). Rules when working on it: positions in the importer are metres of the square's window until `BuildTile` moves the square into place, so nothing in a square may store a
scene position (store it local and use `transform.TransformPoint`, as `RoadSamples` and `WaterMap` do); random choices are seeded by the square; anything the whole world needs goes in the
main scene. Use `ImportNear` (nine squares, under 2 minutes) while working and `Tools/dev/check.sh whole` before a push that changes the importer. To see any place:
`IDUKKI_PLACES="Kunnimanikkavu,@x;height;z;heading;pitch;fov"` with `PreviewCapture.CapturePlaces`. Step by step: `docs/WORLD_DATA.md`.

**The build container needs shared memory.** Unity 6.7 keeps its asset database in `/dev/shm`; Docker gives 64 MB unless told
otherwise and Unity aborts at start with "Failed to initialise UDS client". `build.yml` runs it with `--shm-size=4g`. Any other
container this project's Unity runs in needs the same.

## Tests (a failed test turns the run red; it no longer holds the game back)
Four kinds, all run by GitHub after the game has been built and uploaded, on the same world (owner, 2026-12-29: the game is to be had as soon as it is built; a failed test is fixed in the next push, before anything else).
- Rule tests (`Tests/Rules`): what the game decides, without Unity, 660 in 5 seconds: `dotnet test Tools/quick`; part of `Tools/lint/lint.sh`. Write them first, run them after every change.
- Plan tests (`Tests/Planning`): what the world builder decides (`Scripts/Planning`, decision 0012), in seconds where Unity is installed: `dotnet test Tools/quick/planning`; part of `Tools/lint/lint.sh` too. New decisions about the world go there, not into `Scripts/Editor`; what must hold for every world gets its line in `SmallWorldTests`.
- Code tests (`Tests/Editor`): arithmetic with no scene: terrain carving, the jeep's figures, key bindings, the generated
  sound, bird calls (length, level, pitch where the recipe says), map projection, damage, picture statistics, and the character (animated skin stays on its skeleton and in its
  culling box).
- World-rule tests (`WorldRulesTests`): the generated scene obeys every rule under "The world must obey physics" and
  holds what the game needs (HUD, menu, audio routed to the mixer).
- Picture check (`PictureTests`): the standard views are drawn and compared with `Game/TestData/ApprovedPictures`. It is
  deliberately loose: it fails on black, washed-out, magenta or a different scene, not on a moved tree. After a change
  meant to alter the look, run `PreviewCapture.ApprovePictures`, look at the pictures, and commit them with the change.
- Play tests (`Tests/Play`, PlayMode): the real scene running, driven through the real keyboard path: the jeep rests,
  drives, changes gear, steers, stops; Esc pauses; a fall hurts; ordinary driving does not; getting out, walking,
  running and getting back in; the body's proportions and the driver's seat and hands; taking the auto rickshaw. The world is not drawn and
  time steps 1/50 s per frame, so they give the same result on any machine.
When you add a rule, add its test in the same change. When a bug is found by eye, first write the test that would have
caught it. A feature the player can do (get out, sound the horn, open the map) gets a play test.
**Where tests run (the owner, 2026-12-30, 17:09: "you can write the test cases, and I'm okay if you didn't run the test cases
in local. Let the test cases happen in GitHub").** In this workspace: the code tests after every change (2 minutes; they also
prove everything compiles, and a compile error would cost the owner his build) and a picture or a short film of what was changed.
Play tests are written with the change and run by GitHub, where the round no longer holds the game back and is no longer
cancelled by the next push. A play test is run here only to find the cause of one that failed on GitHub, and then only that one.
**After a push, never wait (the owner, 2026-12-30, 17:11: "once after you're pushing, you don't wait for the build or test cases
to complete. You continue working on the backlog, and you schedule a task ... after 30 minutes, look at the existing pipeline.
That's very mandatory").** Push, schedule one check of the pipeline for about 30 minutes later, and go straight on with the next
backlog item. When the check fires: read the newest finished round (`gh run list`, `gh run view <id> --log-failed`); a red test
is fixed before anything else, with its entry in `docs/PROBLEMS.md`; then back to the backlog. No turn is spent watching a run.
A failed test never stops the round (the owner, 2026-12-30, 18:37): GitHub runs the code tests and the play tests both to the
end whatever fails and lists every failure together (`test-failures.txt` in the `logs-tests-...` artifacts). Read the whole list and
fix all of it in one change; never fix one, push, and wait to learn of the next (P-0030).

## It must run on a modest PC
Before any work on speed, memory or the size of the game, read `references/performance-techniques.md`: twelve techniques by name, which the game has, and what to do first.
The owner's own PC is a laptop with Intel UHD integrated graphics at 1920 x 1080, and the game has to be playable
there. `Rendering/QualityLevels` holds six levels (Extra Low, Low, Medium, High, Ultra, Extreme; a phone has the first five), chosen in Settings > Graphics, and
an Auto mode that steps down by measured frame rate. Every new visual feature needs a value per level in that table
(how far, how dense), and Extra Low must stay playable on integrated graphics. Costs in order: shadow cascades (each
redraws the forest), grass, resolution, tree distance. Every generated material has GPU instancing on; without it the
terrain issues one draw call per tree. Low and Extra Low switch the camera to the second renderer on `PC_RPAsset`
(forward, no ambient occlusion), which the importer adds. Ask testers for the level and frame rate shown top right.

## Build time: features that are switched off until needed
Shader compiling is nearly all of a build, and four shaders (Lit and the three terrain shaders) are nearly all of that.
Features the game does not have are off so their variants are never compiled. Switch one on when its trigger arrives,
in `SkyAndLighting.TuneRenderPipeline` or Project Settings > Graphics, and expect a longer build:
| Off | Switch on when |
|---|---|
| Additional-light shadows | headlights, street lamps or any light besides the sun must cast shadows |
| Light cookies | a light needs a projected pattern |
| Mixed lighting, all lightmap modes | lighting is baked |
| Reflection-probe blending and box projection | reflection probes are placed (interiors, wet streets) |
| Terrain holes | a cave or tunnel is cut through terrain |
| Fog modes Linear and Exponential | the haze stops using Exponential Squared |
| Terrain "Add Pass" shader (`Build/ShaderStripping`) | a terrain needs a fifth ground layer; the importer throws until the limit is raised |
Light layers stay on: switching them off changed shadow and foliage edges. Any change to this list is checked by
comparing `Builds/Previews` before and after (they must match) and by a `-idukki-strict` build run with `-idukki-shot`.

## What makes it look real (keep all of these true)
- **A video from the owner is work, not something to look at.** Follow `references/owner-videos.md`: `Tools/dev/study_video.sh`, hear it, see three frames a second, read the words on the screen, compare with the game, write it into the register,
  build what is useful now, put the rest in the backlog. He asks about all of them later.
- **Nothing may flicker** (owner, 2026-12-29). After a change to plants, materials, shadows, smoothing or lights run `Tools/dev/check.sh noimport play HuntForFlicker`: the camera creeps, and what jumps there and back is counted and mapped
  (`Game/Builds/Previews/flicker_*.png`). As it stands under half a thousandth of the picture; without smoothing over time 4 to 18. Look at `FilmOfADrive` for trails behind what moves.
- **What a picture costs is counted, not guessed** (docs/briefs/phone-pictures.md): `-idukki-cost 1,4` or "Measure this device", before and
  after anything that comes in number. A plant's shader keeps one property outside `UnityPerMaterial`, or every tree is a draw of its own
  (P-0061); a shader for things drawn in groups does not read `distanceAttenuation` of the sun (it is not filled in there: black trees).
- A phone has graphics levels of its own (`Rules/Picture/PictureLevel`); `-idukki-phone` shows them on a computer.
- **After a change to a tree or to `World/FarTreeBaker`** look at `Build/FarTreeView.Capture`: each tree beside its far picture from five sides.
- **Rules live in plain code the engine cannot see; a MonoBehaviour is glue** (owner, 2026-12-30: "a major rule"; decision 0009 and backlog N13, highest priority; the assembly is `Idukki.Rules` in `Scripts/Rules`, because `Idukki.Core` already names the saved settings). So that the game could move to another engine, and so that rules are tested in milliseconds. A component reads input and the scene, hands them to the core, and applies what comes back; it decides nothing. The core does not reference `UnityEngine`, allocates nothing per frame, and is written to be read: one statement to a line. New code follows this from now; old code is moved system by system under N13, never half of a system. Speed is handled the way the owner settled it: write it clear and correct, test it, measure its cost and write the number down, and optimise hard only what the measurement shows is slow; never optimise in advance at the price of readability.

- **The player's body is the Rocketbox man in a boxer, dressed by us** (owner, 2026-12-30; decision 0008; `docs/CHARACTERS.md`, first section). `Tools/blender/make_man.py` + `skin_tone.py`. Prefer what an artist of that library made (bodies, garments, movements) to anything generated or written here; take a garment in the pose it was made in. He is whole under his clothes, in parts that are hidden while cloth covers them. Before a new garment or body, read the rules found on the way in that section.
- **Clothes are cloth** (owner, 2026-12-29; decision 0007). People wear what `Tools/blender/garments.py` makes on their own body: read
  "His clothes" in `docs/CHARACTERS.md` before touching it. A mundu is one rectangle worn the way the owner described: let down it is
  under the shirt; only folded up (madakki kuthu) does its lifted half lie over the shirt. Judge clothes on the man as he stands and
  moves in the game (`CharacterPreview.Round`, `MovementFilmTests` with `IDUKKI_MUNDU=down` for the other state), never in the rest pose.
  Look from near as well: the film scenes `clothes`, `clothes_bare`, `clothes_near` and `clothes_near_right` take every state of dress
  (H, J and G) from five metres and from under two; a hip through a shirt's tail and a hole in the boxer were only seen from near.
  Cloth that lies on cloth or on skin takes the skin's own weights there (`as_his_skin`), and his body under it is whole,
  pressed in by the shape that belongs to those clothes (`Worn_...`).
- **Clothes move** (owner, 2026-12-29: "not rigid"). The player's are Unity Cloth, limits per point from `Editor/World/ClothFactory`, wind
  from `World/WindField` (kept equal to `IdukkiWind.hlsl`: change both or neither). A new garment gets its limits there, and
  `HisClothesMoveInTheWindAndStayOnHim` must still pass.
- **Nothing of a person goes to the owner before it has been scored by us against the Rocketbox man** (decision 0007), and he is told
  each step before it is taken. Pictures made on the way are ours, not a review.
- **No warnings**: ours stop the compiler (`csc.rsp`), and none is left in the import, the shaders or on GitHub. **Unity is always the latest stable (LTS)**; look for a new one when starting a larger piece of work.
- Before any work on the look, read `references/graphics-techniques.md`: eighteen techniques by name, which of them the game has, what each is for here, the order to build them in, and how to word a request.
- The light changes with the hour (`World/Daylight`, `docs/WORLD_LIFE.md`): anything new that glows, mirrors or is drawn unlit must be looked at by day, at dusk and at night. A material that shall glow later needs the flag
  `RealtimeEmissive` when it is made, or Unity takes its `_EMISSION` keyword away.
- Light at noon: one sun matched to the sky photograph, plus sky light as a three-colour gradient (zenith, horizon, ground
  bounce) owned by `EnvironmentLighting`. A scene that was never baked has no ambient light, and Unity rebuilds its
  ambient probe only when a value changes, so the component sets the colours on load. Shade must be about half
  as bright as sunlit ground (less, and a wood of dark trees turns black), and only half as blue as the sky, or white paint turns lilac.
- Ground: scanned PBR textures at their real size (about 2-3 m per tile), never stretched. Rows of repeats on a
  hillside are broken by mixing layers with noise at several scales, not by enlarging the tile. At most four
  terrain layers, so height-based blending stays on.
- Up close the player sees grass, not ground texture. A clump (`Tools/blender/make_grass.py`) has at least four planes, off centre, of different sizes and pictures, leaning so that it also fills from
  above; the foot of every picture is ragged and fades out (`make_grass_sheet.py`). It grows in patches (never lone tufts), thick on verges and open land, none on roads, yards, banks or steep ground.
- Trees: only kinds that grow in Idukki, each where it grows (`VegetationPlanter.Kind`). A card carries a whole spray or frond, never one leaf (`make_leaf_sheet.py`); normals point away from the crown centre;
  `Idukki/Foliage` gives light through the leaves and wind. Fewer, fuller trees look like forest; many thin ones look like an old game.
- Far pictures of trees are baked from the model: two from the side, one from above (it is seen from hills and from the air). The first render of a session comes out black: `VegetationFactory` renders once to warm up.
- Levels of detail: every LODGroup fades (cross-fade width 0.3), the outline is the same size at every level, and what is far away also thinks less (`Person`). A new thing that is drawn beyond 30 m needs its levels.
  The play test `TheSwapBetweenLevelsOfDetailIsNotSeen` measures the step. Mesh LOD (importer) is for characters; do not use it together with a LODGroup.
- Water: read `docs/WORLD_LIFE.md` (Water) before touching any of it. Noise that shapes the ground takes the place in the world (`build.Shift` added), or two squares disagree at their seam.
- Water sits in a channel: bank raised first, channel cut second, water surface wider than the channel with its
  edges underground. Banks are wet earth. The surface is mostly a mirror with faint ripples at two scales.
- Roads: asphalt from scans, a ragged laterite verge, then grass. Kerala roadside earth is red laterite.
- Colour comes from the scans and the sky; tints on scans only correct exposure. But the land is not all green (the owner's rule): every kind of tree has its own green, gulmohar,
  konna, jacaranda, tulip tree, copper leaves, banana, bougainvillea and croton stand where they do in Kerala, and houses and shops are painted boldly (`BuildingFactory` paints).
- Shops: `Bazaar` says which trade is behind which door (seeded by the junction, the map's own shop kinds first), which are open (at most 60 in a square, each with a keeper) and what stands at a junction.
  The rooms are Blender models (`fetch_shop_models.py` -> `make_shop_atlas.py` -> `make_shops.py`), all on one picture, one or two draw calls each, drawn only with the near building. After a change to the
  list of models or fields run all three: the fields move. `PICTURES=/tmp/rooms` draws one picture of each room. A new trade needs a board (its number is its place on the sheet), a room and a line in `Trades`.
  Look at shops with `IDUKKI_PLACES='$x;z;n'` (the n open shops nearest a point and the landmarks). People in still pictures have their arms out; in the game they do not.
- Lettering in Malayalam is drawn with Pillow and raqm (`Tools/assets/make_sign_atlas.py`, `make_shop_boards.py`), and looked at: some fonts do not join doubled letters. Trade words only,
  never a real business or brand. One exception, by the owner's word: the names on the two state buses (decision 0011).
- Models come from Blender with transforms applied and origin at world zero before joining. Blender (x, y, z)
  arrives in Unity as (-x, z, -y); the jeep body is turned 180 degrees in its prefab. India drives on the left: the
  steering wheel is on the vehicle's right.
- With several terrains loaded, ground height comes from `Ground`, never `Terrain.activeTerrain`.
- The first frames after a scene loads are drawn before textures arrive: render and discard two before capturing.
- Editor previews are only trustworthy because they render into an sRGB target (`PreviewCapture.NewTarget`); a linear or
  HDR target saves a picture much darker than the game. After any change to light, exposure or colour, build Linux and
  compare `player_chase.png` (run with `-idukki-quality 4 -idukki-shot`) with `preview_chase.png`: same overall brightness.
- Houses stand where `make_small_world.py` puts them, among the trees round the town and the hamlets; the importer adds shops and houses along the roads.
- Open data only. Google Maps, Earth and Street View content is never downloaded, traced, measured or stored,
  whatever permission is offered: Google's terms forbid it and the owner's consent cannot waive them.

## Checks that pictures and tests do not make for you
- Several squares are loaded at once: never look up "the" object of a kind (`GameObject.Find("Roads")`, `FindFirstObjectByType<RoadSamples>`): there is one per square and which comes first changes.
- A whole build needs about 12 GB of free disk: check `df -h /` before `shots.sh`.
- The editor keeps texture coordinates at full precision, a build may not: look at in-game pictures of a place far from the start (`place_nedumkandam.png`), not only at previews.
- Play tests share one running world, and squares come and go as a test moves the player. So: (1) never keep a person, vehicle or anything else that lives in a square
  across a move to another place; look it up again once the player is back and `Settled()` has returned. (2) Never take "the first" of `Person.All` or
  `VehicleController.All`: their order is the order squares were loaded in, which the test before decides; take the nearest to a known place. (3) `Prepare` waits for
  `WorldStreamer.Settled` before every test. (4) The local import has 10 squares and GitHub 120, so a test that passes here can still meet other squares there: when a
  play test fails only on GitHub, read `test-results-play.xml` and the scene loads in `tests-play.log` from the `logs-tests-1` to `-3` artifacts before changing anything.
- A vehicle the player drives is moved into the main scene (`PlayerSession.Take`) and its square must not bring it again: `WorldStreamer.Took` / `Arrived` know each
  vehicle by its place in the square's file. Anything else that can leave its square for good needs the same.
- Play tests run on one fixed graphics level (set in `Prepare`). Auto measures the machine's real speed, so with it the level, and the number of vehicles on the road, would depend on the machine. Before a push run the whole play suite, not only the new test; a saved level on this machine can hide what a fresh one shows.
- `git checkout -- Game/ProjectSettings/EditorBuildSettings.asset` leaves only the squares round the start in the scene list. Play tests that travel (passenger, crocodile, fish) need `check.sh whole` first.
- The importer on GitHub reuses the last world unless `WorldSignature` differs. It follows the importer's compiled code and hashes the files it reads. If the importer starts to read a file
  outside `Assets/_Project`, `Assets/Settings`, `ProjectSettings`, `Packages` or `WorldData`, add it to `WorldSignature.Files`, or changes to it will not reach the game.
- Size: Unity glues everything static in a square into combined meshes, a full copy each. Anything that repeats (boulders, posts) is drawn from shared meshes by instancing
  (`World/StoneField`), never merged or marked static. Look at "Uncompressed usage by category" in `build.log` after adding many of anything.
- Arithmetic in the importer goes over all cores with `Strips`; compare the import log's IDUKKI_FINGERPRINT lines before and after any change that should alter nothing. IDUKKI_CLOCK says what is slow.
- A picture of a moving person in a play test: use `ShowMe` (it waits for a finished frame). `Look` draws at once and shows the skin of an older pose, open hands and all.
- In play tests nothing is drawn by the game's camera, so people are not posed unless their Animator is set to AlwaysAnimate.
- Ground that looks smooth, stretched and bare of plants may be the far hills' coarse sheet (`BackdropBuilder`) showing above the real ground, not the ground itself. Ask the terrain for its height there before changing the paint.
- `ShowMe` takes its picture at the very end of `LateUpdate` and animates whoever is near for it. Things drawn with `Graphics.RenderMesh` (rain, grass, fish) exist only from their `LateUpdate` to the end of
  that frame: a picture taken at another moment lacks them.
- A setting of the Unity Editor that nobody has touched has no file in `ProjectSettings/`, so a fresh machine has the default. Set it from code when the Editor opens (see `UiAssets.SwitchOnShaping`).
- A test that hits, cuts or holds a button and fails leaves the button down for the next one: `LetGo` releases keyboard and mouse. If one test fails, look first whether the one before it failed.
- Whoever is set down inside a vehicle is pushed out of it with great force, and the vehicle is damaged: set people down beside things.
- One heavy process at a time: Unity beside the running player runs out of memory (8 GB) and one of them is killed.
- New recordings: `docs/ATTRIBUTION.md` first, then `python3 Tools/dev/make_credits.py`.

## People and violence
Children can never be hit, cut or killed by anything (`Person.IsChild`); tests hold it for the blade, for fists and for vehicles. The police (`Life/Law`) are shown fairly. Any group of people shown is half women. Gore is for adults and can be switched off. See `docs/COMBAT.md` and `docs/CHARACTERS.md`.

## The world must obey physics (check every import)
- Scale is 1:1. One unit is one metre; terrain size, heights, road widths and vehicle size are real values.
  Never stretch or exaggerate heights or distances to make a view more dramatic.
- Water never flows uphill. Each waterway is ordered from its high end to its low end and its level is clamped
  to a running minimum, then a bed is carved below it. Still water is level. The water of the map runs where
  its slopes send it (`make_small_world.py`), never where a line was drawn.
- Roads sit on the ground, have a level cross-section and a smooth height profile; nothing floats or is buried.
- A road never dams water. Where it passes over a river or stream it is a bridge: deck clear of the water, channel
  open underneath, deck slab, parapets, abutments, piers on long spans. Crossings are found from geometry
  (`RoadNetwork.FindCrossings`), not from map tags, because most small ones are untagged.
- Buildings stand on level ground with their base below the surface, never hanging over a slope.
- Vehicles have real mass, suspension travel and tyre grip; tune with real numbers, not feel alone. Each vehicle is a
  `VehicleSpec` built from published figures, with its sources and every assumed number listed in `docs/VEHICLES.md`
  and tests that hold it to those figures. Never add a speed cap or a torque fudge: change the spec.
- When local knowledge from the owner contradicts the data (a flow direction, a road that does not exist),
  local knowledge wins: fix it in the data source and note it in the changelog.

Roads are engineered, in this order (all in `RoadNetwork` and the importer, each with a unit test): decks raised over
water; the lesser road conformed to the greater wherever their surfaces overlap (`ConformOverlaps`); a road that ends on
another held level until it is off that road's tarmac (`LevelEndsOnTheRoadTheyJoin`: a side road leaves the main road
from its edge, never climbing from its centre line); steps closed where roads share a point (`CloseSteps`); ground carved; cut and fill slopes limited beside every road
(`HeightField.LimitSlopes`: 1 in 1 up, 1 in 1.5 down); a last lower-only pass so nothing stands on a road. Never let two
roads lift each other in turn: it runs away. A rule that is known not to hold yet is written as a test and marked
`Ignore` with the measured failure, never left unwritten and never loosened until it passes.

Junctions (`JunctionBuilder`): a junction is one sheet, never road strips laid over each other. Each road is cut back to where it
runs clear of the others; the outline is the union of the roads with inner corners rounded (radius 2 to 4.5 m) and drawn smooth; the
height blends from road to road and is rolled until no crease is left; at each cut the sheet has exactly the strip's two corners,
height and slope. No tar is filled in down a bank. Junctions closer than 16 m along a road are one sheet. That is measured in metres, not samples: samples on short pieces lie closer than 2 m. Earth of less than 40 square metres between lanes is tarred over, and the line between tar and earth is cut through the triangles, not along the grid. Its outermost ring of grid
points has no opinion of its own on whether it lies over water: ask a point's neighbours too (`SheetField.Wet`), or cones of earth stand under bridges.
Bends: `RoundBends` turns corners into curves (hairpins may move 5.5 m so that the inside keeps a radius), `Fine` draws four points for one in a bend.
Tests: every road paved along its whole length, every strip corner on the sheet's rim to 3 cm, folds under 5.5 degrees, and
`EveryRoadIsSmoothToDriveAlong` (change of slope from sample to sample).
Anything laid on a road strip (paint, later patches and manholes) takes its height from the strip's own triangles, not
from a blend of the two sample heights: the strip is folded along a diagonal and on a steep bend the two differ by
centimetres. `RoadNetwork.Stripe` shows how.

Ground under tarmac: `HeightField.Stamp` cuts ground to the height of the nearest point, which is right across a road
and wrong along one: on a gradient the ground stands above the tarmac on the downhill side of every sample (earth showed
through 2% of the road surface). So the last cut is done three ways, in this order: sample stamps for the verge and its
fall-off; `StampCell` for every terrain cell squarely beside a stretch of road, at that stretch's own interpolated
height (the nearest stretch, never the lowest of several, never one the cell is merely past the end of) and for every
cell under a junction from the junction's real surface; then `KeepBelow` over every strip and junction triangle, which
samples the tarmac every 0.4 m and lowers the four cells round any point where the ground is within 4 cm. Tests:
`NoGroundShowsThroughARoad` and `NoGroundShowsThroughAJunction`, both zero tolerance. A test that samples only a road's
centre line proves nothing about its width: sample the surface that is drawn.
A junction near a square's edge is built by one square only and reaches up to 60 m into the next, so a test with one square open looks again with the neighbours open (`WithTheNeighbours`) before it calls something missing.
Look at junctions after any change to roads: `Idukki > Build > Capture Junctions` (or
`-executeMethod Idukki.Editor.Build.PreviewCapture.CaptureJunctions`) writes `Builds/Previews/junction_NN.png`.

## Code, art and audio
- **The game keeps a log and everything new writes into it** (owner, 2026-12-30: "heavy logging ... all the details"; reduced only
  at release, backlog N20). Runtime code says what it does through `Diagnostics.GameLog.Say/Note/Always("area", "text")`, one line
  per event and never per frame; rules for it are in `docs/standards/CODING.md`, "Logging", and what the file holds in
  `docs/BUILD.md`, "The game's log". The file is `Logs/idukki-<date>-<time>.log` beside the game; F8 writes the whole report. When
  the owner reports a fault, ask for that file before guessing, and compare it with `Builds/Linux/Logs` from `Tools/dev/shots.sh`.
- **Nothing that must outlive a reply runs in the background of this workspace**: it restarted when a reply ended (2026-12-30
  13:30) and a detached test chain died with it. Keep the turn open while Unity runs, or start the chain again on the next turn.
- **A look at a new or changed movement takes ten minutes at most** (owner, 2026-12-30, after one took 55): first
  `CharacterPreview.Clips` (40 s, him alone, as the game plays the clip, head height printed), `CharacterPreview.Remake` for a changed
  clip (20 s, no import of the world), and the game's film once at the end, short, drawing only him. `docs/CHARACTERS.md`, "Looking
  at a clip". Never judge a clip by filming the whole running game twice.
- **Logins and secrets never come into this repository** (public; the owner, 2027-01-02): cookies for Sketchfab and Mixamo and the scripts that fetch with them are in his private Claude skill `idukki-game-logins` and in his
  private Drive; GitHub's keys are secrets of the repository. `Tools/lint/secrets_search.py` runs with every push.
- **Mixamo files are never committed plainly** (public repository; Adobe allows them in a game and forbids handing out the files; the
  owner's "I'll take the risk" does not change whose rule it is). They are fetched with the owner's private Claude skill `idukki-game-logins` (never in this repository), live in
  `Art/Characters/Licensed/` (ignored by git), are committed only locked (`Tools/dev/licensed.sh lock` -> `LicensedAssets/`), and the
  GitHub build unlocks them with the secret `LICENSED_ASSETS_KEY`. **Our own good movements and the
  scripts that make them go the same way (the owner, 2026-12-31): `Licensed/Animations` and `Licensed/Making~`, locked before any commit.** Every licensed movement keeps our own of the same name behind it.
  Decision 0010; `docs/CHARACTERS.md`, "Licensed movements". **Where a rule turns his body (dive, swim), the clip must not turn him
  too:** take only the frames that do not turn, tell the rule how the pose lies and add the difference (same section). The key of this workspace is `~/.idukki/licensed.key`; if it is lost,
  make a new one, lock everything again and give the owner the new key for the secret.
- Code: `docs/standards/CODING.md`. Devices are named only in `Controls/GameControls`; gameplay reads its actions
  (through `*Input` classes); physics in `FixedUpdate`; no magic numbers.
- Never read an input action inside `FixedUpdate`. Sample it in `Update` and hold the value (as `VehicleInput` does):
  in the editor the Input System's state during the physics step can be the editor's, not the game's, so the read
  returns zero. The play tests found this; they drive the game through `InputTestFixture` with the two focus settings
  and its experimental value cache switched off (see `Tests/Play/DrivingPlayTests.cs` before writing another).
- Input: a new action is added to `GameControls` with a keyboard key, a gamepad button and a line in `Rebindable`, so it
  appears in Settings > Controls by itself. Never read `Keyboard.current` in gameplay code (dev tools only).
- The player is `Player/PlayerSession`: at the wheel or on foot. It alone switches cameras, controls and the walker on
  and off (`Apply`), so add a new situation (passenger, boat) there and nowhere else. Its transform is always where
  the player is; the HUD and anything else that needs "the player" uses it, never the vehicle.
- Player choices that are saved go through `Core/GameSettings` (or `QualityLevels`, `GameControls`); each applies and
  saves at once, and each has a control in the Settings menu. There is no hidden setting and no Apply button.
- UI: UI Toolkit (decision 0004). A screen is `Assets/_Project/UI/<Name>/<Name>.uxml` + `.uss` plus a controller in
  `Scripts/Runtime/UI`, added to the scene by `UiAssets.AddScreen` in the importer. Look comes from the tokens in
  `UI/Tokens.uss`, which every UXML links first (reuse them, add new ones there); every state has a public method so `-idukki-shot` and tests can show it. Open
  `external/Unity-Technologies_skills/skills/create-ui` and `gamedev-skills.../disciplines/game-ui-ux` first. A UI change
  is checked by building the Linux player and looking at the `menu_*.png` it writes (`/tmp/udl/play.sh` in the workspace).
- HUD: per frame, change only transforms (`translate`, `rotate`, `scale`), opacity and texts that actually changed;
  never sizes or positions, which force a layout. The minimap picture is baked by `MapBaker` from the world data, so a
  new kind of thing in the world (a path, a bus stop) is added to the map there.
- **A motorcycle, scooter or bicycle: read `docs/TWO_WHEELERS.md` first** and follow its order; everything the first one cost a night to find is there.
- Vehicles: each is a `VehicleSpec` of published figures (`docs/VEHICLES.md`); see the physics rules above. A new vehicle
  is a model script (Three.js first: `threejs-models`), a spec, a factory method and a `VehicleCabin` (seat, eyes, door side, steering): nothing else in the
  game may assume which vehicle the player is in (ask `PlayerSession.Vehicle`). Never look a vehicle up with
  `FindFirstObjectByType<VehicleController>()`: there are many. Small wheels need `_wheelSubsteps`; a three-wheeler needs
  `_steerWithinG` or keyboard steering tips it over. An empty vehicle sleeps: wake its body when the driver pulls away.
- Houses the player owns, traffic, buses, walkers, police, weather and saved games: `docs/WORLD_LIFE.md`.
- People: read `docs/CHARACTERS.md` before touching a character. MakeHuman base through MPFB2 in Blender 4.2 (not 4.1),
  CMU motion capture, Unity Humanoid. A rigged figure can look perfect at rest and be torn apart when animated, so the
  build script asserts the bones are inside the body and `CharacterTests` measures the animated skin against the
  skeleton; never judge a character from a rest-pose render. The rules that matter most: `feet_on_ground=False` in MPFB
  (it desynchronises body and skeleton by 0.87 m), FBX export with `bake_space_transform=False`, one plain frame at
  export, a culling box on the hips for every part, captured movement carried onto the character's skeleton in Blender
  (`make_human_anims.py`), never by Unity, every clip turned to face forward, and look at the four `player_*.png`
  pictures from the real player.
- Sound: every source plays into a group of `Audio/GameMixer.mixer` (Music, SFX, Ambience, Voice, UI); sliders move
  groups. Vehicles play recorded steady loops (`Vehicles/VehicleSoundSampler`). Look for a real recording first; effects can
  also be made from descriptions with `Tools/audio/moss_sfx.py`: read "Vehicle
  recordings" and "Sound effects from descriptions" in `docs/standards/AUDIO.md` first. Render with `AudioAssets.RenderVehiclePreview`,
  measure level and spectrum, keep peaks under -3 dBFS, then send the owner an MP3 (not HTML, not a zip): the agent cannot
  hear. The workspace has no sound card, so the player itself is silent there.
- Other people: `People/Person` (stands, walks a beat, attends to the player), `Player/Talk` (speak with `E`, subtitle on
  the HUD), `People/Lines` (what each kind of person says: Malayalam in Latin letters plus English, to be corrected by the
  owner, never machine-translated silently). `PeopleFactory` places them and dyes their clothes. Place people with their
  feet found by a raycast, never at a height worked out from something nearby.
- **Mundu and shirt lie in three layers, always (the owner, 2026-12-31): from the skin out the mundu's first part, then the shirt, then only what is folded up.** The
  shirt is never tucked in; folded, it shows between his waist and the fold's edge (`docs/briefs/mundu-folding.md`).
- **The layers test is mandatory** for every garment and every movement with one layer over another (the owner, 2026-12-31): each layer a flat test colour,
  both sides of a cloth in two, everything worn, eight sides, all moments, in Unity: `ANIMATION.md` step 6b, `LayersPreview.Run`, `Tools/dev/layers_check.py`.
- **He marks nothing twice** (03:11): every colour out of its place is found, listed and mended by us before he sees a picture. When he marks something the test did
  not count, the test is mended first, then the cloth. What he asks for once is a rule from then on; look for the same fault everywhere else unasked.
- **Nothing he approved is broken by the next mend** (the same day): each movement has one check with every wish of his in it; it runs after every change and
  stops the export (`ANIMATION.md` step 6a, P-0037). A number two steps need stands in one place.
- **Movements: `docs/ANIMATION.md` first** (the owner, 2026-12-31). See it really done and read that film picture by picture before building; say back what was
  understood; look close at every place a hand meets something; pass its list; write its entry.
- People: read "What makes a captured walk look robotic" in `docs/CHARACTERS.md` before touching a clip or the character's import. Look at
  `CharacterPreview.Strips` and `Film` before saying a movement is right.
- Changing an import rule (`AssetImportRules`): raise its `GetVersion`, or Unity and the build server keep the old result.
- Nature: `Audio/NatureSound` plays real recordings on the schedule of `Audio/WildlifeSchedule`; birds are seen through `Nature/BirdLife`.
  Read "Nature" in `docs/standards/AUDIO.md` before touching it: sparse, random, never irritating. The agent cannot hear: identify
  and measure (a bird model can name the species), send an MP3, and never claim a sound is right until the owner says so.
- The world pauses while a menu is open (`GameState.MenuOpen`, time scale 0): anything that must keep running in a menu
  uses unscaled time, and any sound that must be heard there sets `ignoreListenerPause`.
- Art: `docs/standards/ART.md`. Metres, naming prefixes (`SM_`, `M_`, `T_`, `PF_`, `TL_`), LODs, budgets, licences.
  Detailed real models are required for anything the player looks at closely; primitives are placeholders only.
- Audio: `docs/standards/AUDIO.md`. Original Kerala-rooted score composed and rendered in code as adaptive
  stems; build on the owner's music workflow creatively, never copy references.
- Dev tools: god mode (`F1`) and the dev HUD ship in builds for now; keep them independent of gameplay code.

## Characters: no compromise (the owner, 2026-12-30, 19:02 to 19:41)
- **A body first**: whole, closed, a real body's shape. Nothing is taken away under clothes ("it should not be something
  hollow, even from under"). Adults only are built so; no explicit detail (decision told to the owner, `docs/PROBLEMS.md` P-0032).
- **Inners always**: women a brassiere and a brief, men a boxer only; each its own piece, one plain colour, made properly.
- **Then each garment as its own piece, one at a time** ("don't try to do it all together"): each shown to the owner alone
  before the next. For a saree: pavada, blouse, saree.
- **95 in 100 by our own rating, or it does not go forward** ("don't half-ass it"). The rating is given with what it rests
  on; what is missing is built, not listed as optional.
- **Nothing comes through anything, in any way of wearing it and any movement** (the owner, 2026-12-30: "all the dresses so far
  has this issue"; root cause and measurements: P-0031). Cloth and skin are two thin surfaces a few millimetres apart; bent
  differently, the lower one lies in front. **Every garment, for man, woman or child, is made by these steps, before it is shown:**
  1. *Cut from an even form*, never from the raw skin (`stretch.cloth_form`).
  2. *Weights:* tight cloth takes those of the skin under it, point for point; loose cloth only where it lies on the skin, the rest
     filled between (`garments.go_with_skin`). Uneven weights are evened on the BODY, never on the cloth alone.
  3. *What is under is pressed in, from the outside inwards:* mundu presses shirt, shirt presses skin (`garments.press_under`,
     then `press_until_clear`; all of it: `press_layers`). Skin may be pressed deep; a garment only where it is wholly covered and
     at most 8 mm, or it tears where it is seen. What lies on top rises over the lap as he sits (shape "Sits"). The cloth is never let out by more than 1 mm to hide a hole. The body stays whole.
  4. *An inside* near every edge, lit as cloth (`stretch.lined`): this is the other fault, looking into cloth from below or up a sleeve.
     It does not cure skin coming out, and pressing does not cure this. Every garment needs both.
  5. ***The see-through test*** (its name; the owner may ask for it by name, for anybody and any garment, and it is run without being
     asked before any garment is shown or goes into the game). In code `garments.through`: skin, each garment under it, and **the garment's own folds** (a folded mundu's lifted half
     against its lower half). `garments.through` in all eight `MOVES`, for every way it is worn (let down, folded, shirt tucked, shirt off).
  6. *Eyes as well as numbers:* photograph sitting, a high step, a stride and from below (`IDUKKI_MOVE`), with the skin in a glaring colour.
     On 2026-12-30 the count said 0 for a folded mundu whose green border had sunk out of sight: only the picture showed it.
  7. *Prove the check:* with `IDUKKI_BREAK=press,weights` it must fail.
  When the owner says "run the see-through test" (or see-through, clipping, holes in the dress), all of steps 5, 6 and 7 are done on
  what he names, and he gets the numbers and the pictures. Say to the owner exactly which ways of wearing and which moves were looked at, and which were not.

- **How a garment for a woman is made** (2026-12-31): from a form drawn tight over all she has on, cut, folds laid in, weights shared with what is under it. Step by step in
  `docs/briefs/womens-dress.md`, "How they are made now". Not by moving her own surface out, and not by a cloth solver.
- **Look at the picture after every count.** On one morning the counts said 0 for torn fingers, for skin in a blouse and for a pavada lying over the saree.

## Model from pictures, never from a guess (the owner, 2026-12-30, 18:09)
"From now on whenever you model, always use Chrome dev tools or your image search, download images from the net and model only
from those. When you guess, terrible issues arise." Before a garment, a body, a vehicle part or any thing of the real world is
modelled or changed: find reference pictures (the stealth browser's `google_refs.py`, a diagram where there is one), look at
them, write in the brief or the doc what they show, and only then build. The pictures are kept outside the repository
(`/tmp/refs`), used to see how the thing is, never traced, projected or used as a texture. Show the owner the result beside what
the references show. If they are not enough, ask him for his own.

## Talking to the owner
**Never stop while the backlog has open work** (`CLAUDE.md` rule 10; the owner, 2026-12-30: "No waiting. You continue with the
work"). Progress goes to him as messages and files sent while working. A reply that ends the turn is written only when a decision
of his blocks everything that is open, and it says which decision.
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

- Decision 0004: game UI is UI Toolkit; settings apply and save at once; vehicle sound is generated in code (replaced for the jeep by recordings: decision 0006).
- Decision 0003: a failed test stopped the GitHub build (changed by the owner on 2026-12-29: the game is uploaded first, the tests follow and turn the run red); steering wheels are on the right; town names are spelled as in
  `docs/decisions/0003-tests-steering-places.md` (the owner dictates by voice, so never trust a transcript's spelling).

## Open decisions (ask the owner, then record the answer in `docs/decisions/`)
- Git LFS for art (third-party textures are about 90 MB in plain git today).
- Game title, and whether the repository will be public and under which licence.
- Player character and story premise; first three missions.
- Git LFS for art and audio once real assets arrive.
