#!/bin/bash
# Runs inside the unityci/editor image on GitHub (see .github/workflows/build.yml).
# Signs in to Unity's licensing service for a Personal seat, rebuilds the world from WorldData, builds Windows,
# and always gives the seat back. Needs UNITY_EMAIL and UNITY_PASSWORD in the environment.
set -uo pipefail
UNITY=/opt/unity/Editor/Unity
LICENSING=/opt/unity/Editor/Data/Resources/Licensing/Client/Unity.Licensing.Client

if [ -z "${UNITY_EMAIL:-}" ] || [ -z "${UNITY_PASSWORD:-}" ]; then
  echo "::error::Repository secrets UNITY_EMAIL and UNITY_PASSWORD are not set (docs/BUILD.md)."; exit 1
fi

# The importer bakes tree billboards, so the editor needs a graphics device: OpenGL on the CPU under a virtual display.
apt-get update -qq >/dev/null 2>&1; apt-get install -y -qq xvfb libgl1-mesa-dri >/dev/null 2>&1 || true

echo "::group::Activate Unity Personal"
"$LICENSING" --activate-all --include-personal --username "$UNITY_EMAIL" --password "$UNITY_PASSWORD"
activated=$?
echo "::endgroup::"
if [ $activated -ne 0 ]; then
  echo "::error::Unity licence activation failed (exit $activated). Check the email and Unity ID password, that two-factor sign-in is off, and that a Personal seat is free."; exit 1
fi
trap '"$LICENSING" --deactivate-all --username "$UNITY_EMAIL" --password "$UNITY_PASSWORD" >/dev/null 2>&1 || true' EXIT

LIBGL_ALWAYS_SOFTWARE=1 xvfb-run -a -s "-screen 0 1280x720x24" "$UNITY" -batchmode -force-glcore \
  -projectPath Game -buildTarget StandaloneWindows64 \
  -executeMethod Idukki.Editor.Build.BuildScript.ImportAndBuildWindows -logFile build.log
echo "Unity exited with $?"
grep -E "IDUKKI_|error CS" build.log | cut -c1-300
grep -q "IDUKKI_BUILD Succeeded" build.log || { echo "::error::Build did not succeed; download the build-log artifact."; tail -n 60 build.log; exit 1; }
