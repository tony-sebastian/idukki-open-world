#!/bin/bash
# The whole check for a change, in the order that matters: import the world, edit tests, play tests.
# Run from anywhere:  Tools/dev/check.sh [noimport|whole] [edit|play] [filter]
#   whole      import every square of the world (what GitHub does), not only the nine round the start
#   noimport   keep the scene as it is (nothing in the importer, world data or art changed)
#   edit|play  run only that kind of test
#   filter     a test name or class for -testFilter, e.g. Idukki.Tests.WorldRulesTests.NoGroundShowsThroughARoad
# Writes logs and results to $OUT (default /tmp/idukki-check) and a summary to $OUT/summary.txt, which ends with DONE.
# It takes about 6 minutes on a 2-core machine, longer than one tool call may last, so start it detached and poll:
#   setsid nohup Tools/dev/check.sh >/dev/null 2>&1 &
#   sleep 10; until grep -q DONE /tmp/idukki-check/summary.txt 2>/dev/null; do sleep 15; done; cat /tmp/idukki-check/summary.txt
# (the sleep first: the old summary is removed only once the script starts).
# Only one Unity (or game) process at a time: this script waits for any other to finish first.
cd "$(git -C "$(dirname "$0")" rev-parse --show-toplevel)" || exit 2
U=${UNITY:-/opt/unity/Editor/Unity}; OUT=${OUT:-/tmp/idukki-check}; mkdir -p "${OUT:?}"; S="${OUT:?}/summary.txt"
rm -f "${OUT:?}/summary.txt" "${OUT:?}/edit.xml" "${OUT:?}/play.xml"
export LIBGL_ALWAYS_SOFTWARE=1
# Unity needs more than the 8 GB of the cloud workspace, and its swap file switches itself off when the workspace restarts.
[ -e /swapfile ] && ! swapon --show | grep -q /swapfile && { swapon /swapfile || echo "swap is off: Unity may be killed for memory" >&2; }
import=1; importer=Idukki.Editor.World.WorldImporter.ImportNear; kinds="edit play"; filter=""
for arg in "$@"; do case "$arg" in noimport) import=0;; whole) importer=Idukki.Editor.World.WorldImporter.ImportIfChanged;; edit) kinds="edit";; play) kinds="play";; *) filter="$arg";; esac; done
while pgrep -x "Unity|Unity Main Thre|IdukkiOpenWorld.*" >/dev/null; do sleep 5; done
unity() { timeout "$1" xvfb-run -a -s "-screen 0 1280x720x24" "$U" -batchmode -force-glcore -projectPath Game "${@:2}" >/dev/null 2>&1; }
if [ $import = 1 ]; then
  unity "${IMPORT_LIMIT:-7200}" -executeMethod "$importer" -logFile "$OUT/import.log"
  grep -E "error CS|IDUKKI_(FAIL|IMPORT_OK|WORLD|CLOCK|WARN|JUNCTIONS|ROAD_GROUND|FINGERPRINT)" "$OUT/import.log" | cut -c1-220 | sort -u | head -8 >> "$S"
  grep -qE "IDUKKI_IMPORT_OK|IDUKKI_WORLD_REUSED" "$OUT/import.log" || { echo "import failed: read $OUT/import.log" >> "$S"; echo DONE >> "$S"; exit 1; }
fi
status=0
for kind in $kinds; do
  platform=EditMode; [ "$kind" = play ] && platform=PlayMode
  unity "${TEST_LIMIT:-3600}" -runTests -testPlatform $platform ${filter:+-testFilter "$filter"} -testResults "$OUT/$kind.xml" -logFile "$OUT/$kind.log"
  grep -E "error CS" "$OUT/$kind.log" | sort -u | cut -c1-200 | head -5 >> "$S"
  python3 -I Tools/dev/test_report.py "$OUT/$kind.xml" "$kind tests" >> "$S" || status=1
done
echo DONE >> "$S"; exit $status
