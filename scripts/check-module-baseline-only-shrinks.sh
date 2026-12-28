#!/usr/bin/env bash
# Fails when architecture/modules-not-yet-moved.txt gains a line compared with the base ref (ADR-0024).
# The ArchitectureTests project checks the file equals the folders under DomusMind.Application/Features;
# this script adds the "only shrinks" half, which needs history.
# Usage: scripts/check-module-baseline-only-shrinks.sh [base-ref]   (default: origin/main)
set -euo pipefail
export LC_ALL=C # sort and comm must agree on the order

base="${1:-origin/main}"
file="architecture/modules-not-yet-moved.txt"

if ! git cat-file -e "$base:$file" 2>/dev/null; then
  echo "$file does not exist on $base; nothing to compare."
  exit 0
fi

normalise() { grep -v -e '^[[:space:]]*#' -e '^[[:space:]]*$' | sed 's/^[[:space:]]*//;s/[[:space:]]*$//' | sort -u; }

added=$(comm -13 <(git show "$base:$file" | normalise) <(normalise < "$file"))
if [ -n "$added" ]; then
  echo "The list of modules not yet moved must only shrink; these lines were added:" >&2
  echo "$added" >&2
  exit 1
fi

echo "The module baseline did not grow compared with $base."
