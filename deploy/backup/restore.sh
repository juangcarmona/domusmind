#!/usr/bin/env bash
# Restores an installation from a restic repository, in the order that keeps removed content removed (ADR-0027):
#   1. the removal ledger        (keep newer or equal histories by default)
#   2. the DomusMind databases   (domusmind, agents)
#   3. the volumes               (Data Protection keys, documents)
#   4. the app starts and reconciles against the ledger; reads of removable content stay closed until it has finished
#
#   restore.sh --help
#
# The core and agents databases are replaced as a whole. Never restore the core databases with a cluster-level or
# point-in-time method: that would roll the ledger back with them.
. "$(dirname "${BASH_SOURCE[0]}")/lib.sh"

snapshot_id=latest
ledger_snapshot_id=latest
keep_ledger=false
replace_newer_ledger=false

usage() {
  cat <<'HELP'
Usage: restore.sh [--snapshot ID] [--ledger-snapshot ID] [--keep-ledger | --replace-newer-ledger] [--yes]

Keep a newer or equal running removal ledger by default. Restore the selected
ledger snapshot on a fresh host or when it contains the whole live history
and adds records. Stop if the histories diverge or cannot be compared.

  --keep-ledger           Use the readable live ledger without fetching a ledger snapshot.
  --replace-newer-ledger Replace a newer ledger after reporting how many records
                         will be lost and receiving separate confirmation.
  --yes                   Skip the general restore prompt only.
HELP
}

assume_yes=false
while [ $# -gt 0 ]; do
  case "$1" in
    --snapshot) snapshot_id="$2"; shift 2 ;;
    --ledger-snapshot) ledger_snapshot_id="$2"; shift 2 ;;
    --keep-ledger) keep_ledger=true; shift ;;
    --replace-newer-ledger) replace_newer_ledger=true; shift ;;
    --help|-h) usage; exit 0 ;;
    --yes) assume_yes=true; shift ;;
    *) echo "Unknown option: $1" >&2; exit 2 ;;
  esac
done

if [ "$keep_ledger" = true ] && [ "$replace_newer_ledger" = true ]; then
  echo "Choose either --keep-ledger or --replace-newer-ledger." >&2
  exit 2
fi

# Keep prompts separate from commands that may consume standard input (for example Compose).
exec {confirmation_input}<&0 </dev/null
load_config
exec {restore_lock}<"$DEPLOY_DIR"
flock -n "$restore_lock" || { log "Another backup or restore is running."; exit 1; }
check_storage restore

if [ "$assume_yes" != true ]; then
  echo "This replaces the DomusMind databases, the documents volume and the Data Protection keys volume."
  if [ -n "$family_dir" ]; then echo "Family files will be restored into $family_dir."; fi
  read -r -u "$confirmation_input" -p "Type 'restore' to continue: " answer
  [ "$answer" = restore ] || { echo "Cancelled."; exit 1; }
fi

work="$(mktemp -d "${BACKUP_STAGING:-${TMPDIR:-/tmp}}/domusmind-restore.XXXXXX")"
staged_database=""
cleanup() {
  if [ -n "$staged_database" ]; then
    psql_admin -c "DROP DATABASE IF EXISTS \"$staged_database\"" >/dev/null || \
      log "Could not remove temporary database $staged_database"
  fi
  rm -rf "$work"
}
trap cleanup EXIT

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
  load_dump "$database" "$dump"
}

load_dump() {
  local database="$1" dump="$2"
  pg sh -c 'pg_restore -U "$POSTGRES_USER" -d "$1" --exit-on-error' sh "$database" < "$dump"
}

read_ledger() {
  local database="$1"
  # Normalize timestamps and the member_id column absent from pre-amendment backups.
  pg sh -c 'psql -X -v ON_ERROR_STOP=1 -U "$POSTGRES_USER" -d "$1" -qAt' sh "$database" <<'SQL' | LC_ALL=C sort
SET TIME ZONE 'UTC';
SELECT jsonb_build_array(sequence, source_kind, source_id, reason_kind, removed_at, retired,
                         to_jsonb(records)->'member_id')
FROM removals.records;
SQL
}

read_live_ledger() {
  live_exists="$(psql_admin -c "SELECT EXISTS (SELECT FROM pg_database WHERE datname = '$LEDGER_DATABASE')")"
  live_initialized=false
  [ "$live_exists" = t ] || return 0
  # The packaged PostgreSQL initializer creates an empty database on a fresh host.
  local empty
  empty="$(pg sh -c 'psql -X -v ON_ERROR_STOP=1 -U "$POSTGRES_USER" -d "$1" -qAt' sh "$LEDGER_DATABASE" <<'SQL'
SELECT NOT EXISTS (
  SELECT FROM pg_namespace WHERE nspname = 'removals'
) AND NOT EXISTS (
  SELECT FROM pg_class WHERE relnamespace = 'public'::regnamespace
);
SQL
)"
  [ "$empty" = t ] && return 0
  read_ledger "$LEDGER_DATABASE"
  live_initialized=true
}

log "Fetching the backup"
fetch core "$snapshot_id" "$work/core"
manifest="$(find "$work/core" -name 'manifest.txt' -print -quit)"
[ -n "$manifest" ] || { log "The snapshot holds no core backup."; exit 1; }
core_dir="$(dirname "$manifest")"
family_hash="$(sed -n 's/^family_sha256=//p' "$manifest")"
if [ -n "$family_dir" ]; then
  [[ "$family_hash" =~ ^[0-9a-f]{64}$ ]] || { log "No valid family archive reference in this snapshot."; exit 1; }
  cat "$FAMILY_BACKUP_DIR/$family_hash.tar" > "$work/family.tar"
  (cd "$work" && printf '%s  family.tar\n' "$family_hash" | sha256sum --check)
elif [ -n "$family_hash" ]; then
  log "This snapshot requires the family files overlay."
  exit 1
fi
if [ "$keep_ledger" = false ]; then
  fetch ledger "$ledger_snapshot_id" "$work/ledger"
  ledger_dump="$(find "$work/ledger" -name "$LEDGER_DATABASE.dump" -print -quit)"
  [ -n "$ledger_dump" ] || { log "The snapshot holds no ledger dump."; exit 1; }
fi

log "Checking PostgreSQL and the removal ledger before stopping the application"
compose up -d --no-recreate --wait postgres >/dev/null
# Redirect the function in the current shell so it can also report database presence.
read_live_ledger > "$work/live.records"
replace_ledger=false
if [ "$keep_ledger" = true ]; then
  [ "$live_initialized" = true ] || { log "There is no initialized removal ledger to keep."; exit 1; }
else
  candidate_database="removals_restore_${BASHPID}_${RANDOM}"
  psql_admin -c "CREATE DATABASE \"$candidate_database\" OWNER \"${DATABASE_OWNER[$LEDGER_DATABASE]}\"" >/dev/null
  staged_database="$candidate_database"
  psql_admin -c "REVOKE CONNECT ON DATABASE \"$staged_database\" FROM PUBLIC" >/dev/null
  load_dump "$staged_database" "$ledger_dump"
  read_ledger "$staged_database" > "$work/backup.records"

  live_only="$(LC_ALL=C comm -23 "$work/live.records" "$work/backup.records" | wc -l)"
  backup_only="$(LC_ALL=C comm -13 "$work/live.records" "$work/backup.records" | wc -l)"
  if (( live_only > 0 && backup_only > 0 )); then
    log "Removal ledgers diverge ($live_only live-only and $backup_only backup-only records). Restore aborted to preserve both histories."
    exit 1
  elif (( live_only > 0 )); then
    if [ "$replace_newer_ledger" = true ]; then
      log "Removal records that will be lost: $live_only."
      printf 'Type replace-ledger to accept this loss: ' >&2
      read -r -u "$confirmation_input" answer && [ "$answer" = replace-ledger ] || { log "Ledger replacement cancelled."; exit 1; }
      replace_ledger=true
    fi
  elif (( backup_only > 0 )) || [ "$live_initialized" = false ]; then
    replace_ledger=true
  fi
fi

log "Stopping the application programs"
compose stop domusmind agents-host >/dev/null
if [ -n "$family_dir" ]; then check_storage restore; fi

# Detect a removal committed during preflight before writing any restored data.
original_exists="$live_exists"
original_initialized="$live_initialized"
read_live_ledger > "$work/stopped.records"
if [ "$original_exists:$original_initialized" != "$live_exists:$live_initialized" ] ||
   ! cmp -s "$work/live.records" "$work/stopped.records"; then
  log "The removal ledger changed during preflight. Run the restore again to compare the new state."
  exit 1
fi

# 1. Install the already validated ledger in one transaction, leaving the old one intact if renaming fails.
if [ "$replace_ledger" = true ]; then
  previous_database="${staged_database}_previous"
  rename_previous=()
  if [ "$live_exists" = t ]; then
    rename_previous=(-c "ALTER DATABASE \"$LEDGER_DATABASE\" RENAME TO \"$previous_database\"")
  fi
  psql_admin --single-transaction "${rename_previous[@]}" \
    -c "ALTER DATABASE \"$staged_database\" RENAME TO \"$LEDGER_DATABASE\"" >/dev/null
  staged_database=""
  if [ "$live_exists" = t ]; then
    psql_admin -c "DROP DATABASE \"$previous_database\"" >/dev/null
  fi
else
  log "Keeping the running removal ledger"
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

if [ -n "$family_dir" ]; then
  log "Restoring family files"
  docker run --rm -i --mount "$family_mount" "$HELPER_IMAGE" \
    sh -ec 'test -f /family/.domusmind-family-files && tar -C /family -xpf -' < "$work/family.tar"
fi

# 4. Start; the core reconciles against the ledger before it opens reads.
log "Starting the application programs"
compose up -d --wait domusmind agents-host
log "Restore finished. Check 'docker compose logs domusmind' for the removal reconciliation."
