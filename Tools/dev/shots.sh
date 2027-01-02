#!/bin/bash
# Pictures from the real game, not the editor: builds the Linux player and has it photograph itself (every camera view,
# the HUD, people, vehicles, each menu page), then quit. Look at every picture before sending a build to the owner.
# Run from anywhere:  Tools/dev/shots.sh [nobuild]      -> Builds/Shots/*.png and $OUT/shots.txt (ends with DONE)
# About 15 minutes on a 2-core machine with no GPU (the game is drawn on the CPU), so start it detached and poll:
#   setsid nohup Tools/dev/shots.sh >/dev/null 2>&1 &
#   sleep 10; until grep -q DONE /tmp/idukki-check/shots.txt 2>/dev/null; do sleep 20; done; cat /tmp/idukki-check/shots.txt
# Run nothing else heavy meanwhile (no zip, no second Unity): with two cores the game then misses its time limit and
# the last pictures are never taken.
cd "$(git -C "$(dirname "$0")" rev-parse --show-toplevel)" || exit 2
U=${UNITY:-/opt/unity/Editor/Unity}; OUT=${OUT:-/tmp/idukki-check}; mkdir -p "${OUT:?}"; S="${OUT:?}/shots.txt"; rm -f "${OUT:?}/shots.txt"
export LIBGL_ALWAYS_SOFTWARE=1
while pgrep -x "Unity|Unity Main Thre|IdukkiOpenWorld.*" >/dev/null; do sleep 5; done
if [ "$1" != "nobuild" ]; then
  timeout 3400 "$U" -batchmode -nographics -projectPath Game -buildTarget StandaloneLinux64 -executeMethod Idukki.Editor.Build.BuildScript.BuildLinux -logFile "$OUT/build_linux.log" >/dev/null 2>&1
  grep -E "error CS|IDUKKI_BUILD" "$OUT/build_linux.log" | cut -c1-200 | head -4 >> "$S"
fi
if [ ! -x Builds/Linux/IdukkiOpenWorld.x86_64 ]; then echo "no Linux player in Builds/Linux" >> "$S"; echo DONE >> "$S"; exit 1; fi
mkdir -p Builds/Shots; find Builds/Shots -maxdepth 1 -name "*.png" -delete
timeout 1800 xvfb-run -a -s "-screen 0 1280x720x24" Builds/Linux/IdukkiOpenWorld.x86_64 -force-glcore -screen-fullscreen 0 -screen-width 1280 -screen-height 720 \
  -idukki-quality 2 -idukki-hour 9 -idukki-shot "$PWD/Builds/Shots" -logFile "$OUT/player.log" >/dev/null 2>&1
code=$?
echo "player exit code $code (0 = it finished and quit; 124 = it ran out of time)" >> "$S"
echo "exceptions in the player log: $(grep -c "Exception" "$OUT/player.log")" >> "$S"
grep -a IDUKKI_STREAM "$OUT/player.log" >> "$S"
echo "pictures: $(find Builds/Shots -maxdepth 1 -name '*.png' -printf '%f ' | sort)" >> "$S"
echo DONE >> "$S"; [ $code = 0 ]
