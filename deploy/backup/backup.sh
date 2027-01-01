#!/usr/bin/env bash
# Encrypted, versioned backup of a DomusMind installation with restic.
#
#   backup.sh init     create the restic repository (once)
#   backup.sh run      full backup: volumes, the core and agents databases, then the removal ledger
#   backup.sh ledger   ledger only; cheap, run it often (the ledger must never be older than the data it protects)
#   backup.sh verify   check the repository
#
# The core snapshot (tag "core") holds the two logical database dumps, the Data Protection keys volume and the documents
# volume. The removal ledger is its own snapshot (tag "ledger"): it is restored first and on its own (ADR-0027).
# ADR-0030: the manifest links the plaintext family archive to the encrypted core snapshot.
. "$(dirname "${BASH_SOURCE[0]}")/lib.sh"

KEEP_DAILY="${KEEP_DAILY:-7}"
KEEP_WEEKLY="${KEEP_WEEKLY:-4}"
KEEP_MONTHLY="${KEEP_MONTHLY:-12}"
LEDGER_KEEP_LAST="${LEDGER_KEEP_LAST:-96}"

stage=""
pending=""
restart=()
cleanup() {
  [ -z "$pending" ] || rm -f "$pending"
  [ -z "$stage" ] || rm -rf "$stage"
  if (( ${#restart[@]} )); then compose start "${restart[@]}"; fi
}
trap cleanup EXIT

dump_database() {
  local database="$1" target="$2"
  log "Dumping database $database"
  pg sh -c 'pg_dump -U "$POSTGRES_USER" -Fc --exclude-table-data=public.telegram_recent_messages --exclude-table-data=public.telegram_memory_notices "$1"' sh "$database" > "$target"
  [ -s "$target" ] || { echo "The dump of $database is empty." >&2; exit 1; }
}

archive_volume() {
  local key="$1" target="$2" volume
  volume="$(volume_name "$key")"
  log "Archiving volume $key"
  docker run --rm -v "$volume:/volume:ro" -v "$target:/out" "$HELPER_IMAGE" \
    tar -C /volume -cpf "/out/$key.tar" .
}

archive_family() {
  log "Archiving family files"
  pending="$(mktemp "$FAMILY_BACKUP_DIR/.family.XXXXXXXX")"
  docker run --rm --mount "$family_mount,readonly" "$HELPER_IMAGE" \
    sh -ec 'test -f /family/.domusmind-family-files && tar -C /family -cpf - .' > "$pending"
  family_hash="$(sha256sum < "$pending" | cut -d' ' -f1)"
  mv -T "$pending" "$FAMILY_BACKUP_DIR/$family_hash.tar"
  pending=""
}

snapshot() {
  local tag="$1" path="$2"
  restic backup --host "$BACKUP_HOST_TAG" --tag "$tag" --one-file-system "$path"
}

mode="${1:-run}"
case "$mode" in
  init)
    load_config
    restic init
    ;;
  verify)
    load_config
    restic check
    ;;
  run|ledger)
    load_config
    if [ "$mode" = run ]; then
      exec {backup_lock}<"$DEPLOY_DIR"
      flock -n "$backup_lock" || { log "Another backup or restore is running."; exit 1; }
      check_storage run
    fi
    running="$(compose ps --status running --quiet postgres)"
    [ -n "$running" ] || { echo "The postgres service is not running." >&2; exit 1; }
    stage="$(mktemp -d "${BACKUP_STAGING:-${TMPDIR:-/tmp}}/domusmind-backup.XXXXXX")"
    mkdir -m 700 "$stage/core" "$stage/ledger"
    if [ "$mode" = run ]; then
      services="$(compose ps --status running --services domusmind agents-host)"
      if [ -n "$services" ]; then
        mapfile -t restart <<< "$services"
        compose stop "${restart[@]}"
      fi
      family_hash=""
      if [ -n "$family_dir" ]; then archive_family; fi
      for key in "${VOLUMES[@]}"; do archive_volume "$key" "$stage/core"; done
      for database in "${CORE_DATABASES[@]}"; do dump_database "$database" "$stage/core/$database.dump"; done
      {
        echo "created_at=$(date -u +%Y-%m-%dT%H:%M:%SZ)"
        if [ -n "$family_hash" ]; then echo "family_sha256=$family_hash"; fi
        echo "images=$(compose images domusmind agents-host --format json 2>/dev/null | tr -d '\n' || true)"
        (cd "$stage/core" && sha256sum ./*)
      } > "$stage/core/manifest.txt"
    fi
    dump_database "$LEDGER_DATABASE" "$stage/ledger/$LEDGER_DATABASE.dump"
    if (( ${#restart[@]} )); then
      compose start "${restart[@]}"
      restart=()
    fi
    [ "$mode" = ledger ] || snapshot core "$stage/core"
    snapshot ledger "$stage/ledger"
    log "Applying retention"
    if [ "$mode" = run ]; then
      restic forget --host "$BACKUP_HOST_TAG" --tag core --group-by host,tags \
        --keep-daily "$KEEP_DAILY" --keep-weekly "$KEEP_WEEKLY" --keep-monthly "$KEEP_MONTHLY"
    fi
    restic forget --host "$BACKUP_HOST_TAG" --tag ledger --group-by host,tags --keep-last "$LEDGER_KEEP_LAST" --prune
    log "Backup finished"
    ;;
  *)
    echo "Usage: backup.sh init|run|ledger|verify" >&2
    exit 2
    ;;
esac
