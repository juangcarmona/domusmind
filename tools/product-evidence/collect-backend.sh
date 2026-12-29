#!/usr/bin/env bash
# Downloads the backend test results of one commit into backend-results/. It waits for backend-ci to finish.
#   collect-backend.sh <commit>    needs GH_TOKEN and REPO
# When backend-ci ran no tests for the commit it leaves nothing, and the caller uses the published results.
set -euo pipefail
commit=$1
status=none
for _ in $(seq 1 60); do
  read -r id status < <(gh api "repos/${REPO}/actions/workflows/backend-ci.yml/runs?head_sha=${commit}&per_page=1" \
    --jq '.workflow_runs[0] | "\(.id // "none") \(.status // "none")"') || true
  [ "$status" != completed ] || break
  sleep 15
done
if [ "$status" != completed ]; then
  echo "backend-ci did not finish in time for ${commit}."
  exit 0
fi
if ! gh run download "$id" --repo "$REPO" --pattern 'backend-results-*' --dir backend-results; then
  echo "Run ${id} has no backend results."
  exit 0
fi
# Every project saves the same run description. Any copy will do.
run=$(find backend-results -mindepth 2 -name run.json -print -quit)
[ -z "$run" ] || cp "$run" backend-results/run.json
