#!/usr/bin/env bash
# Deploy an already qualified pair of published images to an existing Compose installation.
set -Eeuo pipefail
umask 077

if (( $# < 7 )) || [[ $5 != -- ]]; then
    echo "Usage: verified-deploy.sh <commit> <core-digest-ref> <agents-digest-ref> <HTTPS-ping-url> -- <compose-options>" >&2
    exit 2
fi
commit=$1
core_ref=$2
agents_ref=$3
readiness_url=$4
shift 5

if [[ ! $commit =~ ^[0-9a-f]{40}$ || $readiness_url != https://* ]]; then
    echo "Supply a full commit and the installation's HTTPS readiness URL." >&2
    exit 2
fi
for ref in "$core_ref" "$agents_ref"; do
    if [[ ! $ref =~ ^[a-z0-9][a-z0-9./:_-]*@sha256:[0-9a-f]{64}$ ]]; then
        echo "Supply both image references by digest." >&2
        exit 2
    fi
done
if [[ $core_ref == "$agents_ref" ]]; then
    echo "Supply distinct core and agents images." >&2
    exit 2
fi

compose=(docker compose "$@")
pin_file="$PWD/verified-images.yml"
exec 9>"$PWD/.verified-deploy.lock"
if ! flock -n 9; then
    echo "A deployment is already running for this installation." >&2
    exit 1
fi

for ref in "$core_ref" "$agents_ref"; do
    docker pull "$ref"
    revision=$(docker image inspect --format '{{index .Config.Labels "org.opencontainers.image.revision"}}' "$ref")
    if [[ $revision != "$commit" ]]; then
        echo "An image revision does not match the qualified commit." >&2
        exit 1
    fi
done

staged=$(mktemp "$PWD/.verified-images.XXXXXX")
trap 'if [[ -f $staged ]]; then unlink -- "$staged"; fi' EXIT
cat > "$staged" <<PINS
services:
  domusmind:
    image: "$core_ref"
  agents-host:
    image: "$agents_ref"
PINS
"${compose[@]}" -f "$staged" config --quiet
mv -T -- "$staged" "$pin_file"

# A failed update can have migrated the database. Leave the attempted pins and exit
# non-zero so operators can inspect the failure or apply a corrected forward update.
"${compose[@]}" -f "$pin_file" up -d --no-deps --wait --wait-timeout 180 domusmind agents-host
verify_runtime() {
    local service=$1 ref=$2 container expected actual
    container=$("${compose[@]}" -f "$pin_file" ps -q "$service")
    expected=$(docker image inspect --format '{{.Id}}' "$ref")
    actual=$(docker inspect --format '{{.Image}} {{.State.Health.Status}}' "$container")
    if [[ $actual != "$expected healthy" ]]; then
        echo "The $service service is not healthy with the pinned image." >&2
        return 1
    fi
}
verify_runtime domusmind "$core_ref"
verify_runtime agents-host "$agents_ref"
status=$(curl --silent --show-error --output /dev/null --write-out '%{http_code}' --max-time 20 --proto '=https' "$readiness_url")
if [[ $status != 200 ]]; then
    echo "The public readiness endpoint returned HTTP $status." >&2
    exit 1
fi
printf 'Deployment healthy at commit %s.\n' "$commit"
