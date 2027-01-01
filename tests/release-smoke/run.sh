#!/usr/bin/env bash
# Release smoke test: install from the packaged deploy files with images built from this checkout, check health, back up,
# wipe every volume, restore, and check health and state again. Uses only synthetic data, a local restic repository and
# disposable Docker resources named after this run; it never touches another project's containers, images or volumes.
#
#   tests/release-smoke/run.sh [--skip-build]
#
# Needs: docker with the Compose plugin, curl, openssl, python3. restic is taken from PATH, or extracted from the
# restic/restic image when it is not installed.
set -Eeuo pipefail

root="$(cd "$(dirname "${BASH_SOURCE[0]}")/../.." && pwd)"
run_id="dmrel$$"
work="$(mktemp -d "${TMPDIR:-/tmp}/domusmind-release-smoke.XXXXXX")"
install_dir="$work/install"
repository="$work/repository"
export COMPOSE_PROJECT_NAME="$run_id"
core_image="localhost/$run_id/domusmind:smoke"
agents_image="localhost/$run_id/domusmind-agents:smoke"
origin_host="household.example.test"
skip_build=false
[ "${1:-}" = "--skip-build" ] && skip_build=true

log() { printf '[smoke] %s\n' "$*" >&2; }
fail() { printf '[smoke] FAILED: %s\n' "$*" >&2; exit 1; }
compose() { (cd "$install_dir" && docker compose "$@"); }

cleanup() {
  status=$?
  if [ "$status" -ne 0 ] && [ -d "$install_dir" ]; then
    compose ps --all >&2 || true
    compose logs --no-color --tail 60 >&2 || true
  fi
  if [ -n "${SMOKE_KEEP:-}" ]; then echo "[smoke] kept: $install_dir (project $run_id)" >&2; exit "$status"; fi
  [ -d "$install_dir" ] && compose down --volumes --remove-orphans >/dev/null 2>&1 || true
  if [ -d "$work/family" ]; then
    docker run --rm -v "$work/family:/family" alpine:3 rm -rf /family/data /family/previous
  fi
  docker image rm "$core_image" "$agents_image" >/dev/null 2>&1 || true
  rm -rf "$work"
  exit "$status"
}
trap cleanup EXIT

# ── Images from this checkout ────────────────────────────────────────────────
if [ "$skip_build" = false ]; then
  log "Building the core and agents images"
  docker build -q -f "$root/src/backend/DomusMind.Api/Dockerfile" -t "$core_image" "$root" >/dev/null
  docker build -q -f "$root/src/backend/DomusMind.Agents.Host/Dockerfile" -t "$agents_image" "$root" >/dev/null
else
  : "${SMOKE_CORE_IMAGE:?--skip-build needs SMOKE_CORE_IMAGE and SMOKE_AGENTS_IMAGE}"
  : "${SMOKE_AGENTS_IMAGE:?--skip-build needs SMOKE_CORE_IMAGE and SMOKE_AGENTS_IMAGE}"
  docker tag "$SMOKE_CORE_IMAGE" "$core_image"
  docker tag "$SMOKE_AGENTS_IMAGE" "$agents_image"
fi

# ── restic ───────────────────────────────────────────────────────────────────
if command -v restic >/dev/null; then
  restic_bin="$(command -v restic)"
else
  log "restic is not installed; extracting it from the restic/restic image"
  container="$(docker create restic/restic:0.18.1)"
  docker cp "$container:/usr/bin/restic" "$work/restic"
  docker rm "$container" >/dev/null
  restic_bin="$work/restic"
fi

# ── Install from the packaged files ──────────────────────────────────────────
"$root/scripts/package-deploy.sh" "$install_dir"
chmod 755 "$install_dir"  # the PostgreSQL container's user must be able to read postgres/10-init.sh
port="$(python3 -c 'import socket; s=socket.socket(); s.bind(("127.0.0.1",0)); print(s.getsockname()[1])')"
subnet_prefix="172.29.$((RANDOM % 100 + 100))"
subnet="$subnet_prefix.0/24"
secret() { openssl rand -hex "${1:-24}"; }
setup_token="$(secret 32)"
cat > "$install_dir/.env" <<ENV
COMPOSE_FILE=docker-compose.yml:docker-compose.external-interpreter.yml
IMAGE_REGISTRY=localhost
IMAGE_OWNER=$run_id
VERSION=smoke
DB_USER=postgres
DB_PASSWORD=$(secret)
DB_CORE_PASSWORD=$(secret)
DB_AGENTS_PASSWORD=$(secret)
DB_REMOVALS_PASSWORD=$(secret)
IDENTITY_AUTHORITY=https://identity.example.invalid/realms/smoke
IDENTITY_CLIENT_ID=release-smoke-fixture
IDENTITY_CLIENT_SECRET=$(secret)
DOMUSMIND_ORIGIN=https://$origin_host
IDENTITY_SETUP_TOKEN=$setup_token
JWT_SECRET=$(secret 32)
AGENTS_CLIENT_SECRET=$(secret)
AGENTS_WORK_TOKEN_KEY=$(secret 32)
MODEL_ENDPOINT_BASE_URL=http://127.0.0.1:9/v1
REVERSE_PROXY_ALLOWED_HOSTS=$origin_host
APP_PORT=$port
DOMUSMIND_SUBNET=$subnet
DOMUSMIND_GATEWAY=$subnet_prefix.1
AGENTS_HOST_ADDRESS=$subnet_prefix.10
REVERSE_PROXY_KNOWN_IP_NETWORKS=
ENV
chmod 600 "$install_dir/.env"
cat > "$install_dir/backup/backup.env" <<ENV
RESTIC_REPOSITORY=$repository
RESTIC_PASSWORD=$(secret)
RESTIC_BIN=$restic_bin
BACKUP_STAGING=$work
ENV
chmod 600 "$install_dir/backup/backup.env"

# ── Checks ───────────────────────────────────────────────────────────────────
base="http://127.0.0.1:$port"
call() { curl --silent --show-error --max-time 15 -H 'X-Forwarded-Proto: https' -H "X-Forwarded-Host: $origin_host" "$@"; }

wait_healthy() {
  for service in postgres domusmind agents-host; do
    for _ in $(seq 1 60); do
      id="$(compose ps --quiet "$service")"
      [ -n "$id" ] && [ "$(docker inspect --format '{{.State.Health.Status}}' "$id")" = healthy ] && continue 2
      sleep 3
    done
    fail "$service did not become healthy"
  done
  [[ "$(call --fail "$base/api/system/ping")" == *'"ok"'* ]] || fail "ping did not answer ok"
}

psql_in() { # database, sql
  compose exec -T postgres sh -c 'psql -U "$POSTGRES_USER" -d "$1" -qAt -c "$2"' sh "$1" "$2"
}

volume_fingerprint() { # compose volume key
  local volume
  volume="$(docker volume ls -q --filter "label=com.docker.compose.project=$run_id" --filter "label=com.docker.compose.volume=$1")"
  docker run --rm -v "$volume:/v:ro" alpine:3 sh -c '
    cd /v
    find . -type f ! -path "$1" -exec sha256sum {} + | sort -k2
    find . -type f ! -path "$1" -exec stat -c "%n %a %u" {} + | sort
  ' sh "${2:-}"
}

log "A missing required value is refused by name"
missing="$(DB_CORE_PASSWORD= compose config 2>&1 || true)"
[[ "$missing" == *DB_CORE_PASSWORD* ]] || fail "compose config did not name the missing DB_CORE_PASSWORD"

log "Starting the stack from a fresh install"
compose up -d --wait --wait-timeout 240
wait_healthy

log "Databases and roles exist; module schemas were created by migrations"
for database in domusmind agents removals; do
  [ "$(psql_in postgres "SELECT count(*) FROM pg_database WHERE datname='$database'")" = 1 ] || fail "database $database is missing"
done
[ "$(psql_in domusmind "SELECT count(*) FROM pg_extension WHERE extname='vector'")" = 1 ] || fail "the vector extension is missing"
schemas="$(psql_in domusmind "SELECT count(*) FROM information_schema.schemata WHERE schema_name IN ('tasks','lists','knowledge','platform')")"
if compose exec -T postgres psql -U domusmind_agents -d domusmind -qAt -c 'SELECT 1' >/dev/null 2>&1; then
  fail "the agents role can connect to the core database"
fi
[ "$schemas" -ge 3 ] || fail "module schemas were not created (found $schemas)"
[ "$(psql_in agents "SELECT count(*) FROM \"__EFMigrationsHistory\"")" -ge 1 ] || fail "the agents database was not migrated"
[ "$(psql_in removals "SELECT count(*) FROM removals.\"__EFMigrationsHistory\"")" -ge 1 ] || fail "the removals database was not migrated"

log "The agents host reaches the core through the Production origin boundary"
for attempt in {1..15}; do
  core_log="$(compose logs --no-color domusmind 2>&1)"
  [[ "$core_log" == *"Request ExchangeAgentToken.Command completed: success"* ]] && break
  sleep 1
done
[[ "$core_log" == *"Request ExchangeAgentToken.Command completed: success"* ]] \
  || fail "the core did not accept the agents host token exchange"
code="$(call --output /dev/null --write-out '%{http_code}' -X POST -H 'Content-Type: application/json' \
  -d '{"clientId":"agents-host","clientSecret":"wrong"}' "$base/api/agent/token")"
[ "$code" = 401 ] || [ "$code" = 403 ] || fail "the agent token route answered $code instead of refusing a wrong secret"

log "Another container on the network cannot present itself as the public origin"
spoofed="$(docker run --rm --network "${run_id}_default" alpine:3 sh -c \
  'wget -q -S -O /dev/null --header "X-Forwarded-Proto: https" --header "X-Forwarded-Host: $1" http://domusmind:8080/api/setup/status 2>&1 || true' sh "$origin_host")"
[[ "$spoofed" == *"421"* ]] || fail "a container other than the agents host was trusted for forwarded headers: $spoofed"

log "Creating synthetic state"
# The Production boundary wants the exact origin and an antiforgery token; its cookie is Secure, so it is passed by hand.
csrf_response="$(call --include "$base/api/session/csrf")"
csrf_token="$(sed -n 's/.*"token":"\([^"]*\)".*/\1/p' <<<"$csrf_response")"
csrf_cookie="$(sed -n 's/^[Ss]et-[Cc]ookie: \([^;]*\);.*/\1/p' <<<"$csrf_response" | paste -sd';' - | sed 's/;/; /g')"
[ -n "$csrf_token" ] && [ -n "$csrf_cookie" ] || fail "could not obtain an antiforgery token"
code="$(call --output /dev/null --write-out '%{http_code}' -X POST -H 'Content-Type: application/json' \
  -H "Origin: https://$origin_host" -H "X-CSRF-TOKEN: $csrf_token" -H "Cookie: $csrf_cookie" -H "X-Setup-Token: $setup_token" \
  -d '{"email":"owner@example.test"}' "$base/api/setup/initialize")"
[ "$code" = 201 ] || fail "setup initialize answered $code"
[[ "$(call --fail "$base/api/setup/status")" == *'"isInitialized":true'* ]] || fail "setup status is not initialised"
psql_in removals "INSERT INTO removals.records (source_kind, source_id, reason_kind, removed_at, retired) VALUES ('document','smoke-record','deleted', now(), false)" >/dev/null
psql_in removals "INSERT INTO removals.records (source_kind, source_id, reason_kind, removed_at, retired) VALUES ('documents','$(cat /proc/sys/kernel/random/uuid)','deleted', now(), true)" >/dev/null
seed_document() {
  removed_document="$(cat /proc/sys/kernel/random/uuid)"
  removed_document_family="$(cat /proc/sys/kernel/random/uuid)"
  deletion_marker="./.deletions/${removed_document_family//-/}-${removed_document//-/}.deleted.json"
  psql_in domusmind "INSERT INTO documents.household_documents
    (id, creation_request_id, family_id, owner_id, title, provenance, external_url, updated_at_utc,
     version, is_family_document, share_with_whole_family)
    VALUES ('$removed_document', gen_random_uuid(), '$removed_document_family', gen_random_uuid(), 'Synthetic contract',
            'Smoke fixture', 'https://example.test/contract', now(), 0, true, true)" >/dev/null
}
seed_document
docs_volume="$(docker volume ls -q --filter "label=com.docker.compose.project=$run_id" --filter "label=com.docker.compose.volume=documents")"
docker run --rm -v "$docs_volume:/v" alpine:3 sh -c 'mkdir -m 700 /v/synthetic-household && echo SMOKE-MARKER-DOCUMENT > /v/synthetic-household/note.txt && chmod 600 /v/synthetic-household/note.txt && chown -R 1000:1000 /v/synthetic-household'
documents_before="$(volume_fingerprint documents)"
keys_before="$(volume_fingerprint data_protection_keys)"
[ -n "$keys_before" ] || fail "no Data Protection keys were written"
tables_before="$(psql_in domusmind "SELECT count(*) FROM information_schema.tables WHERE table_schema NOT IN ('pg_catalog','information_schema')")"

log "Backing up (restic init, then a full run)"
"$install_dir/backup/backup.sh" init
"$install_dir/backup/backup.sh" run
"$install_dir/backup/backup.sh" ledger
"$install_dir/backup/backup.sh" verify
snapshots="$("$restic_bin" -r "$repository" --password-file <(grep '^RESTIC_PASSWORD=' "$install_dir/backup/backup.env" | cut -d= -f2-) snapshots --json)"
echo "$snapshots" | python3 -c 'import json,sys; s=json.load(sys.stdin); tags=sorted(t for x in s for t in x["tags"]); assert tags.count("core")==1 and tags.count("ledger")==2, tags'
if grep -rl SMOKE-MARKER-DOCUMENT "$repository" >/dev/null 2>&1; then fail "plaintext was found in the backup repository"; fi

# BR-REMOVAL-SURVIVES-RESTORE: an older core backup contains the document before deletion.
log "A newer live removal survives restoring an older ledger snapshot"
remove_document() {
  psql_in removals "INSERT INTO removals.records (source_kind, source_id, reason_kind, removed_at, retired)
    VALUES ('documents','$removed_document','deleted', now(), true)" >/dev/null
  psql_in domusmind "UPDATE documents.household_documents SET deleted_at_utc = now() WHERE id = '$removed_document'" >/dev/null
}
remove_document
"$install_dir/backup/restore.sh" --yes
wait_healthy
assert_document_removed() {
  [ "$(psql_in removals "SELECT count(*) FROM removals.records WHERE source_id='$removed_document'")" = 1 ] \
    || fail "restore replaced a newer live removal ledger"
  [ "$(psql_in domusmind "SELECT count(*) FROM documents.household_documents WHERE id='$removed_document' AND deleted_at_utc IS NOT NULL")" = 1 ] \
    || fail "reconciliation did not delete the document from the restored core"
  docker run --rm -v "$docs_volume:/v:ro" alpine:3 test -f "/v/$deletion_marker" \
    || fail "reconciliation did not recreate the document deletion marker"
}
assert_document_removed

# A replacement host uses the latest separate ledger snapshot.
"$install_dir/backup/backup.sh" ledger

log "Wiping every container and volume"
compose down --volumes --remove-orphans
[ -z "$(docker volume ls -q --filter "label=com.docker.compose.project=$run_id")" ] || fail "volumes survived the wipe"

log "Restoring"
"$install_dir/backup/restore.sh" --yes
wait_healthy

log "Checking the restored state"
[[ "$(call --fail "$base/api/setup/status")" == *'"isInitialized":true'* ]] || fail "the household is not initialised after the restore"
[ "$(psql_in removals "SELECT count(*) FROM removals.records WHERE source_id='smoke-record'")" = 1 ] || fail "the ledger record did not survive"
assert_document_removed
[[ "$(compose logs domusmind 2>&1)" == *"Documents reconciled with the removal ledger"* ]] || fail "Documents did not reconcile against the ledger after the restore"
[ "$(psql_in domusmind "SELECT count(*) FROM information_schema.tables WHERE table_schema NOT IN ('pg_catalog','information_schema')")" = "$tables_before" ] \
  || fail "the core database has a different set of tables"
[ "$(volume_fingerprint documents "$deletion_marker")" = "$documents_before" ] || fail "the documents volume differs after the restore"
[ "$(volume_fingerprint data_protection_keys)" = "$keys_before" ] || fail "the Data Protection keys differ after the restore"

# ADR-0030: use the same packaged stack with the family overlay and a new document.
log "Restoring family files with a newer live removal"
mkdir -m 700 "$work/family" "$work/copies"
export DOMUSMIND_FAMILY_FILES_DIR="$work/family/data"
sed -i '/^COMPOSE_FILE=/s/$/:docker-compose.family-files.yml/' "$install_dir/.env"
echo "FAMILY_BACKUP_DIR=$work/copies" >> "$install_dir/backup/backup.env"
prepare_family_root() {
  docker run --rm -v "$work/family:/family" alpine:3 sh -ec '
    mkdir -m 700 /family/data
    touch /family/data/.domusmind-family-files
    chown -R 1000:1000 /family/data'
}
prepare_family_root
compose up -d --wait domusmind agents-host
wait_healthy
seed_document
compose exec -T domusmind sh -ec 'echo family > /var/lib/domusmind/family-files/input/note.txt'
"$install_dir/backup/backup.sh" run
remove_document
compose stop domusmind agents-host
mv "$work/family/data" "$work/family/previous"
prepare_family_root
"$install_dir/backup/restore.sh" --yes
wait_healthy
assert_document_removed
compose exec -T domusmind cat /var/lib/domusmind/family-files/input/note.txt | grep -qx family
log "Passed: volume and family filesystem restores with removal reconciliation."
