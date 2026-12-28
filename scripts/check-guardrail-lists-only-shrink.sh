#!/usr/bin/env bash
# Refuses new entries in the lists of known violations compared with the base ref (#574). The tests prove that each list equals
# what they find today; this script adds the half that needs history, so a violation cannot be excused by listing it.
#   architecture/known-violations.txt     no line may be added; a new reason or issue for the same violation is allowed
#   architecture/endpoint-access.txt      no endpoint may become or be added as "unreviewed"
#   architecture/known-product-gaps.txt   as the first, except for an artifact that the base ref does not have yet
# Usage: scripts/check-guardrail-lists-only-shrink.sh [base-ref]   (default: origin/main)
set -euo pipefail

base="${1:-origin/main}"
cd "$(git rev-parse --show-toplevel)"
failed=0

# Prints the entries of a list: the first two fields, without comments, spaces or reasons.
entries() { grep -v -e '^[[:space:]]*#' -e '^[[:space:]]*$' | awk -F'|' '{ gsub(/^[ \t]+|[ \t]+$/, "", $1); gsub(/^[ \t]+|[ \t]+$/, "", $2); print $1 " | " $2 }' | sort -u || true; }

added() {
  comm -13 <(git show "$base:$1" | entries) <(entries < "$1")
}

report() {
  [ -z "$2" ] && { echo "$1 did not grow compared with $base."; return; }
  echo "$1 must only shrink. Fix these instead of listing them:" >&2
  echo "$2" >&2
  failed=1
}

for file in architecture/known-violations.txt architecture/endpoint-access.txt architecture/known-product-gaps.txt; do
  [ -f "$file" ] || { echo "$file is missing; the guardrails need it." >&2; failed=1; continue; }
  if ! git cat-file -e "$base:$file" 2>/dev/null; then
    echo "$file does not exist on $base; this change introduces it."
    continue
  fi
  new="$(added "$file")"
  case "$file" in
    */endpoint-access.txt) new="$(grep ' | unreviewed$' <<<"$new" || true)" ;;
    */known-product-gaps.txt)
      kept=""
      while IFS= read -r line; do
        [ -z "$line" ] && continue
        id="$(awk -F' \\| ' '{ print tolower($2) }' <<<"$line")"
        if [[ "$line" == drift* ]] || [ -n "$(git ls-tree -r --name-only "$base" -- docs/product/model | grep "/$id\.md$" || true)" ]; then
          kept+="$line"$'\n'
        fi
      done <<<"$new"
      new="${kept%$'\n'}" ;;
  esac
  report "$file" "$new"
done

exit "$failed"
