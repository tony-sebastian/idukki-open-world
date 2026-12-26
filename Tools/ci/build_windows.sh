#!/bin/bash
# Runs inside the unityci/editor image on GitHub (see .github/workflows/build.yml).
# Signs in to Unity's licensing service for a Personal seat, rebuilds the world from WorldData, builds Windows,
# reports progress once a minute, and always gives the seat back. Needs UNITY_EMAIL and UNITY_PASSWORD in the environment.
set -uo pipefail
UNITY=/opt/unity/Editor/Unity
LICENSING=/opt/unity/Editor/Data/Resources/Licensing/Client/Unity.Licensing.Client
LOG=build.log
METHOD=${BUILD_METHOD:-ImportAndBuildWindows}      # BuildWindows when the generated world was restored from cache
START=$(date +%s)
say() { printf '[%3d min] %s\n' $(( ($(date +%s) - START) / 60 )) "$*"; }

if [ -z "${UNITY_EMAIL:-}" ] || [ -z "${UNITY_PASSWORD:-}" ]; then
  echo "::error::Repository secrets UNITY_EMAIL and UNITY_PASSWORD are not set (docs/BUILD.md)."; exit 1
fi

# The importer bakes tree billboards, so the editor needs a graphics device: OpenGL on the CPU under a virtual display.
say "Installing the virtual display and software OpenGL"
apt-get update -qq >/dev/null 2>&1; apt-get install -y -qq xvfb libgl1-mesa-dri >/dev/null 2>&1 || true
command -v xvfb-run >/dev/null || { echo "::error::xvfb-run is missing in the build image."; exit 1; }

say "Activating Unity Personal"
activation=$("$LICENSING" --activate-all --include-personal --username "$UNITY_EMAIL" --password "$UNITY_PASSWORD" 2>&1); code=$?
echo "$activation" | grep -aE "Status:|rocessed|pdated|rror|enied|actor" || true
if [ $code -ne 0 ] && ! echo "$activation" | grep -aqE "ASSIGN_SEAT|SameMachine|processed successfully"; then
  echo "::error::Unity licence activation failed (exit $code). Check the email and Unity ID password, that two-factor sign-in is off, and that a Personal seat is free."; exit 1
fi

UNITY_PID=""
give_back() {
  [ -n "$UNITY_PID" ] && kill "$UNITY_PID" 2>/dev/null
  "$LICENSING" --deactivate-all --username "$UNITY_EMAIL" --password "$UNITY_PASSWORD" >/dev/null 2>&1 && say "Unity seat returned"
}
trap give_back EXIT
trap 'say "Stopped from outside"; exit 130' INT TERM       # a newer push cancels this run: return the seat on the way out

rm -f "$LOG"
[ "$METHOD" = BuildWindows ] && say "The generated world was restored from cache; skipping the world import"
say "Starting the Unity editor (first run on a machine imports every asset: about 10 minutes of little output)"
LIBGL_ALWAYS_SOFTWARE=1 xvfb-run -a -s "-screen 0 1280x720x24" "$UNITY" -batchmode -force-glcore \
  -projectPath Game -buildTarget StandaloneWindows64 \
  -executeMethod "Idukki.Editor.Build.BuildScript.$METHOD" -logFile "$LOG" &
UNITY_PID=$!

# One line a minute, so the run page always shows what the editor is doing.
while kill -0 "$UNITY_PID" 2>/dev/null; do
  for _ in $(seq 60); do kill -0 "$UNITY_PID" 2>/dev/null || break; sleep 1; done
  [ -f "$LOG" ] || { say "waiting for the editor to start"; continue; }
  if grep -qE "IDUKKI_IMPORT_OK|Compiling shader" "$LOG"; then stage="3/3 building the Windows game (compiling shaders is the long part)"
  elif grep -q "IDUKKI_VEG" "$LOG"; then stage="2/3 building the world: terrain, roads, water, trees"
  else stage="1/3 opening the project and importing assets"; fi
  detail=$(grep -aE "variants ready|IDUKKI_|Start importing|error CS|Build Finished" "$LOG" | tail -n 1 | sed -E 's/ using Guid.*//; s/^ +//' | cut -c1-110)
  say "$stage | $(wc -l < "$LOG") log lines | ${detail:-...}"
done
wait "$UNITY_PID"; code=$?; UNITY_PID=""
say "Unity exited with code $code"
grep -aE "IDUKKI_|error CS" "$LOG" | cut -c1-300
grep -q "IDUKKI_BUILD Succeeded" "$LOG" || { echo "::error::Build did not succeed; the last lines of the editor log follow, the full log is the build-log artifact."; tail -n 60 "$LOG"; exit 1; }
say "Windows build is in Builds/Windows"
