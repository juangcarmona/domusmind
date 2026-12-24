-- Development databases and roles (ADR-0017: one database per program, one role per database).
-- Variables core_password, agents_password and removals_password come from init.sh.

CREATE ROLE domusmind_core LOGIN PASSWORD :'core_password';
CREATE ROLE domusmind_agents LOGIN PASSWORD :'agents_password';
CREATE ROLE domusmind_removals LOGIN PASSWORD :'removals_password';

CREATE DATABASE domusmind OWNER domusmind_core;
CREATE DATABASE agents OWNER domusmind_agents;
-- ADR-0027: the removal ledger never lives in the core database.
CREATE DATABASE removals OWNER domusmind_removals;

-- A role reaches only its own database: nobody else may connect.
REVOKE CONNECT ON DATABASE domusmind FROM PUBLIC;
REVOKE CONNECT ON DATABASE agents FROM PUBLIC;
REVOKE CONNECT ON DATABASE removals FROM PUBLIC;
GRANT CONNECT ON DATABASE domusmind TO domusmind_core;
GRANT CONNECT ON DATABASE agents TO domusmind_agents;
GRANT CONNECT ON DATABASE removals TO domusmind_removals;

-- Vector search lives in the core database only (the agents database stores run records, no embeddings).
\connect domusmind
CREATE EXTENSION IF NOT EXISTS vector;
