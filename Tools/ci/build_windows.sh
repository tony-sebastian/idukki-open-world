#!/bin/bash
# Runs inside the unityci/editor image on GitHub (see .github/workflows/build.yml).
# Signs in to Unity's licensing service for a Personal seat, rebuilds the world from WorldData when asked, runs the automated
# tests, and only if they all pass builds Windows. Reports progress once a minute and always gives the seat back.
# Needs UNITY_EMAIL and UNITY_PASSWORD in the environment. IMPORT_WORLD=false skips the world import (world restored from cache).
set -uo pipefail
UNITY=/opt/unity/Editor/Unity
LICENSING=/opt/unity/Editor/Data/Resources/Licensing/Client/Unity.Licensing.Client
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

# run_unity <stage label> <log file> <editor arguments...>: runs the editor, prints one progress line a minute, returns its exit code.
run_unity() {
  local stage=$1 log=$2; shift 2; rm -f "$log"
  LIBGL_ALWAYS_SOFTWARE=1 xvfb-run -a -s "-screen 0 1280x720x24" "$UNITY" -batchmode -force-glcore -projectPath Game "$@" -logFile "$log" &
  UNITY_PID=$!
  while kill -0 "$UNITY_PID" 2>/dev/null; do
    for _ in $(seq 60); do kill -0 "$UNITY_PID" 2>/dev/null || break; sleep 1; done
    kill -0 "$UNITY_PID" 2>/dev/null || break
    local detail=""; [ -f "$log" ] && detail=$(grep -aE "variants ready|IDUKKI_|Start importing|error CS|Build Finished" "$log" | tail -n 1 | sed -E 's/ using Guid.*//; s/^ +//' | cut -c1-110)
    say "$stage | $( [ -f "$log" ] && wc -l < "$log" || echo 0 ) log lines | ${detail:-...}"
  done
  wait "$UNITY_PID"; local code=$?; UNITY_PID=""; return $code
}

if [ "${IMPORT_WORLD:-true}" = "true" ]; then
  say "1/3 Building the world: terrain, roads, water, trees (a first run also imports every asset)"
  run_unity "1/3 building the world" import.log -executeMethod Idukki.Editor.World.WorldImporter.ImportPerinjamkutty
  grep -aE "IDUKKI_|error CS" import.log | cut -c1-300
  grep -q "IDUKKI_IMPORT_OK" import.log || { echo "::error::The world import failed; see the build-logs artifact."; tail -n 40 import.log; exit 1; }
else
  say "1/3 The generated world was restored from cache; skipping the world import"
fi

# run_tests <label> <EditMode|PlayMode> <log> <results>: runs one kind of test and stops everything if any fails.
run_tests() {
  run_unity "2/3 $1" "$3" -runTests -testPlatform "$2" -testResults "/work/$4"
  local code=$? total failed
  # grep -c prints the count itself and only signals "none found" through its exit code, so the count is taken as printed.
  total=$(grep -o 'testcasecount="[0-9]*"' "$4" 2>/dev/null | head -n 1 | grep -o '[0-9]*' || true); total=${total:-0}
  failed=$(grep -c '<test-case [^>]*result="Failed"' "$4" 2>/dev/null || true); failed=${failed:-0}
  say "$1: ${total:-0} run, $failed failed"
  if [ $code -ne 0 ] || [ ! -s "$4" ] || [ "$failed" != "0" ] || [ "${total:-0}" = "0" ]; then
    grep -o '<test-case [^>]*result="Failed"[^>]*>' "$4" 2>/dev/null | grep -o ' name="[^"]*"' | sed 's/ name=/::error::Test failed: /'
    grep -aE "error CS" "$3" | sort -u | cut -c1-300
    echo "::error::$1 did not pass (editor exit $code); the game was not built. Details: $4 and Builds/Previews in the build-logs artifact."; exit 1
  fi
}

say "2/3 Running the automated tests (no game is built if one fails)"
run_tests "code, world and picture tests" EditMode tests.log test-results.xml
run_tests "play tests" PlayMode tests-play.log test-results-play.xml

say "3/3 Building the Windows game (compiling shaders is the long part when the cache is cold)"
run_unity "3/3 building the game" build.log -buildTarget StandaloneWindows64 -executeMethod Idukki.Editor.Build.BuildScript.BuildWindows
say "Unity exited with code $?"
grep -aE "IDUKKI_|error CS" build.log | cut -c1-300
grep -q "IDUKKI_BUILD Succeeded" build.log || { echo "::error::Build did not succeed; the last lines of the editor log follow, the full log is in the build-logs artifact."; tail -n 60 build.log; exit 1; }
say "Windows build is in Builds/Windows"
