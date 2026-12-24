#!/usr/bin/env bash
# Builds the deliberately broken fixture (ADR-0024) and passes only if the build
# fails with every expected DMARCH rule ID. A passing build means the analyzers
# are not attached or not enforcing.
set -uo pipefail

project="tests/architecture-fixtures/BrokenFixture/DomusMind.Modules.Broken.csproj"
expected=(DMARCH001 DMARCH006)

output=$(dotnet build "$project" --disable-build-servers -m:1 2>&1)
status=$?

if [ "$status" -eq 0 ]; then
  echo "The broken fixture built successfully; the architecture analyzers are not enforcing." >&2
  exit 1
fi

for rule in "${expected[@]}"; do
  if ! grep -q "error $rule" <<<"$output"; then
    echo "The broken fixture failed, but not with the expected rule $rule." >&2
    echo "$output" >&2
    exit 1
  fi
done

echo "The broken fixture failed with: ${expected[*]}"
