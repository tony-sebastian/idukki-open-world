#!/bin/bash
# Blender, exactly the version of Tools/versions.json, used like the program:
#   Tools/dev/blender.sh -b [file.blend] -P Tools/blender/make_trees.py -- <its own words>
# The first time it fetches Blender's own Python module (some 400 MB, a gigabyte unpacked) into .tools/blender. Nothing else has to be installed but uv (https://docs.astral.sh/uv).
set -euo pipefail
root=$(git -C "$(dirname "$0")" rev-parse --show-toplevel)
version=$(python3 -c "import json,sys; print(json.load(open(sys.argv[1]))['blender'])" "$root/Tools/versions.json")
python=$(python3 -c "import json,sys; print(json.load(open(sys.argv[1]))['blender_python'].rsplit('.', 1)[0])" "$root/Tools/versions.json")
room=${BLENDER_ROOM:-$root/.tools/blender}
if [ "$(cat "$room/version" 2>/dev/null)" != "$version" ]; then
  echo "Fetching Blender $version with Python $python" >&2
  uv venv --quiet --clear --python "$python" "$room"
  uv pip install --quiet --no-cache --python "$room/bin/python" "bpy==$version" numpy pillow
  echo "$version" > "$room/version"
fi
exec "$room/bin/python" "$root/Tools/dev/as_blender.py" "$@"
