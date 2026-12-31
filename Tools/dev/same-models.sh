#!/bin/bash
# Do the model scripts still make the same models as before a change? Runs each with the old and the new scripts and holds the results
# side by side. For any change to Tools/blender that is meant to change nothing (docs/standards/CHECKS.md, P-0078).
#   Tools/dev/same-models.sh trees auto            against the last commit
#   SINCE=origin/main Tools/dev/same-models.sh bus
#   WITH=/path/to/newer/blender Tools/dev/same-models.sh trees     the same scripts in another Blender (docs/UPGRADE.md)
#   BLENDER=/path/to/blender                       which Blender (default: ours, Tools/dev/blender.sh)
set -uo pipefail
cd "$(git -C "$(dirname "$0")" rev-parse --show-toplevel)" || exit 2
B=${BLENDER:-$PWD/Tools/dev/blender.sh}; [ -x "$B" ] || { echo "No Blender: set BLENDER" >&2; exit 2; }
[ $# -gt 0 ] || { grep "^#  " "$0" >&2; exit 2; }
W=$(mktemp -d); trap 'rm -rf "$W"' EXIT; mkdir "$W/before"
git archive "${SINCE:-HEAD}" Tools | tar -x -C "$W/before"
N=${WITH:-$B}
make() { # folder of the scripts, what, where to, with which Blender
  mkdir -p "$3"; (cd "$1" && "$4" -b -P "Tools/blender/make_$2.py" -- "$3" > "$3.log" 2>&1)
  "$B" -b -P Tools/blender/digest.py -- "$3" 2>/dev/null | grep "^DIGEST" > "$3.txt"
}
bad=0
for what in "$@"; do
  make "$W/before" "$what" "$W/$what.old" "$B"; make "$PWD" "$what" "$W/$what.new" "$N"
  if [ ! -s "$W/$what.new.txt" ]; then echo "BROKEN     $what"; grep -a "Error" "$W/$what.new.log" | tail -3; bad=1
  elif cmp -s "$W/$what.old.txt" "$W/$what.new.txt"; then echo "same       $what ($(wc -l < "$W/$what.new.txt") parts)"
  else echo "DIFFERENT  $what"; diff "$W/$what.old.txt" "$W/$what.new.txt" | head -6; bad=1; fi
  rm -rf "$W/$what".*
done
exit $bad
