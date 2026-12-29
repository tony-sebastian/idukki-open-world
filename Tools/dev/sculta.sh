#!/bin/bash
# Small solid models from a few lines of text, without Blender (https://github.com/wrong-nebula/sculta, MIT). Installs itself in a folder of its own on the first run, then passes everything on.
#   Tools/dev/sculta.sh spec                                                           the whole language on one page
#   Tools/dev/sculta.sh eval --scene --out stone.dae --render stone.png stone.sculta   model, and a picture from four sides
# Unity reads .dae (with colours) and .obj (without); it does not read .glb. Every push of a newer version is a decision: change VERSION here after trying it.
set -euo pipefail
VERSION=0.6.0; HOME_DIR=${SCULTA_HOME:-/tmp/sculta-$VERSION}; BIN="$HOME_DIR/node_modules/.bin/sculta-3d"
if [ ! -x "$BIN" ]; then mkdir -p "$HOME_DIR"; npm install --prefix "$HOME_DIR" --ignore-scripts --no-audit --no-fund "sculta-3d@$VERSION" >&2; fi
exec "$BIN" "$@"
