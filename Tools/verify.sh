#!/usr/bin/env bash
set -euo pipefail

unity=${1:?Pass the path to your activated Unity 6000.0 editor}
project=$(cd "$(dirname "${BASH_SOURCE[0]}")/.." && pwd)
mkdir -p "$project/Logs"
log="$project/Logs/shift-smoke.log"
"$unity" -batchmode -nographics -projectPath "$project" -logFile "$log" \
  -barnSmokeTest -executeMethod PlayBarn.BarnBuild.HeadlessSmoke
if command -v rg >/dev/null; then
  rg -F 'PLAY_BARN_SMOKE_OK' "$log"
else
  grep -F 'PLAY_BARN_SMOKE_OK' "$log"
fi
