<!-- pdac-scope: cited -->

## ADDED Requirements

### Requirement: Deleting a document writes the core removal ledger first

Deleting a document SHALL write a record to the core-wide removal ledger through its Contracts port, naming the module `documents`, the document identifier and the reason `deleted`, marked retired, before the Documents module commits its own change. If the ledger cannot be written, the deletion SHALL be refused and the document SHALL stay readable. The record SHALL name the document and never its content.

<!-- pdac:cite id="BR-REMOVAL-SURVIVES-RESTORE" digest="sha256:6b1bbf811d41788dbc997df91d551f7ad0bde50a3f63749c190179012b0870ba" -->

#### Scenario: Ledger written with the deletion

- **WHEN** a manager deletes a document
- **THEN** the ledger holds one `documents` record with that document identifier, reason `deleted` and the retired flag

#### Scenario: Ledger unavailable

- **WHEN** a manager deletes a document while the ledger cannot be written
- **THEN** the request fails with 503, no deletion marker is written and the document is still readable

### Requirement: A restored older backup cannot serve a deleted document

When the core starts, after a restore and while running, the Documents module SHALL apply the removal ledger: every document it names SHALL be closed to every read, list, download, search and answer, and a document that an older database or private volume brought back SHALL be deleted again with its deletion marker rewritten, so that its originals are purged and its index source is retired. Document reads SHALL stay closed until the whole ledger has been applied, and SHALL close again while the ledger cannot be read.

<!-- pdac:cite id="BR-REMOVAL-SURVIVES-RESTORE" digest="sha256:6b1bbf811d41788dbc997df91d551f7ad0bde50a3f63749c190179012b0870ba" -->

#### Scenario: Restore of an older snapshot

- **GIVEN** a document that was live in Monday's backup and was deleted on Tuesday
- **WHEN** Monday's database and private volume are restored on Wednesday and the module reconciles
- **THEN** the document is not found by id, list, download or search, its original file is purged and its index source is retired

#### Scenario: Reads closed until applied

- **WHEN** the module has not yet applied the ledger, or the ledger cannot be read
- **THEN** every document read answers 503 and none answers from the restored data

#### Scenario: Document unknown to the restored database

- **WHEN** the ledger names a document that the restored database does not contain
- **THEN** reconciliation succeeds and that identity stays closed

#### Scenario: Record arrives while running

- **WHEN** a record naming a readable document appears in the ledger while the core runs
- **THEN** the next pass closes the document without a restart
