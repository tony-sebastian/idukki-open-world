#!/usr/bin/env bash
# The signs of the touch controls, from their drawings (Tools/ui/signs/*.svg) to the pictures the game shows. Needs rsvg-convert.
set -euo pipefail
cd "$(dirname "$0")/../.."
to=Game/Assets/_Project/UI/Touch/Signs
mkdir -p "$to"
for drawing in Tools/ui/signs/*.svg; do
  rsvg-convert -w 192 -h 192 "$drawing" -o "$to/$(basename "$drawing" .svg).png"
done
