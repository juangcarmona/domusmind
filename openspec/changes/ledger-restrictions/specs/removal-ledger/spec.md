<!-- pdac-scope: cited -->

## ADDED Requirements

### Requirement: A member-scoped record names a source and a member, never content

The removal ledger SHALL accept a record that names a source kind, a source id and a member id with the reason `restricted`, `revoked` or `lifted`. Such a record SHALL close nothing for anybody else, SHALL never be marked retired, SHALL never name content and SHALL never grant access. A `lifted` record SHALL name a member. A record that names a member with any other reason SHALL be refused. The ledger SHALL stay append-only.

<!-- pdac:cite id="BR-REMOVAL-SURVIVES-RESTORE" digest="sha256:6b1bbf811d41788dbc997df91d551f7ad0bde50a3f63749c190179012b0870ba" -->

#### Scenario: A restriction and its lift read back in order

- **WHEN** a restriction and then a lift are recorded for the same source and member
- **THEN** the records of that source read back in ledger order, both with the member id

#### Scenario: A lift without a member is refused

- **WHEN** a `lifted` record without a member id is written
- **THEN** the write is refused and the ledger is unchanged

#### Scenario: A member on a whole-source reason is refused

- **WHEN** a record that names a member carries the reason `deleted` or `withdrawn`, or is marked retired
- **THEN** the write is refused by the port and by the database

### Requirement: Knowledge ignores member-scoped records

The Knowledge module SHALL NOT block a source, delete its passages or purge memory derived from it because of a member-scoped record. The owning module enforces the denial when it answers which versions a caller may read.

<!-- pdac:cite id="BR-REMOVAL-SURVIVES-RESTORE" digest="sha256:6b1bbf811d41788dbc997df91d551f7ad0bde50a3f63749c190179012b0870ba" -->

#### Scenario: A restriction closes nothing for others

- **WHEN** a `restricted`, `revoked` or `lifted` record for one member names a published source
- **THEN** the source stays published, its passages and derived memory stay, and a source never published is not recorded as closed

#### Scenario: A restricted member gets no passage

- **GIVEN** the owning module does not offer a version to a restricted member
- **WHEN** that member searches knowledge
- **THEN** no passage of that source is returned, while another member still gets it
