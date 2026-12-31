#!/bin/bash
# Once on every machine (again when a version in it has changed) that works on this repository: the tools for the checks, and the hook that runs them before a push.
set -euo pipefail
cd "$(git -C "$(dirname "$0")" rev-parse --show-toplevel)"
UNITY_DATA=${UNITY_DATA:-/opt/unity/Editor/Data}
DOTNET=${DOTNET:-$(command -v dotnet || echo "$UNITY_DATA/DotNetSdk/dotnet")}
command -v "$DOTNET" >/dev/null || { echo ".NET 10 or newer is needed: https://dotnet.microsoft.com (Unity 6.6 and later bring one; set UNITY_DATA to the editor's Data folder)" >&2; exit 1; }
python3 -m pip install --quiet --disable-pip-version-check ${PIP_BREAK_SYSTEM_PACKAGES:+--break-system-packages} -r Tools/lint/requirements.txt -r Tools/requirements.txt
DOTNET_CLI_TELEMETRY_OPTOUT=1 "$DOTNET" tool restore
chmod +x Tools/lint/lint.sh .githooks/pre-push
git config core.hooksPath .githooks
echo "Ready: Tools/lint/lint.sh runs before every push."
