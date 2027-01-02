#!/bin/bash
# Brings the external skill and tool repositories under .claude/skills/idukki-game/external to their latest commit.
# Run at the start of each working day, before any development (see CLAUDE.md / AGENTS.md).
# Prints what changed; commit the updated pointers with:  git commit -am "chore(skills): update external skills"
set -uo pipefail
cd "$(git rev-parse --show-toplevel)" || exit 2
EXT=.claude/skills/idukki-game/external
git submodule sync --quiet -- "$EXT"
for dir in "$EXT"/*/; do
  name=$(basename "$dir"); before=$(git -C "$dir" rev-parse --short HEAD 2>/dev/null || echo none)
  git submodule update --init --remote --depth 1 --quiet -- "$dir" || { echo "FAILED  $name (network?) - still at $before"; continue; }
  after=$(git -C "$dir" rev-parse --short HEAD)
  if [ "$before" = "$after" ]; then echo "current $name @ $after"
  else echo "UPDATED $name $before -> $after : $(git -C "$dir" log -1 --format=%s | cut -c1-90)"; fi
done
echo; echo "Newer versions of what the game is made with (docs/UPGRADE.md says what to do with one):"
python3 -I Tools/dev/versions.py
