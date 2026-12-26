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
LIBGL_ALWAYS_SOFTWARE=1 xvfb-run -a Unity -batchmode -force-glcore -projectPath Game \
  -executeMethod Idukki.Editor.Build.PreviewCapture.Capture
```
Writes `Builds/Previews/preview_*.png`.

## Continuous integration
`.github/workflows/build.yml` runs the world importer and then builds Windows on demand (Actions tab, "Run workflow"). It needs three
repository secrets, entered by the repository owner: `UNITY_EMAIL`, `UNITY_PASSWORD`, `UNITY_LICENSE`.
Until they are set the workflow is manual-only and will fail at the licence step. Unity Personal activation
on hosted runners changes often; if it fails, check the GameCI activation guide before changing the workflow.

## Versioning and releases
- Version = `CHANGELOG.md` top released heading. Tag releases `vMAJOR.MINOR.PATCH`.
- A release is a tagged commit, a changelog entry, and a zipped build attached to the GitHub release.

## Stores (planned)
Steam first. Store code goes behind the `Platform/` interface (see ARCHITECTURE). Steam needs a Steamworks
account and a one-time app fee paid by the owner; nothing store-specific is in the project yet.
