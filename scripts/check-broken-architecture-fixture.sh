#!/usr/bin/env bash
# Builds each deliberately broken fixture (ADR-0024) and passes only if the build
# fails with every expected DMARCH rule ID. A passing build means the analyzers
# are not attached or not enforcing.
set -uo pipefail

fixtures=(
  "tests/architecture-fixtures/BrokenFixture/DomusMind.Modules.Broken.csproj|DMARCH001 DMARCH003 DMARCH005 DMARCH006"
  "tests/architecture-fixtures/BrokenContractsFixture/DomusMind.Modules.Broken.Contracts.csproj|DMARCH004"
  "tests/architecture-fixtures/BrokenReferenceFixture/Borrower/DomusMind.Modules.Borrower.csproj|DMARCH002"
)

for entry in "${fixtures[@]}"; do
  project="${entry%%|*}"
  read -r -a expected <<<"${entry##*|}"

  output=$(dotnet build "$project" --disable-build-servers -m:1 2>&1)
  status=$?

  if [ "$status" -eq 0 ]; then
    echo "$project built successfully; the architecture analyzers are not enforcing." >&2
    exit 1
  fi

  for rule in "${expected[@]}"; do
    if ! grep -q "error $rule" <<<"$output"; then
      echo "$project failed, but not with the expected rule $rule." >&2
      echo "$output" >&2
      exit 1
    fi
  done

  echo "$project failed with: ${expected[*]}"
done
