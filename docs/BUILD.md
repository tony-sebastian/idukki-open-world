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

## Previews without a GPU
```
LIBGL_ALWAYS_SOFTWARE=1 xvfb-run -a -s "-screen 0 1280x720x24" Unity -batchmode -force-glcore -projectPath Game \
  -executeMethod Idukki.Editor.Build.PreviewCapture.Capture
```
Writes `Builds/Previews/preview_{driver,chase,jeep,street,ground,valley,aerial}.png` from the editor.

## Checking a build with nobody at the keyboard
Any build accepts `-idukki-shot <folder>`: it waits for the scene to settle, saves `player_chase.png` and
`player_driver.png` into the folder and quits. On Linux without a GPU:
```
LIBGL_ALWAYS_SOFTWARE=1 xvfb-run -a -s "-screen 0 1280x720x24" Builds/Linux/IdukkiOpenWorld.x86_64 \
  -force-glcore -screen-fullscreen 0 -screen-width 1280 -screen-height 720 -idukki-shot Builds/Previews
```
Compare these with the editor previews; they must match in lighting and content.

## Continuous integration
`.github/workflows/build.yml` builds Windows on GitHub on every push to `main` and on demand (Actions tab,
"Build Windows", "Run workflow"), and uploads the game as the artifact `IdukkiOpenWorld-Windows`. It rebuilds the
world from `WorldData` first, so it starts the editor with OpenGL on the runner's software renderer.

It needs three repository secrets, entered by the repository owner under Settings > Secrets and variables > Actions:
`UNITY_EMAIL`, `UNITY_PASSWORD`, and `UNITY_LICENSE` (the text of `Unity_lic.ulf` from a PC where Unity Hub has
activated a Personal licence; see https://game.ci/docs/github/activation). Without them it fails at the licence step.
The workflow has not completed a run yet; treat the first run as its test.

## Versioning and releases
- Version = `CHANGELOG.md` top released heading. Tag releases `vMAJOR.MINOR.PATCH`.
- A release is a tagged commit, a changelog entry, and a zipped build attached to the GitHub release.

## Stores (planned)
Steam first. Store code goes behind the `Platform/` interface (see ARCHITECTURE). Steam needs a Steamworks
account and a one-time app fee paid by the owner; nothing store-specific is in the project yet.
