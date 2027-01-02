#!/bin/bash
# Once on every machine (again when a version in it has changed) that works on this repository: the tools for the checks, and the hook that runs them before a push.
set -euo pipefail
cd "$(git -C "$(dirname "$0")" rev-parse --show-toplevel)"
UNITY_DATA=${UNITY_DATA:-/opt/unity/Editor/Data}
DOTNET=${DOTNET:-$(command -v dotnet || echo "$UNITY_DATA/DotNetSdk/dotnet")}
command -v "$DOTNET" >/dev/null || { echo ".NET 10 or newer is needed: https://dotnet.microsoft.com (Unity 6.6 and later bring one; set UNITY_DATA to the editor's Data folder)" >&2; exit 1; }
# A room of their own for the Python tools, so that everybody has exactly these versions; what the machine has already is used where it is the same.
python3 -m venv --system-site-packages .tools/venv
.tools/venv/bin/python -m pip install --quiet --disable-pip-version-check --ignore-installed --no-deps -r Tools/lint/requirements.txt
.tools/venv/bin/python -m pip install --quiet --disable-pip-version-check -r Tools/lint/requirements.txt -r Tools/requirements.txt
DOTNET_CLI_TELEMETRY_OPTOUT=1 "$DOTNET" tool restore
npm ci --silent --no-audit --no-fund --prefix Tools/threejs   # the checker of the model scripts, and Three.js itself
chmod +x Tools/lint/lint.sh .githooks/pre-push
git config core.hooksPath .githooks
echo "Ready: Tools/lint/lint.sh runs before every push."
