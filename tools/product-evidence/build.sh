#!/usr/bin/env bash
# Builds the Product Explorer with its evidence, and the coverage report of the current change, in product-evidence/.
#   build.sh <published-site-url> <changed-files.txt>
# It reads e2e-report/ and backend-results/. A source that did not run for this commit keeps its published results,
# and the report names the commit they belong to.
set -euo pipefail
site=${1%/}
changed=$2
here=$(dirname "$0")
mkdir -p product-evidence
if [ -n "$(ls -A product-evidence)" ]; then
  echo "product-evidence/ is not empty. Remove it first, so that old results are not reported as new." >&2
  exit 1
fi

options=()
[ ! -f e2e-report/results.json ] || options+=(--browser e2e-report/results.json)
[ ! -f backend-results/run.json ] || options+=(--backend backend-results)
[ ${#options[@]} -eq 0 ] || node "$here/evidence.mjs" product-evidence "${options[@]}"
for source in browser backend; do
  [ ! -f "product-evidence/tests-$source.json" ] || continue
  for name in "tests-$source" "evidence-$source"; do
    if published=$(curl --silent --fail "$site/model/evidence/$name.json") && jq --exit-status type <<< "$published" > /dev/null; then
      printf '%s\n' "$published" > "product-evidence/$name.json"
    fi
  done
done

prodshape() { npx --no-install prodshape "$@"; }
evidence=()
for source in browser backend; do
  [ ! -f "product-evidence/evidence-$source.json" ] || evidence+=(--evidence "product-evidence/evidence-$source.json")
done
prodshape --spec-version 0.5.0 evidence coverage "${evidence[@]}" --status active,draft --format json --output product-evidence/coverage.json
prodshape graph --format json > product-evidence/graph.json
prodshape citations coverage --format json > product-evidence/citations.json
node "$here/coverage.mjs" product-evidence "$changed" product-evidence/coverage.md
[ ${#evidence[@]} -eq 0 ] || evidence+=(--evidence-status active,draft)
prodshape --spec-version 0.5.0 graph --format html --product-name DomusMind --citations "${evidence[@]}"
