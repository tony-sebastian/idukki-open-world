#!/bin/bash
# try_game.sh <Windows|Linux|macOS|Android|iOS> <folder with the downloaded game>: starts the finished game on a machine of its own kind and reads its log,
# or, for Android, looks the package over as a phone does before it installs one; for an iPhone it builds the app from the Xcode project, unsigned.
# Writes player.log or package.txt.
set -uo pipefail
kind=$1 folder=$2; bad=0
fail() { echo "::error::$kind: $*"; bad=1; }
seconds=${SECONDS_TO_RUN:-240}

start() {          # start <command...>: runs it for so many seconds; ending early is a fault
  rm -f player.log; "$@" -logFile "$PWD/player.log" & game=$!
  for ((s = 0; s < seconds; s += 5)); do
    sleep 5; kill -0 "$game" 2>/dev/null || { wait "$game"; fail "the game ended by itself after $s seconds, code $?"; break; }
    grep -aq "IDUKKI_READY" player.log 2>/dev/null && { echo "The world is there after about $s seconds."; sleep 20; break; }
  done
  kill "$game" 2>/dev/null; sleep 3; kill -9 "$game" 2>/dev/null; true
}

read_log() {
  [ -s player.log ] || { fail "it wrote no log"; return; }
  echo "--- the first lines"; head -n 40 player.log | cut -c1-200
  grep -aq "IDUKKI_READY" player.log || fail "the world was not loaded within $seconds seconds"
  # Sound and graphics cards that these machines do not have are no fault of the game.
  local errors; errors=$(grep -aE "Exception|NullReference|MissingReference|Crash|shader is not supported" player.log | grep -aviE "alsa|pulse|fmod|audio" | sort | uniq -c | sort -rn | head -n 12)
  [ -z "$errors" ] || { echo "$errors"; fail "errors in its log (above)"; }
}

case $kind in
  Windows)
    exe=$(find "$folder" -maxdepth 2 -name "*.exe" ! -name "UnityCrashHandler*" | head -n 1); [ -n "$exe" ] || { fail "no .exe in the download"; exit 1; }
    start "$exe" -screen-fullscreen 0 -screen-width 640 -screen-height 360 -idukki-quality 1 -idukki-hour 9; read_log ;;
  Linux)
    sudo apt-get update -qq >/dev/null; sudo apt-get install -y -qq xvfb libgl1-mesa-dri >/dev/null
    exe=$(find "$folder" -maxdepth 2 -name "*.x86_64" | head -n 1); [ -n "$exe" ] || { fail "no program in the download"; exit 1; }
    chmod +x "$exe"; export LIBGL_ALWAYS_SOFTWARE=1; start xvfb-run -a -s "-screen 0 640x360x24" "$exe" -screen-fullscreen 0 -screen-width 640 -screen-height 360 -idukki-quality 1 -idukki-hour 9; read_log ;;
  macOS)
    app=$(find "$folder" -maxdepth 2 -name "*.app" | head -n 1); [ -n "$app" ] || { fail "no .app in the download"; exit 1; }
    exe=$(find "$app/Contents/MacOS" -type f | head -n 1); chmod +x "$exe"; xattr -cr "$app"; lipo -archs "$exe"
    # The download loses its signature's file rights: signed again for this machine alone.
    codesign --force --deep --sign - "$app" 2>&1 | tail -n 2; start "$exe" -screen-fullscreen 0 -screen-width 640 -screen-height 360 -idukki-quality 1 -idukki-hour 9; read_log ;;
  iOS)
    tar -xzf "$(find "$folder" -name Xcode.tar.gz | head -n 1)" || { fail "no Xcode project in the download"; exit 1; }
    xcodebuild -version
    xcodebuild -project Xcode/Unity-iPhone.xcodeproj -scheme Unity-iPhone -configuration Release -sdk iphoneos -derivedDataPath made \
      CODE_SIGNING_ALLOWED=NO CODE_SIGNING_REQUIRED=NO CODE_SIGN_IDENTITY="" > package.txt 2>&1 || { grep -E "error:|BUILD FAILED" package.txt | sort -u | head -n 30; fail "Xcode could not build it"; exit 1; }
    app=$(find made/Build/Products -maxdepth 2 -name "*.app" | head -n 1); [ -n "$app" ] || { fail "Xcode made no app"; exit 1; }
    [[ $(lipo -archs "$app/Frameworks/UnityFramework.framework/UnityFramework") == *arm64* ]] || fail "it is not for iPhones"
    du -sm "$app"; /usr/libexec/PlistBuddy -c "Print CFBundleIdentifier" -c "Print MinimumOSVersion" "$app/Info.plist"
    # Unsigned: an iPhone takes it only after somebody with an Apple account has signed it.
    mkdir -p Payload && cp -R "$app" Payload/ && zip -qry IdukkiOpenWorld-unsigned.ipa Payload ;;
  Android)
    apk=$(find "$folder" -maxdepth 2 -name "*.apk" | head -n 1); [ -n "$apk" ] || { fail "no .apk in the download"; exit 1; }
    tools=$(find "$ANDROID_HOME/build-tools" -mindepth 1 -maxdepth 1 | sort -V | tail -n 1); size=$(( $(stat -c %s "$apk") / 1048576 ))
    { echo "size $size MB"; "$tools/aapt2" dump badging "$apk"; "$tools/apksigner" verify --verbose --print-certs "$apk"; unzip -l "$apk" | sort -k1 -n -r | head -n 25; } > package.txt 2>&1; cut -c1-220 package.txt | head -n 60
    "$tools/apksigner" verify "$apk" >/dev/null 2>&1 || fail "its signature does not hold: a phone would refuse it"
    # Signed by another key than the last one, it does not go over the version that is on the phone (P-0120). A copy of this repository has not our key.
    signer=$(cat Tools/ci/android-signer.txt 2>/dev/null)
    if [ "${GITHUB_REPOSITORY:-}" = tony-sebastian/idukki-open-world ]; then grep -q "$signer" package.txt || fail "it is not signed with our key: it cannot be installed over the last version"; fi
    grep -q "native-code: 'arm64-v8a'" package.txt || fail "it is not for 64-bit phones"
    grep -qE "(minSdkVersion|sdkVersion):'(2[4-9]|3[0-9])'" package.txt || fail "the oldest Android it runs on is not as planned"
    grep -q "uses-feature: name='android.hardware.touchscreen'" package.txt || grep -q "touchscreen" package.txt || echo "(touch screen not named: fine)"
    grep -E "uses-permission" package.txt | grep -vE "INTERNET|VIBRATE|ACCESS_NETWORK_STATE|DYNAMIC_RECEIVER_NOT_EXPORTED" && fail "it asks for a permission it does not need (above)"
    [ "$size" -lt 2048 ] || fail "$size MB is too large for a phone" ;;
esac
[ $bad = 0 ] && echo "$kind: good."
exit $bad
