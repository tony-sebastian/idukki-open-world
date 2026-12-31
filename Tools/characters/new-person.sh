#!/bin/bash
# A new person for the game, from a model made anywhere (docs/CHARACTERS.md, "A new person"): brought into our frame, on our skeleton, in the
# clothes of somebody we have; then tried in Unity as the player, with pictures and the layers test.
#   Tools/characters/new-person.sh <model.fbx|.glb|.gltf|.blend> <Name> --source "who made it, where, when" --licence "..." [--height 1.70] [--clothes Human_A]
#   BLENDER=/path/to/blender (default: ours, Tools/dev/blender.sh)   UNITY=/path/to/Unity   QUICK=1 (no pressing in of skin, no Unity: a first look in two minutes)
set -euo pipefail
cd "$(git -C "$(dirname "$0")" rev-parse --show-toplevel)"
[ $# -ge 2 ] || { grep "^#  " "$0" >&2; exit 2; }
model=$(realpath "$1"); name=$2; shift 2
[[ $name =~ ^[A-Z][A-Za-z0-9_]*$ ]] || { echo "The name is one word that begins with a capital: Old_Fisherman" >&2; exit 2; }
B=${BLENDER:-$PWD/Tools/dev/blender.sh}; [ -x "$B" ] || { echo "No Blender: $B" >&2; exit 2; }
W=${WORK:-$(mktemp -d)}; to="Game/Assets/_Project/Art/Characters/$name"
quick=(); [ -n "${QUICK:-}" ] && quick=(--quick)
"$B" -b --python Tools/blender/new_person.py -- "$model" "$name" "$W" "$@" "${quick[@]}" > "$W/$name.log" 2>&1 || true
grep -aE "^(PERSON|FIT)|Error" "$W/$name.log" || true
grep -aq "^PERSON_OK" "$W/$name.log" || { echo "Not made. The whole story: $W/$name.log" >&2; exit 1; }
[ -f "$W/$name/materials.json" ] && to="Game/Assets/_Project/Art/Characters/People/$name"  # somebody of the village
mkdir -p "$to"; cp "$W/$name"/* "$to/"; echo "In $to. The Blender file: $W/$name.blend"
[ -n "${QUICK:-}" ] && exit 0
[ -f "$to/materials.json" ] && { echo "Somebody of the village: give the name a place in PeopleFactory (who stands where), then CharacterPreview.Women or Men shows everybody."; exit 0; }
U=${UNITY:-/opt/unity/Editor/Unity}
[ -x "$U" ] || { echo "Unity is not here: set UNITY, or open the project with IDUKKI_PLAYER=$name to see him"; exit 0; }
export IDUKKI_PLAYER=$name
run=(); [ -z "${DISPLAY:-}" ] && command -v xvfb-run > /dev/null && run=(env LIBGL_ALWAYS_SOFTWARE=1 xvfb-run -a) && set -- -force-glcore
for look in CharacterPreview.Remake CharacterPreview.Round LayersPreview.Moving; do
  "${run[@]}" "$U" -batchmode -quit "$@" -projectPath Game -executeMethod "Idukki.Editor.World.$look" -logFile "$W/$look.log" || { echo "$look failed: $W/$look.log" >&2; exit 1; }
  echo "ok    $look"
done
LAYERS_OF=down_way,up_way python3 Tools/dev/layers_check.py Game/Builds/Previews "$W/layers" 20 || echo "Faults in his clothes: $W/layers/worst.png"
echo "To make him the player for good: \"player\": \"$name\" in Game/Assets/_Project/Art/Characters/cast.json, a row in docs/ATTRIBUTION.md, and import the world."
