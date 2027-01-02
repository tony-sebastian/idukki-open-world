# Build and release

## Local
Run the world importer once before the first build (see WORLD_DATA); the build needs the generated scene.
- Editor menu: `Idukki > Build > Windows 64-bit` or `Linux 64-bit`. Output: `Builds/<Platform>/`.
- Headless:
```
Unity -batchmode -nographics -projectPath Game -buildTarget StandaloneWindows64 \
  -executeMethod Idukki.Editor.Build.BuildScript.BuildWindows -logFile build.log
```
The log line `IDUKKI_BUILD Succeeded` marks success; the process exit code is 0 on success.

## Tests
```
LIBGL_ALWAYS_SOFTWARE=1 xvfb-run -a -s "-screen 0 1280x720x24" Unity -batchmode -force-glcore -projectPath Game \
  -runTests -testPlatform EditMode -testResults test-results.xml -logFile tests.log
LIBGL_ALWAYS_SOFTWARE=1 xvfb-run -a -s "-screen 0 1280x720x24" Unity -batchmode -force-glcore -projectPath Game \
  -runTests -testPlatform PlayMode -testResults test-results-play.xml -logFile tests-play.log
```
EditMode holds the code tests, the world-rule tests and the picture check; PlayMode holds the play tests (the game
running, driven by simulated keys). The picture check compares the standard views with `Game/TestData/ApprovedPictures`
and writes what it drew to `Builds/Previews/picture_*.jpg`. After an intended visual change, approve the new look:
```
LIBGL_ALWAYS_SOFTWARE=1 xvfb-run -a -s "-screen 0 1280x720x24" Unity -batchmode -force-glcore -projectPath Game \
  -executeMethod Idukki.Editor.Build.PreviewCapture.ApprovePictures -logFile approve.log
```
then look at the pictures and commit them.

Exit code 0 means every test passed. Run the world importer first: the world-rule tests open the generated scene.
In the editor: Window > General > Test Runner > EditMode.

## Previews without a GPU
```
LIBGL_ALWAYS_SOFTWARE=1 xvfb-run -a -s "-screen 0 1280x720x24" Unity -batchmode -force-glcore -projectPath Game \
  -executeMethod Idukki.Editor.Build.PreviewCapture.Capture
```
Writes `Builds/Previews/preview_{driver,chase,jeep,street,ground,valley,aerial}.png` from the editor.

## Checking a build with nobody at the keyboard
Any build accepts `-idukki-shot <folder>`: it waits for the scene to settle, saves `player_chase.png`,
`player_driver.png`, `hud_hurt.png` (the HUD after a hard knock) and one picture of every menu page (`menu_pause.png`, `menu_graphics.png`, `menu_controls.png`,
`menu_sound.png`, `menu_confirmquit.png`) into the folder and quits. On Linux without a GPU:
```
LIBGL_ALWAYS_SOFTWARE=1 xvfb-run -a -s "-screen 0 1280x720x24" Builds/Linux/IdukkiOpenWorld.x86_64 \
  -force-glcore -screen-fullscreen 0 -screen-width 1280 -screen-height 720 -idukki-shot Builds/Previews
```
Add `-idukki-quality <1-5>` to force a graphics level for that run (1 Extra Low ... 5 Ultra); use `4` when comparing
with the editor previews, which are drawn at full quality. They must match in brightness and content.

## The game's log
Every run writes `Logs/idukki-<date>-<time>.log` beside the game (`Runtime/Diagnostics/GameLog`; the newest ten are kept; if that
folder cannot be written, `Logs` under the game's own data folder). Unity's `Player.log` holds the same lines and stays where it is
(`%USERPROFILE%\AppData\LocalLow\Tony Sebastian\Idukki Open World\Player.log`). **When somebody reports a fault, ask for the
newest file in `Logs`, and ask them to press F8 while the fault is on screen**: F8 writes the whole report at once.

**What a PC can do** (the owner, 2026-12-31): Settings > Graphics > "Measure this device", two minutes without touching anything. The table (`measure <date>.txt`: chip and
driver, what each part of the world costs, every level) is written into the same `Logs` folder, and a click at the end opens it. The whole folder is what to send.

**A whole ride** (the owner, 2027-01-01): the same page, "Record while I play": **Start recording**, play as you like (walk, drive, talk, teleport by the map, change the level), then the same button,
**Stop and save**. `recording <date> <commit>.txt` lies with the other files (`Downloads/Kunnimanikkavu` on a phone). `RideRecord` writes: the whole ride, the worst moments with what happened in the three
seconds before, by place, by what he did, by level, what each part of the picture costs (one is left out for a second in every six; a switch turns that off), then every second and every event. If the
game ends in the middle, the next start keeps what there was as `recording unfinished <date>.txt`.

| Lines beginning `IDUKKI <seconds> ...` | What they say |
|---|---|
| `start:` | the build (commit and time, stamped by `BuildScript.Stamp` from `GITHUB_SHA` or git), Unity, the start options, the PC, the graphics chip and driver |
| `screen:` `graphics:` `saved:` | the window and display, the settings in force, every choice saved on that PC; written again when they change |
| `pulse:` | every 5 s: frames a second, average and worst frame, slow frames, memory, on foot or in which vehicle, camera position, graphics level, weather, hour, squares loaded, errors so far |
| `menu:` `setting:` `keys:` `player:` `health:` `save:` `scene:` `weather:` `teleport:` `god:` `window:` `memory:` | one line per event |
| `ui:` | what is on the screen: each UI document with its panel settings, scale, theme and style sheets (name, "ok", and a number that is the same wherever the sheet was imported the same), then every named panel and every text that is drawn, with `[left,top width x height]` in panel units, and the names of the hidden panels. Written in the first frames, once the ground is there, three frames after a menu opens or closes, and when the window changes |
| `warning:` `error:` `exception:` `assert:` | what Unity reported, followed by where it happened |
| `quit:` | how long the run was and how many errors and warnings it had |

`-idukki-log quiet|normal|full` chooses how much is written (`Rules/Diagnostics/LogDetail`; full until release, backlog N20). The
log names no person and no PC; a Windows user name can appear only inside a path. Compare a bad log with a good one of the same
build: `Tools/dev/shots.sh` leaves one in `Builds/Linux/Logs`.

## Continuous integration
`.github/workflows/build.yml` builds the game for five platforms on every push to `main` and on demand (Actions tab, "Build", "Run workflow"). **Game Windows, Game Linux, Game macOS,
Game Android and Game iOS start at the same time and none waits for another** (owner, 2026-12-31). Each is the same workflow, `game.yml`, with two jobs:
- **game**: makes sure of the world, builds, and uploads the game at once as the artifact `IdukkiOpenWorld-<platform>`; Android's is `IdukkiOpenWorld.apk` itself, not zipped, so that a phone can open it as it comes. From that moment it can be downloaded and played. Logs: `logs-<platform>`.
- **starts** (`Tools/ci/try_game.sh`): starts the finished game on a machine of its own kind (Windows, Linux, macOS), waits until the world is there (`IDUKKI_READY` in its log) and reads the log for errors.
  Android cannot be run on these machines (Unity supports no emulator): its package is looked over as a phone does before installing one (signature, 64-bit code, oldest Android, permissions, size).
  An iPhone app can only be finished on a Mac: Unity makes a project for Apple's Xcode, and a Mac of GitHub's builds the app from it, for iPhones, without a signature. That proves
  the game builds; `started-iOS` holds the unsigned app.

Beside them **tests**: starts when the Windows game is uploaded, is handed the very world that game was built with and runs every edit and play test on it. Four machines share a round: one the code, world and picture tests, three the play tests (`Tools/ci/play_groups.py`, by the times in `play-times.txt`; `--learn` takes new ones from the results). Results, logs and pictures: `logs-tests-code`, `-1`, `-2`, `-3`.

What is not signed: macOS says of an unsigned game that it cannot be checked (right click, Open); Android installs it when "install unknown apps" is allowed. Both need accounts of the owner's before a shop takes them.
An iPhone takes no unsigned app at all: it has to be signed with an Apple ID first (a free one signs for one's own phone for a week at a time, a paid developer account for others and for the shop).

**A failed test no longer holds the game back.** It turns the run red, its name appears as an error on the run page, and it is fixed in the next push. The owner chose this so that a build can be
played as soon as it exists; before, the game was published only when every test had passed (decision 0003, changed in this point). The tests job also checks that it ran on the same world as is
in the game (`world-fingerprint.txt`: ground, roads and houses of each square).

"Makes sure of the world" is `WorldImporter.ImportIfChanged`: building all squares takes the longest, so the world of the last build is used again *if nothing it depends on has changed*.
`WorldSignature` decides, from the contents of the map data, art, sounds, settings and packages and from the compiled code of the importer and of every class and method it can reach (the
game's own classes and their default values included). Anything new that belongs in the world therefore gets there; a change to how the game plays does not cost a rebuild. The log line
`IDUKKI_WORLD_CHECK` says what was decided and why. To force a new world: Actions > Build > Run workflow > "Build the world anew".

It runs `Tools/ci/build_game.sh` inside GameCI's editor image for the project's Unity
version (`unityci/editor:ubuntu-<version>-<module>-4`; the module of each platform is in `build.yml`): activate Unity Personal with Unity's own licensing
client (`Unity.Licensing.Client --activate-all --include-personal`), run the importer and the build in one editor
run with OpenGL on the CPU under `xvfb-run`, then return the seat (`--deactivate-all`). When the editor version
changes, change it in `game.yml` and `build.yml` to match.

It needs two repository secrets, entered by the repository owner under Settings > Secrets and variables > Actions:
- `UNITY_EMAIL`: the Unity account's email.
- `UNITY_PASSWORD`: the Unity ID's own password. An account that signs in with Google still needs a password
  set on the Unity ID itself (id.unity.com, Security).

No licence file is used. Unity Hub no longer writes the legacy `Unity_lic.ulf` that GameCI's `unity-builder`
expects (it writes `UnityEntitlementLicense.xml`, which is bound to one machine), so the build asks Unity's
licensing service for a Personal seat with the account's sign-in instead. Each of the building jobs and the tests hold one of the
account's few Personal seats while it runs; if none is free a job asks again every half minute, for up to two hours. A new push stops the builds in progress
and the newest commit is the one that gets built. The script prints one progress line a minute (stage, and the
shader count during the build) and returns the seat when it finishes or is stopped. Two caches keep runs short: the useful parts of Unity's `Library` (imported assets, compiled shaders, packages; one for each machine),
saved even when a run fails, and the generated world, as described above. Pushes that only touch documentation do not start a build. Two-factor sign-in on the Unity
account will stop the activation step.

Proven so far on GitHub: sign-in activation, the software graphics device and the world import. A full run to a
finished exe has not completed yet.

## Versioning and releases
- Version = `CHANGELOG.md` top released heading. Tag releases `vMAJOR.MINOR.PATCH`.
- A release is a tagged commit, a changelog entry, and a zipped build attached to the GitHub release.

## Stores (planned)
Steam first. Store code goes behind the `Platform/` interface (see ARCHITECTURE). Steam needs a Steamworks
account and a one-time app fee paid by the owner; nothing store-specific is in the project yet.
