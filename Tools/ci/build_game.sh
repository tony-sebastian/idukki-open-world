#!/bin/bash
# Runs inside the unityci/editor image on GitHub (see .github/workflows/build.yml and game.yml), in the four builds and in the tests:
#   PART=game    makes sure of the world and builds the game for PLATFORM (Windows, Linux, macOS, Android or iOS), which the workflow uploads at once
#   PART=tests   takes that same world and runs the automated tests on it: all of them, or with GROUP=code only the code, world and picture tests, with GROUP=2/3 the
#                second of three parts of the play tests (play_groups.py), so that several machines share a round
# "Makes sure of the world": WorldImporter.ImportIfChanged uses the world from the last build if nothing it depends on has changed, and builds it anew otherwise.
# Signs in to Unity's licensing service for a Personal seat, reports progress once a minute and always gives the seat back.
# Needs UNITY_EMAIL and UNITY_PASSWORD in the environment. IDUKKI_REBUILD=1 builds the world anew whatever the check says.
set -uo pipefail
UNITY=/opt/unity/Editor/Unity
LICENSING=/opt/unity/Editor/Data/Resources/Licensing/Client/Unity.Licensing.Client
START=$(date +%s)
PLATFORM=${PLATFORM:-Windows}
case $PLATFORM in Windows) TARGET=StandaloneWindows64 METHOD=BuildWindows;; Linux) TARGET=StandaloneLinux64 METHOD=BuildLinux;; macOS) TARGET=StandaloneOSX METHOD=BuildMac;; Android) TARGET=Android METHOD=BuildAndroid;; iOS) TARGET=iOS METHOD=BuildIos;;
  *) echo "::error::No such platform: $PLATFORM"; exit 1;; esac
say() { printf '[%3d min] %s\n' $(( ($(date +%s) - START) / 60 )) "$*"; }

if [ -z "${UNITY_EMAIL:-}" ] || [ -z "${UNITY_PASSWORD:-}" ]; then
  echo "::error::Repository secrets UNITY_EMAIL and UNITY_PASSWORD are not set (docs/BUILD.md)."; exit 1
fi

# The importer bakes tree billboards, so the editor needs a graphics device: OpenGL on the CPU under a virtual display.
say "Installing the virtual display and software OpenGL"
# Fetched once and kept (the workflow's cache, .debs): asking the package servers took three to five minutes of every build.
DEBS=/work/.debs; mkdir -p "$DEBS/partial"
if ls "$DEBS"/*.deb >/dev/null 2>&1; then dpkg -i "$DEBS"/*.deb >/dev/null 2>&1 || true; fi
if ! command -v xvfb-run >/dev/null; then
  rm -f "$DEBS"/*.deb; apt-get update -qq >/dev/null 2>&1
  apt-get install -y -qq --download-only -o Dir::Cache::archives="$DEBS" xvfb libgl1-mesa-dri >/dev/null 2>&1; dpkg -i "$DEBS"/*.deb >/dev/null 2>&1
  command -v xvfb-run >/dev/null || apt-get install -y -qq xvfb libgl1-mesa-dri >/dev/null 2>&1 || true
fi
chmod -R a+rX "$DEBS"; say "Virtual display ready"
command -v xvfb-run >/dev/null || { echo "::error::xvfb-run is missing in the build image."; exit 1; }

say "Activating Unity Personal"
# The machines ask for a seat at about the same time: if none is free just now, it is asked for again for up to
# two hours (with too few seats some machines simply work after the others).
activate() { activation=$("$LICENSING" --activate-all --include-personal --username "$UNITY_EMAIL" --password "$UNITY_PASSWORD" 2>&1); code=$?; [ $code -eq 0 ] || grep -aqE "ASSIGN_SEAT|SameMachine|processed successfully" <<< "$activation"; }
for try in $(seq 240); do activate && break; say "No seat yet (exit $code), asking again"; sleep 30; done
echo "$activation" | grep -aE "Status:|rocessed|pdated|rror|enied|actor" || true
if [ "$code" -ne 0 ] && ! grep -aqE "ASSIGN_SEAT|SameMachine|processed successfully" <<< "$activation"; then
  echo "::error::Unity licence activation failed (exit $code). Check the email and Unity ID password, that two-factor sign-in is off, and that a Personal seat is free."; exit 1
fi

UNITY_PID=""
give_back() {
  [ -n "$UNITY_PID" ] && kill "$UNITY_PID" 2>/dev/null
  "$LICENSING" --deactivate-all --username "$UNITY_EMAIL" --password "$UNITY_PASSWORD" >/dev/null 2>&1 && say "Unity seat returned"
}
trap give_back EXIT
trap 'say "Stopped from outside"; exit 130' INT TERM       # a newer push cancels this run: return the seat on the way out

# run_unity <stage label> <log file> <editor arguments...>: runs the editor, and runs it again, up to three times in all, when it could not fetch Unity's packages:
# their server drops a connection now and then (P-0096). Nothing of ours has been done by then. Returns the editor's exit code.
run_unity() {
  local code try
  for try in 1 2 3; do
    run_once "$@"; code=$?
    grep -aq "An error occurred while resolving packages" "$2" 2>/dev/null && [ $try -lt 3 ] || break
    say "$1 | Unity's package server did not answer: trying again in a minute ($try of 2)"; sleep 60
  done
  return $code
}

# Runs the editor once and prints one progress line a minute.
run_once() {
  local stage=$1 log=$2; shift 2; rm -f "$log"
  # Each machine works for its own platform from the start, or every texture would be made twice.
  local target=(); [ "$PART" = game ] && target=(-buildTarget "$TARGET")
  LIBGL_ALWAYS_SOFTWARE=1 xvfb-run -a -s "-screen 0 1280x720x24" "$UNITY" -batchmode -force-glcore -projectPath Game "${target[@]}" "$@" -logFile "$log" &
  UNITY_PID=$!
  while kill -0 "$UNITY_PID" 2>/dev/null; do
    for _ in $(seq 60); do kill -0 "$UNITY_PID" 2>/dev/null || break; sleep 1; done
    kill -0 "$UNITY_PID" 2>/dev/null || break
    local detail=""; [ -f "$log" ] && detail=$(grep -aE "variants ready|IDUKKI_|Start importing|error CS|Build Finished" "$log" | tail -n 1 | sed -E 's/ using Guid.*//; s/^ +//' | cut -c1-110)
    say "$stage | $( [ -f "$log" ] && wc -l < "$log" || echo 0 ) log lines | ${detail:-...}"
  done
  wait "$UNITY_PID"; local code=$?; UNITY_PID=""; return $code
}

PART=${PART:-tests}
if [ "$PART" = game ] && [[ $PLATFORM = Android || $PLATFORM = iOS ]]; then
  say "Textures for phones"; run_unity "textures for phones" textures.log -quit -executeMethod Idukki.Editor.Build.PhoneTextures.Set; grep -aE "IDUKKI_PHONE|error CS" textures.log | cut -c1-300
fi
say "1/2 The world: used again if nothing it depends on has changed, built anew otherwise"
run_unity "1/2 the world" import.log -executeMethod Idukki.Editor.World.WorldImporter.ImportIfChanged
grep -aE "IDUKKI_WORLD|IDUKKI_CLOCK|IDUKKI_IMPORT_OK|IDUKKI_WARN|IDUKKI_FAIL|error CS" import.log | cut -c1-900
grep -qE "IDUKKI_IMPORT_OK|IDUKKI_WORLD_REUSED" import.log || { echo "::error::The world import failed; see the build logs artifact."; tail -n 40 import.log; exit 1; }
# What Unity wrote into files of ours on this machine: each such line is a reason why machines do not know one another's world (P-0153).
echo "Settings that Unity wrote anew here, and how often:"; git diff -U0 -- Game ':!Game/Assets/_Project/Generated' 2>/dev/null | grep -aE '^[+-] ' | sort | uniq -c | sort -rn | head -n 15 || true

# run_tests <label> <EditMode|PlayMode> <log> <results> [editor arguments...]: runs one kind of test to its end and says whether all of it passed.
# A failure never stops the round (the owner, 2026-12-30: "if one test case fails it should not stop; the entire test case
# should be run first, then you know all the failures"): Unity runs every test of a kind whatever fails, and the second kind
# is run whatever the first did. Every failed test of both is listed together at the end, and in test-failures.txt.
run_tests() {
  local label=$1 platform=$2 log=$3 results=$4 code total failed; shift 4
  run_unity "2/2 $label" "$log" -runTests -testPlatform "$platform" -testResults "/work/$results" "$@"; code=$?
  # grep -c prints the count itself and only signals "none found" through its exit code, so the count is taken as printed.
  total=$(grep -o 'testcasecount="[0-9]*"' "$results" 2>/dev/null | head -n 1 | grep -o '[0-9]*' || true); total=${total:-0}
  failed=$(grep -c '<test-case [^>]*result="Failed"' "$results" 2>/dev/null || true); failed=${failed:-0}
  say "$label: ${total:-0} run, $failed failed"
  if [ "$code" -ne 0 ] || [ ! -s "$results" ] || [ "$failed" != "0" ] || [ "${total:-0}" = "0" ]; then
    { echo "== $label: ${total:-0} run, $failed failed (editor exit $code)"
      grep -o '<test-case [^>]*result="Failed"[^>]*>' "$results" 2>/dev/null | grep -o ' fullname="[^"]*"' | sed 's/ fullname=/FAILED /'
      grep -aE "error CS" "$log" 2>/dev/null | sort -u | cut -c1-300
      [ -s "$results" ] || echo "NO RESULTS: the editor wrote no $results (see $log)"; } >> test-failures.txt
    return 1
  fi
}

if [ "$PART" = tests ]; then
  say "2/2 Running the automated tests"
  rm -f test-failures.txt; bad=0; GROUP=${GROUP:-}
  if [ -z "$GROUP" ] || [ "$GROUP" = code ]; then run_tests "code, world and picture tests" EditMode tests.log test-results.xml || bad=1; fi
  if [ "$GROUP" != code ]; then
    only=(); [ -n "$GROUP" ] && only=(-testFilter "$PLAY_TESTS")
    run_tests "play tests ${GROUP:-all}" PlayMode tests-play.log test-results-play.xml "${only[@]}" || bad=1
  fi
  if [ $bad -ne 0 ]; then
    say "Not everything passed. Every failure of both kinds of test:"
    sed 's/^FAILED /::error::Test failed: /; s/^NO RESULTS/::error::No results/' test-failures.txt
    echo "::error::The tests did not all pass; the list above is complete (both kinds were run to the end). Details: test-results*.xml, test-failures.txt and Builds/Previews in the logs-tests artifact."; exit 1
  fi
  exit 0
fi

say "2/2 Building the $PLATFORM game (compiling shaders is the long part when the cache is cold)"
run_unity "2/2 building the game" build.log -executeMethod Idukki.Editor.Build.BuildScript.$METHOD
say "Unity exited with code $?"
grep -aE "IDUKKI_|error CS" build.log | cut -c1-300
grep -q "IDUKKI_BUILD Succeeded" build.log || { echo "::error::Build did not succeed; the last lines of the editor log follow, the full log is in the logs artifact."; tail -n 60 build.log; exit 1; }
# The Xcode project has programs in it; an upload forgets which files may be run, an archive does not.
if [ "$PLATFORM" = iOS ]; then tar -C Builds/iOS -czf Builds/xcode.tar.gz Xcode && rm -rf Builds/iOS/Xcode && mv Builds/xcode.tar.gz Builds/iOS/Xcode.tar.gz; fi
say "The $PLATFORM build is in Builds/$PLATFORM: $(du -sm "Builds/$PLATFORM" | cut -f1) MB"
