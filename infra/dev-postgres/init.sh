#!/bin/sh
# Development only. Runs once, when the PostgreSQL data directory is first created (the official image executes
# every script in /docker-entrypoint-initdb.d). The AppHost passes the generated role passwords as environment
# variables; init.sql receives them as psql variables so no password is stored in the repository.
psql -v ON_ERROR_STOP=1 --username "$POSTGRES_USER" --dbname postgres \
  -v core_password="$DOMUSMIND_CORE_PASSWORD" \
  -v agents_password="$DOMUSMIND_AGENTS_PASSWORD" \
  -v removals_password="$DOMUSMIND_REMOVALS_PASSWORD" \
  -f /dev-postgres/init.sql
