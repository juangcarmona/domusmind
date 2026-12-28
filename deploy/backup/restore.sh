#!/usr/bin/env bash
# Restores an installation from a restic repository, in the order that keeps removed content removed (ADR-0027):
#   1. the removal ledger        (skipped with --keep-ledger when the running ledger is newer than the backup)
#   2. the DomusMind databases   (domusmind, agents)
#   3. the volumes               (Data Protection keys, documents)
#   4. the app starts and reconciles against the ledger; reads of removable content stay closed until it has finished
#
#   restore.sh [--snapshot ID] [--ledger-snapshot ID] [--keep-ledger] [--yes]
#
# The core and agents databases are replaced as a whole. Never restore the core databases with a cluster-level or
# point-in-time method: that would roll the ledger back with them.
. "$(dirname "${BASH_SOURCE[0]}")/lib.sh"

snapshot_id=latest
ledger_snapshot_id=latest
keep_ledger=false
assume_yes=false
while [ $# -gt 0 ]; do
  case "$1" in
    --snapshot) snapshot_id="$2"; shift 2 ;;
    --ledger-snapshot) ledger_snapshot_id="$2"; shift 2 ;;
    --keep-ledger) keep_ledger=true; shift ;;
    --yes) assume_yes=true; shift ;;
    *) echo "Unknown option: $1" >&2; exit 2 ;;
  esac
done

load_config
require_volume_documents

if [ "$assume_yes" != true ]; then
  echo "This replaces the DomusMind databases, the documents volume and the Data Protection keys volume."
  read -r -p "Type 'restore' to continue: " answer
  [ "$answer" = restore ] || { echo "Cancelled."; exit 1; }
fi

work="$(mktemp -d "${BACKUP_STAGING:-${TMPDIR:-/tmp}}/domusmind-restore.XXXXXX")"
trap 'rm -rf "$work"' EXIT

fetch() {
  local tag="$1" id="$2" target="$3" selector=()
  [ "$id" = latest ] && selector=(latest --host "$BACKUP_HOST_TAG" --tag "$tag") || selector=("$id")
  restic restore "${selector[@]}" --target "$target"
}

recreate_database() {
  local database="$1" owner="${DATABASE_OWNER[$1]}"
  psql_admin -c "DROP DATABASE IF EXISTS \"$database\" WITH (FORCE)" \
             -c "CREATE DATABASE \"$database\" OWNER \"$owner\"" \
             -c "REVOKE CONNECT ON DATABASE \"$database\" FROM PUBLIC" \
             -c "GRANT CONNECT ON DATABASE \"$database\" TO \"$owner\"" >/dev/null
}

restore_database() {
  local database="$1" dump="$2"
  log "Restoring database $database"
  recreate_database "$database"
  pg sh -c 'pg_restore -U "$POSTGRES_USER" -d "$1" --exit-on-error' sh "$database" < "$dump"
}

log "Stopping the application programs"
compose stop domusmind agents-host >/dev/null
log "Starting PostgreSQL"
compose up -d --wait postgres >/dev/null

log "Fetching the backup"
fetch core "$snapshot_id" "$work/core"
core_dir="$(dirname "$(find "$work/core" -name 'manifest.txt' -print -quit)")"
[ -d "$core_dir" ] || { echo "The snapshot holds no core backup." >&2; exit 1; }

# 1. The ledger first.
if [ "$keep_ledger" = true ]; then
  log "Keeping the running removal ledger"
else
  fetch ledger "$ledger_snapshot_id" "$work/ledger"
  ledger_dump="$(find "$work/ledger" -name "$LEDGER_DATABASE.dump" -print -quit)"
  [ -n "$ledger_dump" ] || { echo "The snapshot holds no ledger dump." >&2; exit 1; }
  restore_database "$LEDGER_DATABASE" "$ledger_dump"
fi

# 2. The DomusMind databases.
for database in "${CORE_DATABASES[@]}"; do restore_database "$database" "$core_dir/$database.dump"; done

# 3. The volumes.
compose up --no-start domusmind agents-host >/dev/null
for key in "${VOLUMES[@]}"; do
  volume="$(volume_name "$key")"
  log "Restoring volume $key"
  docker run --rm -v "$volume:/volume" -v "$core_dir:/in:ro" "$HELPER_IMAGE" \
    sh -c 'find /volume -mindepth 1 -delete && tar -C /volume -xpf "/in/$1.tar"' sh "$key"
done

# 4. Start; the core reconciles against the ledger before it opens reads.
log "Starting the application programs"
compose up -d --wait domusmind agents-host
log "Restore finished. Check 'docker compose logs domusmind' for the removal reconciliation."
