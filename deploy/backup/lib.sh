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

# Compare the resolved service with the actual container, including stopped containers.
# An overlay supplied only to "compose -f ... up" is invisible to "compose config".
family_source() {
  python3 -c '
import json, os, sys
data = json.load(sys.stdin)
if isinstance(data, list):
    container, = data
    env = dict(item.split("=", 1) for item in container["Config"]["Env"])
    mounts = [(m["Destination"], m["Source"], m["Type"], m["RW"]) for m in container["Mounts"]]
else:
    service = data["services"]["domusmind"]
    env = service.get("environment", {})
    mounts = [(m["target"], m["source"], m["type"], not m.get("read_only"))
              for m in service.get("volumes", [])]
root = env.get("Documents__FamilyFilesRoot")
host = env.get("Documents__FamilyFilesHostPath")
if root is None and host is None:
    sys.exit(0)
if not root or not host or not os.path.isabs(host) or os.path.realpath(host) != host:
    sys.exit("Invalid family files configuration.")
if (root, host, "bind", True) not in mounts or any(
        target.startswith(root + "/") for target, *_ in mounts):
    sys.exit("Expected a single writable family files bind mount.")
print(host)
'
}

check_storage() {
  local container actual
  family_dir="$(compose config --format json | family_source)"
  container="$(compose ps --all --quiet domusmind)"
  if [ -n "$container" ]; then
    actual="$(docker inspect "$container" | family_source)"
    if [ "$actual" != "$family_dir" ]; then
      log "Family files differ from the installed container. Set COMPOSE_FILE to include the active overlay."
      exit 1
    fi
  elif [ "$1" = run ]; then
    log "Cannot verify storage without the domusmind container."
    exit 1
  fi
  [ -n "$family_dir" ] || return 0
  : "${FAMILY_BACKUP_DIR:?Set FAMILY_BACKUP_DIR to the private family archive directory}"
  if [[ "$FAMILY_BACKUP_DIR" != /* || ! -d "$FAMILY_BACKUP_DIR" ||
        "$(realpath "$FAMILY_BACKUP_DIR")/" == "$family_dir/"* ]]; then
    log "Use an existing absolute family archive directory outside the family files."
    exit 1
  fi
  family_mount="type=bind,source=$family_dir,target=/family"
  docker run --rm --mount "$family_mount,readonly" "$HELPER_IMAGE" sh -ec '
    test -f /family/.domusmind-family-files && test ! -L /family/.domusmind-family-files
    test "$(stat -c %a /family)" = 700
    if [ "$1" = restore ]; then
      test -z "$(find /family -mindepth 1 ! -name .domusmind-family-files -print -quit)"
    fi
  ' sh "$1" || { log "Check the private family mount and marker. Restore requires an empty root apart from the marker."; exit 1; }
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
