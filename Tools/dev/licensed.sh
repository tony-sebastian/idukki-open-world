#!/bin/bash
# Movements under a licence that lets them be in the game but not handed out (Mixamo, see docs/CHARACTERS.md) are kept in this public
# repository only locked: LicensedAssets/*.enc, AES-256, useless without the key. The plain files live in
# Game/Assets/_Project/Art/Characters/Licensed, which git never sees (.gitignore).
#   Tools/dev/licensed.sh lock      plain files -> LicensedAssets/ (only those that changed), then commit LicensedAssets/
#   Tools/dev/licensed.sh unlock    LicensedAssets/ -> plain files; run by the GitHub build before Unity starts
# The key: the environment variable LICENSED_ASSETS_KEY (on GitHub a repository secret of that name), or the file ~/.idukki/licensed.key.
# Without a key, unlock does nothing and says so: the game is then built with our own movements of the same names.
set -uo pipefail
cd "$(git -C "$(dirname "$0")" rev-parse --show-toplevel)" || exit 2
PLAIN=Game/Assets/_Project/Art/Characters/Licensed; LOCKED=LicensedAssets; LIST=$LOCKED/manifest.txt
if [ -z "${LICENSED_ASSETS_KEY:-}" ] && [ -f "$HOME/.idukki/licensed.key" ]; then LICENSED_ASSETS_KEY=$(cat "$HOME/.idukki/licensed.key"); fi
export LICENSED_ASSETS_KEY="${LICENSED_ASSETS_KEY:-}"
crypt() { openssl enc "$1" -aes-256-cbc -pbkdf2 -iter 200000 -md sha256 -pass env:LICENSED_ASSETS_KEY -in "$2" -out "$3"; }
sum() { sha256sum "$1" | cut -d' ' -f1; }

case "${1:-}" in
  lock)
    [ -n "$LICENSED_ASSETS_KEY" ] || { echo "no key: set LICENSED_ASSETS_KEY or write ~/.idukki/licensed.key"; exit 1; }
    [ -d "$PLAIN" ] || { echo "nothing to lock: $PLAIN is not there"; exit 1; }
    mkdir -p "$LOCKED"; touch "$LIST"; new=$(mktemp); changed=0
    while IFS= read -r -d '' file; do
      rel=${file#"$PLAIN"/}; now=$(sum "$file"); was=$(grep -F "  $rel" "$LIST" | cut -d' ' -f1 | head -1)
      if [ "$now" != "$was" ] || [ ! -f "$LOCKED/$rel.enc" ]; then mkdir -p "$(dirname "$LOCKED/$rel")"; crypt -e "$file" "$LOCKED/$rel.enc" || exit 1; changed=$((changed + 1)); fi
      echo "$now  $rel" >> "$new"
    done < <(find "$PLAIN" -type f -print0 | sort -z)
    # A file that is gone from the plain folder goes from the locked one too.
    find "$LOCKED" -name "*.enc" | while read -r enc; do rel=${enc#"$LOCKED"/}; rel=${rel%.enc}; [ -f "$PLAIN/$rel" ] || rm -f "$enc"; done
    mv "$new" "$LIST"; echo "locked: $(wc -l < "$LIST") files, $changed changed"
    ;;
  unlock)
    [ -f "$LIST" ] || { echo "no licensed movements in this repository"; exit 0; }
    # On GitHub the two lines marked ::notice:: show on the run's page, so it can be seen at once which game is being built.
    [ -n "$LICENSED_ASSETS_KEY" ] || { echo "::notice::Licensed movements: NO KEY (secret LICENSED_ASSETS_KEY is not set), the game is built with our own movements"; exit 0; }
    bad=0
    while read -r want rel; do
      [ -n "$rel" ] || continue; mkdir -p "$(dirname "$PLAIN/$rel")"
      crypt -d "$LOCKED/$rel.enc" "$PLAIN/$rel" 2>/dev/null && [ "$(sum "$PLAIN/$rel")" = "$want" ] || { echo "could not unlock $rel (wrong key?)"; rm -f "$PLAIN/$rel"; bad=$((bad + 1)); }
    done < "$LIST"
    [ $bad -eq 0 ] || { echo "::error::$bad licensed files could not be unlocked: is the secret LICENSED_ASSETS_KEY the key they were locked with?"; exit 1; }
    echo "::notice::Licensed movements: unlocked $(wc -l < "$LIST") files, the game is built with them"
    ;;
  *) echo "usage: Tools/dev/licensed.sh lock|unlock"; exit 2 ;;
esac
