#!/usr/bin/env bash
# Copies the files of a household installation (the Compose stack, its configuration template, the PostgreSQL
# initialisation, the backup scripts and the runbooks) into a directory. The release workflow zips that directory and the
# release smoke test installs from it, so both use the same file list.
set -Eeuo pipefail
destination="${1:?Usage: package-deploy.sh <destination-directory>}"
root="$(cd "$(dirname "${BASH_SOURCE[0]}")/.." && pwd)"
mkdir -p "$destination/postgres" "$destination/backup"
cd "$root/deploy"
cp docker-compose.yml docker-compose.external-interpreter.yml docker-compose.family-files.yml telegram.override.yml telegram.env.example .env.example \
   README.md README-identity.md README-telegram.md verified-deploy.sh prepare-existing-identity.py prepare-identity-candidate.py "$destination/"
cp postgres/10-init.sh "$destination/postgres/"
cp backup/lib.sh backup/backup.sh backup/restore.sh backup/backup.env.example "$destination/backup/"
# Normalise modes: files readable by the container users, scripts executable, whatever the packager's umask was.
find "$destination" -type d -exec chmod 755 {} +
find "$destination" -type f -exec chmod 644 {} +
chmod 755 "$destination/verified-deploy.sh" "$destination/postgres/10-init.sh" "$destination/backup/"*.sh
