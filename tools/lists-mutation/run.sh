#!/usr/bin/env bash
set -euo pipefail

root=$(cd "$(dirname "${BASH_SOURCE[0]}")/../.." && pwd)
results=$(realpath -m "${1:?Usage: run.sh RESULTS_DIRECTORY}")
mkdir -p "$results"
if [[ -e "$results/dotnet.status" || -e "$results/web.status" ]]; then
  printf 'Choose a new results directory\n' >&2
  exit 2
fi

run_tool() {
  local name=$1 directory=$2 budget=$3 status=0 started=$SECONDS
  shift 3
  (cd "$directory" && timeout --kill-after=15s "$budget" "$@") > "$results/$name.log" 2>&1 || status=$?
  printf '%s %s\n' "$status" "$((SECONDS - started))" > "$results/$name.status"
  printf '%s finished in %ss with exit code %s\n' "$name" "$((SECONDS - started))" "$status"
  return "$status"
}

success=true
run_tool dotnet "$root/src/backend/DomusMind.Modules.Lists" 9m   dotnet tool run dotnet-stryker -- --config-file "$root/tools/lists-mutation/dotnet.json" --output "$results/dotnet"   || success=false
shopt -s nullglob
dotnet_reports=("$results"/dotnet/*/reports/mutation-report.json "$results"/dotnet/reports/mutation-report.json)
if (( ${#dotnet_reports[@]} == 1 )); then
  cp -- "${dotnet_reports[0]}" "$results/dotnet.json"
else
  printf 'Expected one Stryker.NET JSON report, found %s\n' "${#dotnet_reports[@]}" >&2
  success=false
fi

web="$root/src/web/app"
web_report="$web/node_modules/.cache/domusmind-lists-mutation/report.json"
if [[ -f "$web_report" ]]; then rm -- "$web_report"; fi
run_tool web "$web" 5m "$root/tools/lists-mutation/node_modules/.bin/stryker" run "$root/tools/lists-mutation/web.json" || success=false
if [[ -f "$web_report" ]]; then
  cp -- "$web_report" "$results/web.json"
else
  printf 'StrykerJS did not produce a JSON report\n' >&2
  success=false
fi

cd "$root"
node tools/lists-mutation/report.mjs render "$results"
"$success"
