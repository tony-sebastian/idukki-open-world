#!/bin/bash
# The one key that every package for Android is signed with, so that a new version goes over the old one and the saved game stays (P-0120). A phone refuses an update
# signed by another key. It is the key of test builds only: a shop gets its own, which its owner keeps and which never comes here.
# In this public repository it lies only locked, with the same key as the licensed movements (Tools/dev/licensed.sh): Tools/ci/android-debug.keystore.enc.
#   Tools/dev/signing.sh lock      ~/.idukki/android-debug.keystore -> locked, and its fingerprint to Tools/ci/android-signer.txt
#   Tools/dev/signing.sh unlock    locked -> .signing/android-debug.keystore, which git never sees; run by the GitHub build. Without a key it says so and the
#                                  package is signed with a key of the moment, as before.
set -uo pipefail
cd "$(git -C "$(dirname "$0")" rev-parse --show-toplevel)" || exit 2
LOCKED=Tools/ci/android-debug.keystore.enc; HERE=.signing/android-debug.keystore; SIGNER=Tools/ci/android-signer.txt
if [ -z "${LICENSED_ASSETS_KEY:-}" ] && [ -f "$HOME/.idukki/licensed.key" ]; then LICENSED_ASSETS_KEY=$(cat "$HOME/.idukki/licensed.key"); fi
export LICENSED_ASSETS_KEY="${LICENSED_ASSETS_KEY:-}"
crypt() { openssl enc "$1" -aes-256-cbc -pbkdf2 -iter 200000 -md sha256 -pass env:LICENSED_ASSETS_KEY -in "$2" -out "$3"; }

case "${1:-}" in
  lock)
    [ -n "$LICENSED_ASSETS_KEY" ] || { echo "no key: set LICENSED_ASSETS_KEY or write ~/.idukki/licensed.key"; exit 1; }
    crypt -e "$HOME/.idukki/android-debug.keystore" "$LOCKED" || exit 1
    keytool -list -v -keystore "$HOME/.idukki/android-debug.keystore" -storepass android 2>/dev/null | sed -n 's/.*SHA256: //p' | head -n 1 | tr -d ':' | tr 'A-F' 'a-f' > "$SIGNER"
    echo "locked; signer $(cat "$SIGNER")" ;;
  unlock)
    [ -n "$LICENSED_ASSETS_KEY" ] || { echo "::notice::Android signing: NO KEY, this package cannot be installed over an earlier one"; exit 0; }
    mkdir -p .signing
    crypt -d "$LOCKED" "$HERE" 2>/dev/null || { rm -f "$HERE"; echo "::error::the signing key could not be unlocked"; exit 1; }
    chmod 644 "$HERE"; echo "signing key unlocked" ;;
  *) echo "usage: Tools/dev/signing.sh lock|unlock"; exit 2 ;;
esac
