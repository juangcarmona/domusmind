#!/usr/bin/env bash
# Shared by backup.sh and restore.sh. Generic: no host, address or path of any installation is stored here.
# Operator inputs come from backup.env (see backup.env.example) or from the environment.

set -Eeuo pipefail

BACKUP_DIR="$(cd "$(dirname "${BASH_SOURCE[0]}")" && pwd)"
DEPLOY_DIR="${DOMUSMIND_DEPLOY_DIR:-$(dirname "$BACKUP_DIR")}"
HELPER_IMAGE="${HELPER_IMAGE:-alpine:3}"
RESTIC_BIN="${RESTIC_BIN:-restic}"
BACKUP_HOST_TAG="${BACKUP_HOST_TAG:-domusmind}"

# The three databases and the two volumes of the stack (ADR-0017, ADR-0027). The ledger is always separate.
CORE_DATABASES=(domusmind agents)
LEDGER_DATABASE=removals
VOLUMES=(data_protection_keys documents)
declare -A DATABASE_OWNER=([domusmind]=domusmind_core [agents]=domusmind_agents [removals]=domusmind_removals)

load_config() {
  local file="${DOMUSMIND_BACKUP_ENV:-$BACKUP_DIR/backup.env}"
  if [ -f "$file" ]; then
    set -a
    # shellcheck disable=SC1090
    . "$file"
    set +a
  fi
  : "${RESTIC_REPOSITORY:?Set RESTIC_REPOSITORY (the backup target) in backup.env}"
  if [ -z "${RESTIC_PASSWORD_FILE:-}" ] && [ -z "${RESTIC_PASSWORD:-}" ]; then
    echo "Set RESTIC_PASSWORD_FILE (preferred) or RESTIC_PASSWORD in backup.env." >&2
    exit 2
  fi
  export RESTIC_REPOSITORY
  command -v "$RESTIC_BIN" >/dev/null || { echo "restic not found (RESTIC_BIN=$RESTIC_BIN)." >&2; exit 2; }
}

log() { printf '%s %s\n' "$(date -u +%Y-%m-%dT%H:%M:%SZ)" "$*" >&2; }

# Runs from the deploy directory so that COMPOSE_FILE and the other settings of its .env apply as an operator would run them.
compose() { (cd "$DEPLOY_DIR" && docker compose "$@"); }

require_volume_documents() {
  local config
  config="$(compose config)"
  if [[ "$config" =~ (^|$'\n')[[:blank:]]*Documents__FamilyFilesRoot: ]]; then
    echo "Family files are outside the Docker documents volume. Use a coordinated filesystem backup and restore." >&2
    exit 2
  fi
}

restic() { "$RESTIC_BIN" "$@"; }

# Runs a PostgreSQL client inside the postgres service as the server superuser (local socket, no password on any command line).
pg() { compose exec -T postgres "$@"; }

psql_admin() {
  pg sh -c 'psql -v ON_ERROR_STOP=1 -U "$POSTGRES_USER" -d postgres -qAt "$@"' sh "$@"
}

project_name() { compose config | sed -n 's/^name: //p' | head -n1; }

# Name of the Docker volume behind a Compose volume key; creates the stopped containers (and so the volumes) if needed.
volume_name() {
  local key="$1" name
  name="$(docker volume ls -q \
    --filter "label=com.docker.compose.project=$(project_name)" \
    --filter "label=com.docker.compose.volume=$key")"
  if [ -z "$name" ]; then
    compose up --no-start domusmind >/dev/null
    name="$(docker volume ls -q \
      --filter "label=com.docker.compose.project=$(project_name)" \
      --filter "label=com.docker.compose.volume=$key")"
  fi
  [ -n "$name" ] || { echo "Volume $key not found." >&2; exit 1; }
  printf '%s\n' "$name"
}
