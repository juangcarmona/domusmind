<!-- pdac-scope: cited -->

## ADDED Requirements

### Requirement: Narrowing a document audience writes the ledger first

Removing a reader from a document SHALL write a `restricted` record for every removed reader, and listing again a reader that the ledger denies SHALL write a `lifted` record for them, both before the Documents module commits its own change. Revoking Telegram group search SHALL write a `revoked` record for the reserved subject `telegram-search` before the module commits. If the ledger cannot be read or written, the request SHALL fail with 503 and nothing SHALL change.

<!-- pdac:cite id="BR-REMOVAL-SURVIVES-RESTORE" digest="sha256:6b1bbf811d41788dbc997df91d551f7ad0bde50a3f63749c190179012b0870ba" -->

#### Scenario: A removed reader is restricted

- **WHEN** a manager removes a reader from a document
- **THEN** the ledger holds a `restricted` record for that document and that member, marked not retired

#### Scenario: A listed reader is lifted

- **GIVEN** a reader the ledger denies
- **WHEN** a manager lists that reader again
- **THEN** the ledger holds a later `lifted` record for the same document and member, and the reader can read once the change commits

#### Scenario: Ledger unavailable

- **WHEN** a manager changes the readers while the ledger cannot be read or written
- **THEN** the request fails with 503, no record is written and the readers are unchanged

#### Scenario: Telegram search revoked

- **WHEN** the owner revokes Telegram group search of a document
- **THEN** the ledger holds a `revoked` record for that document and the subject `telegram-search`

### Requirement: A restore cannot bring back a wider audience

The Documents module SHALL replay the member-scoped records of each document in ledger order after a restore, at start and while running. A member SHALL be denied when the latest restriction is newer than the latest lift. Every read, list, download, search, group search, answer and access snapshot SHALL be narrowed by the denial, with the same owner and manager bypass as an access snapshot. Reconciliation SHALL narrow and never widen: a lift only stops the ledger from denying, and the audience of the restored module decides the rest. A deleted document SHALL stay closed for everyone, whatever a lift says.

<!-- pdac:cite id="BR-REMOVAL-SURVIVES-RESTORE" digest="sha256:6b1bbf811d41788dbc997df91d551f7ad0bde50a3f63749c190179012b0870ba" -->

#### Scenario: A restriction survives the restore of an older snapshot

- **GIVEN** a document shared with a reader in Monday's backup, and the reader removed on Tuesday
- **WHEN** Monday's database and private volume are restored on Wednesday and the module reconciles
- **THEN** the reader cannot read, list or download the document, and its owner still can

#### Scenario: A lifted restriction keeps access after a restore

- **GIVEN** a reader removed and then listed again
- **WHEN** an older volume is restored and the module reconciles
- **THEN** the reader keeps access

#### Scenario: A lift never reopens a deleted document

- **GIVEN** a document restricted, then deleted, then lifted for the same member
- **WHEN** the module reconciles
- **THEN** the document stays closed for everyone

#### Scenario: An unreadable ledger keeps reads closed

- **WHEN** the ledger cannot be read
- **THEN** every document read answers 503, for the owner as well, until the ledger can be read and applied

#### Scenario: A revoked Telegram search stays revoked

- **GIVEN** a document whose Telegram group search was revoked and an older volume that still allows it
- **WHEN** the older volume is restored and the module reconciles
- **THEN** the document is not returned by group search, and its readers still read it

#### Scenario: A restriction whose change did not commit

- **GIVEN** a `restricted` record whose reader change never committed
- **WHEN** the module reconciles
- **THEN** the member stays denied, the operator is warned, nothing is reopened by reconciliation, and a manager listing the member again writes a lift
