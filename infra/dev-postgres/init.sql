-- Development databases and roles (ADR-0017: one database per program, one role per database).
-- Variables core_password and agents_password come from init.sh.

CREATE ROLE domusmind_core LOGIN PASSWORD :'core_password';
CREATE ROLE domusmind_agents LOGIN PASSWORD :'agents_password';

CREATE DATABASE domusmind OWNER domusmind_core;
CREATE DATABASE agents OWNER domusmind_agents;

-- A role reaches only its own database: nobody else may connect.
REVOKE CONNECT ON DATABASE domusmind FROM PUBLIC;
REVOKE CONNECT ON DATABASE agents FROM PUBLIC;
GRANT CONNECT ON DATABASE domusmind TO domusmind_core;
GRANT CONNECT ON DATABASE agents TO domusmind_agents;

-- Vector search lives in the core database only (the agents database stores run records, no embeddings).
\connect domusmind
CREATE EXTENSION IF NOT EXISTS vector;
