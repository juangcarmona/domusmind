<!-- pdac-scope: cited -->

## ADDED Requirements

### Requirement: A fresh Compose install starts every program the current release needs

The maintained Compose stack SHALL start PostgreSQL with the `vector` extension, the core, the agents host and, by default, a local model server, from one `.env` and without editing the Compose file. On first initialisation PostgreSQL SHALL create one role and one database for each of the core, the agents host and the removal ledger, and each role SHALL connect only to its own database. The core and the agents host SHALL create their schemas by migration at start. Every service SHALL report its health through Compose, and the agents host SHALL start only after the core is healthy. The stack SHALL refuse to start while a required value (the release version, a database password, the sign-in settings or the agents credentials) is missing.

<!-- pdac:cite id="QR-PLATFORM-RECOVERY" digest="sha256:71c71b3216c6f51bfeb8a98b26119192a4eb4cd04b648b0ca9f478658ddbc943" -->

#### Scenario: Empty install becomes healthy

- **WHEN** the packaged deploy files are installed with a complete `.env` and `docker compose up -d --wait` runs on a host with no earlier volume
- **THEN** `postgres`, `domusmind` and `agents-host` become healthy, the databases `domusmind`, `agents` and `removals` exist with their migration history, and the `vector` extension exists in `domusmind`

#### Scenario: Missing required value

- **WHEN** `docker compose config` runs with `VERSION` or `DB_CORE_PASSWORD` unset
- **THEN** it fails and names the missing value

#### Scenario: A role cannot read another program's database

- **WHEN** the agents role tries to connect to the core database
- **THEN** PostgreSQL refuses the connection

### Requirement: The agents host reaches the Production core

The agents host SHALL address the core's internal address with the core's configured HTTPS origin as forwarded scheme and host on every call, and the core SHALL accept those headers only from its configured trusted networks. The Production origin boundary SHALL stay in force for every other request.

#### Scenario: Forwarded origin on every call

- **WHEN** the agents host is configured with a core origin and builds its HTTP client for the core
- **THEN** every request carries `X-Forwarded-Proto` and `X-Forwarded-Host` for that origin

#### Scenario: No origin configured

- **WHEN** no core origin is configured (development)
- **THEN** the host sends no forwarded header

### Requirement: Backups are encrypted, versioned and keep the removal ledger apart

The backup SHALL write, to an operator-provided encrypted repository, logical dumps of the core and agents databases, the Data Protection keys volume and the documents volume as one snapshot, and the removal ledger dump as a separate snapshot. It SHALL take the volumes before the databases and the ledger last. It SHALL keep earlier snapshots under a configurable retention and SHALL be able to copy the ledger alone. No host name, address or path of an installation SHALL be stored in the repository's scripts or documents.

<!-- pdac:cite id="BR-REMOVAL-SURVIVES-RESTORE" digest="sha256:6b1bbf811d41788dbc997df91d551f7ad0bde50a3f63749c190179012b0870ba" -->

#### Scenario: Separate snapshots

- **WHEN** `backup.sh run` and then `backup.sh ledger` complete against an empty repository
- **THEN** the repository holds one `core` snapshot and two `ledger` snapshots, and the ledger dump is in no `core` snapshot

#### Scenario: Content is encrypted

- **WHEN** a synthetic marker text is stored in the documents volume and a backup completes
- **THEN** the marker text appears in no file of the repository

### Requirement: Restore applies the ledger first and the install comes back whole

The restore SHALL recreate and restore the removal ledger first (unless the operator keeps the running ledger), then the core and agents databases, then the volumes, and only then start the core and the agents host, so the core reconciles against the ledger before it opens reads of removable content. It SHALL restore only logical dumps and archives, never a copy of the PostgreSQL data directory.

<!-- pdac:cite id="BR-REMOVAL-SURVIVES-RESTORE" digest="sha256:6b1bbf811d41788dbc997df91d551f7ad0bde50a3f63749c190179012b0870ba" -->

#### Scenario: Wipe and restore

- **WHEN** a healthy installation with synthetic state is backed up, every container and volume is removed and `restore.sh` runs
- **THEN** every service is healthy again, the household is still initialised, the synthetic ledger record exists, the table set of the core database is the same, and the documents and Data Protection volumes have the same files, modes and checksums

#### Scenario: Running ledger kept

- **WHEN** `restore.sh --keep-ledger` runs
- **THEN** the `removals` database is neither dropped nor restored while the other databases and the volumes are

### Requirement: Release assets install the stack

Each release and commit build SHALL publish the core and the agents host under the same tags and one installation archive built from the files the smoke test installs: the Compose files, `.env.example`, the PostgreSQL initialisation, the backup scripts and the runbooks.

#### Scenario: Packaged files are enough

- **WHEN** `scripts/package-deploy.sh` copies the installation files into an empty directory and the release smoke test installs from that directory
- **THEN** the stack starts, backs up and restores without any other file from the checkout
