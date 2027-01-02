#!/bin/bash
# Every check that needs no Unity: form, patterns, lengths, types, and the quick tests of the Python calculations. A warning counts as an error. The reasons are in docs/standards/CHECKS.md.
#   Tools/lint/lint.sh            what differs from origin/main (what the hook before a push runs)
#   Tools/lint/lint.sh --all      everything
#   Tools/lint/lint.sh --fix      also puts right what can be put right by itself, then checks
#   Tools/lint/lint.sh --fast     without the C# types (for a machine without Unity: GitHub's first job)
# Needs the tools once:  Tools/dev/setup.sh
set -uo pipefail
cd "$(git -C "$(dirname "$0")" rev-parse --show-toplevel)" || exit 2
all=0; fix=0; fast=0
for a in "$@"; do case "$a" in --all) all=1;; --fix) fix=1;; --fast) fast=1;; *) echo "unknown: $a" >&2; exit 2;; esac; done
export VIRTUAL_ENV="$PWD/.tools/venv" PATH="$PWD/.tools/venv/bin:$PATH"
UNITY_DATA=${UNITY_DATA:-/opt/unity/Editor/Data}
DOTNET=${DOTNET:-$(command -v dotnet || echo "$UNITY_DATA/DotNetSdk/dotnet")}
export DOTNET_CLI_TELEMETRY_OPTOUT=1 DOTNET_NOLOGO=1 DOTNET_ROOT=${DOTNET_ROOT:-$(dirname "$(readlink -f "$DOTNET")")}
for tool in ast-grep ruff ty "$DOTNET"; do command -v "$tool" >/dev/null || { echo "$tool is missing: run Tools/dev/setup.sh" >&2; exit 2; }; done

# Since when: what the other side has (the hook says it), or origin/main; if neither is known here, everything is looked at.
since=${LINT_SINCE:-origin/main}; git cat-file -e "$since^{commit}" 2>/dev/null || { [ $all = 1 ] || echo "($since is not known here: everything is checked)"; all=1; }
changed() {
  if [ $all = 1 ]; then git ls-files --cached --others --exclude-standard -- "$1"
  else { git diff --name-only --diff-filter=d "$since" -- "$1"; git ls-files --others --exclude-standard -- "$1"; } | sort -u; fi | grep -v "/external/" | while read -r f; do [ -f "$f" ] && echo "$f"; done
}
mapfile -t cs < <(changed 'Game/Assets/_Project/*.cs'; changed 'Game/Packages/com.tonysebastian.openworld/*.cs'); mapfile -t py < <(changed '*.py'); bad=0
step() { local name=$1 from=$SECONDS; shift; local said; if said=$("$@" 2>&1); then echo "ok    $name ($((SECONDS - from)) s)"; else echo "WRONG $name"; echo "$said" | grep -v "^$" | head -60; bad=1; fi; }

if [ ${#cs[@]} -gt 0 ]; then
  [ $fix = 1 ] && "$DOTNET" csharpier format "${cs[@]}" >/dev/null
  step "C# form" "$DOTNET" csharpier check "${cs[@]}"
  step "C# patterns" ast-grep scan --error --report-style short "${cs[@]}"
fi
if [ ${#py[@]} -gt 0 ]; then
  [ $fix = 1 ] && { ruff check --fix --quiet "${py[@]}"; ruff format --quiet "${py[@]}"; }
  step "Python form" ruff format --check "${py[@]}"
  step "Python patterns" ruff check --output-format concise "${py[@]}"
  step "Python types" ty check --error-on-warning --output-format concise "${py[@]}"
  step "Python tests" python -m pytest -q -p no:cacheprovider Tools/tests
fi
mapfile -t sh < <(changed '*.sh'; changed '.githooks/*'); mapfile -t js < <(changed 'Tools/threejs/*')
if [ ${#sh[@]} -gt 0 ]; then step "shell scripts" shellcheck -f gcc -S style "${sh[@]}"; fi
if [ ${#js[@]} -gt 0 ]; then
  biome=Tools/threejs/node_modules/.bin/biome; [ -x $biome ] || { echo "biome is missing: run Tools/dev/setup.sh" >&2; exit 2; }
  [ $fix = 1 ] && (cd Tools/threejs && node_modules/.bin/biome check --write . >/dev/null 2>&1)
  models() { (cd Tools/threejs && node_modules/.bin/biome ci --error-on-warnings .); }
  step "model scripts" models
fi
# Before anything else could be read by others: no password, key or login cookie (the owner, 2027-01-02). Also in what was added and taken out again since.
if [ $all = 1 ]; then step "no secrets" python Tools/lint/secrets_search.py; else step "no secrets" python Tools/lint/secrets_search.py --since "$since"; fi
[ $(( ${#cs[@]} + ${#py[@]} )) -gt 0 ] && step "lengths" python3 -I Tools/lint/size.py
# TreatWarningsAsErrors: the compiler itself must fail. With -warnaserror alone it had written its result, and the next run found nothing to do and said "clean" (P-0114).
types() { # kept first, looked at after: a search at the end of the pipe that stops at the first line made the whole pipe fail, and that read as "clean" (P-0081)
  local said; said=$("$DOTNET" build "$1" -v m -clp:NoSummary -warnaserror -p:TreatWarningsAsErrors=true -p:UnityData="$UNITY_DATA" | sed 's/ \[.*csproj\]//; s/(https[^)]*)//' | grep -E ": (error|warning)|error MSB" | sort -u)
  [ -z "$said" ] || { echo "$said"; return 1; }
}
if [ ${#cs[@]} -gt 0 ]; then
  if [ $fast = 0 ] && [ -d "$UNITY_DATA/Managed/UnityEngine" ] && [ -d Game/Library/ScriptAssemblies ]; then step "C# types, all" types Tools/lint/types/All.slnx
  else step "C# types, the rules" types Tools/lint/types/Idukki.Rules.csproj; fi
fi
# What the game decides, tested without Unity: some 660 tests in a few seconds.
rules() { local said; said=$("$DOTNET" test Tools/quick -v q --nologo 2>&1); local how=$?; [ "$how" = 0 ] || echo "$said" | grep -vE "^ *at |^$" | tail -40; return "$how"; }
# The plan of the world, tested the same way; it needs Unity's vectors, so only where Unity is installed.
plan() { local said; said=$("$DOTNET" test Tools/quick/planning -v q --nologo -p:UnityData="$UNITY_DATA" 2>&1); local how=$?; [ "$how" = 0 ] || echo "$said" | grep -vE "^ *at |^$" | tail -40; return "$how"; }
if [ ${#cs[@]} -gt 0 ]; then
  step "the rules of the game" rules
  if [ $fast = 0 ] && [ -f "$UNITY_DATA/Managed/UnityEngine/UnityEngine.CoreModule.dll" ]; then step "the plan of the world" plan; fi
fi
[ $bad = 0 ] && echo "clean" || echo "Not clean. Tools/lint/lint.sh --fix puts right what can be put right by itself."
exit $bad
