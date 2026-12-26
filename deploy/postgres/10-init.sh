#!/bin/sh
# Runs once, when the PostgreSQL data directory is first created (the official image executes every script in
# /docker-entrypoint-initdb.d). ADR-0017: one database and one role per program. ADR-0027: the removal ledger has a
# database of its own, never restored together with the core database.
# The role passwords arrive as environment variables from docker-compose.yml and are passed to psql as variables,
# so no password is written to a file or to the process list of the image.
psql -v ON_ERROR_STOP=1 --username "$POSTGRES_USER" --dbname postgres \
  -v core_password="$DOMUSMIND_CORE_PASSWORD" \
  -v agents_password="$DOMUSMIND_AGENTS_PASSWORD" \
  -v removals_password="$DOMUSMIND_REMOVALS_PASSWORD" <<'SQL'
CREATE ROLE domusmind_core LOGIN PASSWORD :'core_password';
CREATE ROLE domusmind_agents LOGIN PASSWORD :'agents_password';
CREATE ROLE domusmind_removals LOGIN PASSWORD :'removals_password';

CREATE DATABASE domusmind OWNER domusmind_core;
CREATE DATABASE agents OWNER domusmind_agents;
CREATE DATABASE removals OWNER domusmind_removals;

-- A role reaches only its own database.
REVOKE CONNECT ON DATABASE domusmind FROM PUBLIC;
REVOKE CONNECT ON DATABASE agents FROM PUBLIC;
REVOKE CONNECT ON DATABASE removals FROM PUBLIC;
GRANT CONNECT ON DATABASE domusmind TO domusmind_core;
GRANT CONNECT ON DATABASE agents TO domusmind_agents;
GRANT CONNECT ON DATABASE removals TO domusmind_removals;

-- Vector search lives in the core database only (ADR-0021). Module schemas are created by the core's migrations at start.
\connect domusmind
CREATE EXTENSION IF NOT EXISTS vector;
SQL
