#!/usr/bin/env bash
# BR-REMOVAL-SURVIVES-RESTORE: exercise the packaged backup and restore with disposable PostgreSQL.
set -Eeuo pipefail

root="$(cd "$(dirname "${BASH_SOURCE[0]}")/../.." && pwd)"
work="$(mktemp -d)"
export COMPOSE_PROJECT_NAME="dmledger$$"
export DOMUSMIND_DEPLOY_DIR="$work"
export DOMUSMIND_BACKUP_ENV="$work/backup.env"
compose() { (cd "$work" && docker compose "$@"); }
cleanup() {
  compose down --volumes >/dev/null 2>&1 || true
  rm -rf "$work"
}
trap cleanup EXIT

restic_bin="$(command -v restic || true)"
if [ -z "$restic_bin" ]; then
  restic_container="$(docker create restic/restic:0.18.1)"
  docker cp "$restic_container:/usr/bin/restic" "$work/restic" || { docker rm "$restic_container"; exit 1; }
  docker rm "$restic_container" >/dev/null
  restic_bin="$work/restic"
fi

cat > "$DOMUSMIND_BACKUP_ENV" <<ENV
RESTIC_REPOSITORY=$work/repository
RESTIC_PASSWORD=$(openssl rand -hex 24)
RESTIC_BIN=$restic_bin
BACKUP_STAGING=$work
ENV
chmod 600 "$DOMUSMIND_BACKUP_ENV"

cat > "$work/compose.yml" <<'YAML'
services:
  postgres:
    image: postgres:17-alpine
    environment:
      POSTGRES_USER: postgres
      POSTGRES_PASSWORD: synthetic
    healthcheck:
      test: ["CMD", "pg_isready", "-h", "127.0.0.1"]
      interval: 1s
  domusmind:
    image: alpine:3
    command: ["sleep", "infinity"]
    stop_grace_period: 1s
    volumes:
      - documents:/documents
      - data_protection_keys:/keys
  agents-host:
    image: alpine:3
    command: ["sleep", "infinity"]
    stop_grace_period: 1s
volumes:
  documents:
  data_protection_keys:
YAML

sql() { compose exec -T postgres psql -X -v ON_ERROR_STOP=1 -U postgres -d "$@"; }
backup() { "$root/deploy/backup/backup.sh" "$@"; }
restore() { "$root/deploy/backup/restore.sh" --yes "$@"; }
records() { sql removals -qAtc "SELECT string_agg(source_id, ',' ORDER BY sequence) FROM removals.records"; }
expect_records() {
  local actual
  actual="$(records)"
  [[ "$actual" == "$1" ]] || { echo "Expected ledger $1, got $actual" >&2; exit 1; }
}
append() {
  sql removals -q -c "INSERT INTO removals.records (source_kind, source_id, reason_kind, removed_at, retired) VALUES ('documents', '$1', 'deleted', now(), true)"
}

compose up -d --wait
create_roles() {
  sql postgres <<'SQL'
CREATE ROLE domusmind_core;
CREATE ROLE domusmind_agents;
CREATE ROLE domusmind_removals;
SQL
}
create_roles
sql postgres <<'SQL'
CREATE DATABASE domusmind OWNER domusmind_core;
CREATE DATABASE agents OWNER domusmind_agents;
CREATE DATABASE removals OWNER domusmind_removals;
SQL
sql removals <<'SQL'
CREATE SCHEMA removals;
CREATE TABLE removals.records (
  sequence bigint GENERATED ALWAYS AS IDENTITY PRIMARY KEY,
  source_kind text NOT NULL,
  source_id text NOT NULL,
  reason_kind text NOT NULL,
  removed_at timestamptz NOT NULL,
  retired boolean NOT NULL,
  member_id text
);
SQL
append before
backup init

backup run
append after
restore
expect_records before,after

database_oid() { sql postgres -qAtc "SELECT oid FROM pg_database WHERE datname = '$1'"; }
ledger_oid="$(database_oid removals)"
core_oid="$(database_oid domusmind)"
if restore --replace-newer-ledger </dev/null > "$work/refused" 2>&1; then
  echo "Replacement succeeded without separate confirmation" >&2
  exit 1
fi
grep -Fq 'Removal records that will be lost: 1.' "$work/refused"
[[ "$(database_oid domusmind)" == "$core_oid" ]]
[[ "$(database_oid removals)" == "$ledger_oid" ]]

restore --keep-ledger --ledger-snapshot unused
expect_records before,after
[[ "$(database_oid removals)" == "$ledger_oid" ]]

printf '%s\n' replace-ledger | restore --replace-newer-ledger
expect_records before
[[ "$(database_oid removals)" != "$ledger_oid" ]]

ledger_oid="$(database_oid removals)"
restore
expect_records before
[[ "$(database_oid removals)" == "$ledger_oid" ]]

append later
backup ledger
sql removals -q -c "DELETE FROM removals.records WHERE source_id = 'later'"
restore
expect_records before,later

# Same sequence range, distinct record. Never resolve a fork by trusting the watermark.
sql removals -q -c "UPDATE removals.records SET source_id = 'different' WHERE source_id = 'later'"
core_oid="$(database_oid domusmind)"
ledger_oid="$(database_oid removals)"
if restore --replace-newer-ledger > "$work/divergent" 2>&1; then
  echo "Restore accepted divergent ledger histories" >&2
  exit 1
fi
grep -Fq 'Removal ledgers diverge' "$work/divergent"
expect_records before,different
[[ "$(database_oid domusmind)" == "$core_oid" && "$(database_oid removals)" == "$ledger_oid" ]]
[[ -n "$(compose ps --status running -q domusmind)" ]]

sql removals -q -c "ALTER TABLE removals.records RENAME TO inaccessible_records"
if restore > "$work/unreadable" 2>&1; then
  echo "Restore accepted an unreadable live ledger" >&2
  exit 1
fi
[[ "$(database_oid domusmind)" == "$core_oid" && "$(database_oid removals)" == "$ledger_oid" ]]
[[ -n "$(compose ps --status running -q domusmind)" ]]
sql removals -qAtc 'SELECT count(*) FROM removals.inaccessible_records' | grep -qx 2

sql postgres -q -c 'DROP DATABASE removals'
restore
expect_records before,later
echo "Passed: newer, equal, older, divergent, unreadable and missing live ledgers."

# ADR-0030: an overlay passed only to up must never yield a partial core snapshot.
export DOMUSMIND_FAMILY_FILES_DIR="$work/files"
mkdir -m 700 "$work/files" "$work/copies"
touch "$work/files/.domusmind-family-files"
echo "FAMILY_BACKUP_DIR=$work/copies" >> "$DOMUSMIND_BACKUP_ENV"
overlay="$root/deploy/docker-compose.family-files.yml"
compose -f compose.yml -f "$overlay" up -d --wait domusmind
if backup run; then
  echo "Backup accepted a running overlay missing from the backup configuration" >&2
  exit 1
fi
export COMPOSE_FILE="compose.yml:$overlay"
mkdir "$work/files/common"
echo original > "$work/files/common/note.txt"
echo location > "$work/files/.domusmind-family-files-path.json"
compose exec -T domusmind sh -c 'echo key > /keys/key; echo private > /documents/state'
for db in domusmind agents; do
  sql "$db" -c "CREATE TABLE fixture (value text); INSERT INTO fixture VALUES ('$db')"
done
rm "$work/files/.domusmind-family-files"
if backup run; then
  echo "Backup accepted a missing mount marker" >&2
  exit 1
fi
touch "$work/files/.domusmind-family-files"
backup run
[[ -n "$(compose ps --status running -q domusmind)" ]]
archive="$(find "$work/copies" -name '*.tar' -print -quit)"
tar -xOf "$archive" ./common/note.txt | grep -qx original
mv "$work/files" "$work/old-files"
mkdir -m 700 "$work/files"
touch "$work/files/.domusmind-family-files"
mv "$archive" "$work/saved"
if restore; then
  echo "Restore accepted a missing family archive" >&2
  exit 1
fi
mv "$work/saved" "$archive"
printf corrupt >> "$archive"
if restore; then
  echo "Restore accepted a damaged family archive" >&2
  exit 1
fi
truncate -s -7 "$archive"
[[ -n "$(compose ps --status running -q domusmind)" ]]
append removed
backup ledger
compose down --volumes
compose up -d --wait postgres
create_roles
restore
expect_records before,later,removed
for db in domusmind agents; do
  sql "$db" -qAtc 'SELECT value FROM fixture' | grep -qx "$db"
done
compose exec -T domusmind cat /keys/key | grep -qx key
compose exec -T domusmind cat /documents/state | grep -qx private
cmp "$work/old-files/common/note.txt" "$work/files/common/note.txt"
cmp "$work/old-files/.domusmind-family-files-path.json" "$work/files/.domusmind-family-files-path.json"
echo "Passed: family files, private state, keys, both databases and the newer ledger."
