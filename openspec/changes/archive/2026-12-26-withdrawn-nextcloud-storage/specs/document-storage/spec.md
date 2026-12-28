# Document storage in Nextcloud

<!-- pdac-scope: cited -->

## ADDED Requirements

### Requirement: Originals live in Nextcloud and nowhere else in production

The system SHALL keep the one operational original of each managed document in Nextcloud, saved through one asynchronous storage port, and SHALL NOT write originals to a local directory in production. The system SHALL start with no documents from the previous private volume and SHALL NOT migrate them.

<!-- pdac:cite id="BC-HOUSEHOLD-DOCUMENTS" digest="sha256:8ec0e67e13db0a321701c8415e5a6b5fa41366fd7c8aef317c38f7a0b80d7ea3" -->

#### Scenario: Save and read back

- **GIVEN** Nextcloud is the configured provider
- **WHEN** a member registers a PDF and then downloads it
- **THEN** the bytes returned are the bytes saved, their SHA-256 matches the stored revision, and no file exists in any local document directory

#### Scenario: Empty start

- **GIVEN** a deployment that used the private volume
- **WHEN** it starts with Nextcloud as the provider
- **THEN** the library is empty and no document of the volume is listed, downloadable or searchable

### Requirement: A provider file has a stable identity and a verified revision

The system SHALL identify a provider file by the Nextcloud instance and `oc:fileid`, and a revision by the entity tag and a SHA-256 verified by the system. Two files with identical content SHALL remain two documents.

<!-- pdac:cite id="BR-DOCUMENT-FOLLOWS-ITS-FILE" digest="sha256:1243a42797df86f21f70cc0d6c5f968b629a6c646e6ae517996d14b4385c26f8" -->

#### Scenario: Rename keeps the document

- **GIVEN** a document whose file is renamed in Nextcloud
- **WHEN** the next check runs
- **THEN** the document keeps its id and revisions and no new revision is created

#### Scenario: Same content from two people

- **WHEN** two members each save the same PDF
- **THEN** two documents exist, each with its own audience, and neither reveals the other

### Requirement: A save is journalled, staged and idempotent

The system SHALL record a durable operation before sending the first byte, stage the bytes under a temporary name, verify the digest, promote with no overwrite and record the provider reference. Repeating the same request SHALL save one file. A name collision SHALL NOT overwrite an existing file.

<!-- pdac:cite id="BR-DOCUMENT-SAVE-FROM-GROUP" digest="sha256:f4a44cf13448b5747478d99f58d406f92ff74bfafcb5b31dc5b549a42e67091f" -->

#### Scenario: Restart in the middle of a save

- **GIVEN** a save whose bytes were staged but not yet promoted
- **WHEN** the process restarts
- **THEN** the operation is completed or cleaned up, and exactly one file and one revision exist

#### Scenario: Repeated request

- **WHEN** the same creation request arrives twice
- **THEN** one file and one document exist

#### Scenario: Name collision

- **GIVEN** a file with the same name exists in the destination
- **WHEN** another file is saved there
- **THEN** the existing file is untouched and the new one is saved under a different name

### Requirement: Nextcloud decides who can open a file

The system SHALL derive a document's audience from the shares and rights that Nextcloud reports, and SHALL NOT keep an editable second set of permissions for a file. For a managed document the system SHALL store the chosen readers as Nextcloud shares. A share that cannot be resolved to household members SHALL leave the audience unconfirmed, and an unconfirmed audience SHALL NOT be used.

<!-- pdac:cite id="BR-DOCUMENT-WHO-MAY-ASK" digest="sha256:5a4a20175fb3c0429096db5e5f1571449c78ee3a235ee9bc48cebde8aa807d7a" -->
<!-- pdac:cite id="BC-HOUSEHOLD-DOCUMENTS" digest="sha256:8ec0e67e13db0a321701c8415e5a6b5fa41366fd7c8aef317c38f7a0b80d7ea3" -->

#### Scenario: Readers are written to Nextcloud

- **WHEN** a manager sets two readers on a managed document
- **THEN** Nextcloud shows a read-only share for each of them and for nobody else, and the document's audience equals those two members

#### Scenario: Unresolvable share

- **GIVEN** a file that also has a public link
- **WHEN** a member asks a question that the file could answer
- **THEN** the file is not used and the answer does not reveal that it exists

#### Scenario: Group share

- **GIVEN** a folder shared with a Nextcloud group
- **WHEN** the audience is computed
- **THEN** it contains the current members of the group only

### Requirement: A document is confirmed with Nextcloud when it is used

Before a document supports an answer, a citation or a download, the system SHALL confirm with Nextcloud that its file still exists at the recorded revision and that every asking person can open it. If Nextcloud cannot be reached, the document SHALL NOT be used and the person SHALL be told that the files are unavailable.

<!-- pdac:cite id="BR-DOCUMENT-WHO-MAY-ASK" digest="sha256:5a4a20175fb3c0429096db5e5f1571449c78ee3a235ee9bc48cebde8aa807d7a" -->
<!-- pdac:cite id="BR-DOCUMENT-FOLLOWS-ITS-FILE" digest="sha256:1243a42797df86f21f70cc0d6c5f968b629a6c646e6ae517996d14b4385c26f8" -->

#### Scenario: Unshared a moment ago

- **GIVEN** a member could open a document
- **WHEN** the share is removed in Nextcloud and the member asks immediately afterwards
- **THEN** the document is not used

#### Scenario: Nextcloud stopped

- **WHEN** Nextcloud does not answer
- **THEN** document questions answer that the files are unavailable, no remembered passage is used, and the rest of DomusMind keeps working

### Requirement: Changes made in Nextcloud are noticed without being asked

The system SHALL scan the managed area and the known folders on a schedule, at every start and after every restore, and SHALL keep Documents reads closed until the first scan after a start has finished. A notification from Nextcloud SHALL only trigger an earlier check and SHALL NOT change any state by itself.

<!-- pdac:cite id="FR-DOCUMENTS-KNOW-FOLDERS" digest="sha256:597b61b1ceb29fd35c2a82cd39f3dc1043a1908f608b18200b354dd55cf2a20b" -->
<!-- pdac:cite id="BR-DOCUMENT-FOLLOWS-ITS-FILE" digest="sha256:1243a42797df86f21f70cc0d6c5f968b629a6c646e6ae517996d14b4385c26f8" -->

#### Scenario: File replaced

- **WHEN** a file is replaced in Nextcloud
- **THEN** the next scan records a new revision and the old revision can no longer support an answer

#### Scenario: Lost notification

- **GIVEN** a notification was never delivered
- **WHEN** the next scan runs
- **THEN** the change is noticed

#### Scenario: Forged notification

- **WHEN** a notification arrives for a file that did not change
- **THEN** a check finds no change and no state moves

### Requirement: A removal in Nextcloud is recorded and survives a restore

When a file is deleted, trashed, moved out of the known folders or no longer shared, the system SHALL stop using it at once, purge what was derived from it and write a removal record that names the source and no content. A file that returns SHALL be read again under a new source generation. An older restore of DomusMind SHALL NOT bring back a removed document.

<!-- pdac:cite id="BR-REMOVAL-SURVIVES-RESTORE" digest="sha256:6b1bbf811d41788dbc997df91d551f7ad0bde50a3f63749c190179012b0870ba" -->
<!-- pdac:cite id="BR-DOCUMENT-FOLLOWS-ITS-FILE" digest="sha256:1243a42797df86f21f70cc0d6c5f968b629a6c646e6ae517996d14b4385c26f8" -->

#### Scenario: Deleted on Tuesday, restored on Wednesday

- **GIVEN** a document deleted in Nextcloud on Tuesday and an older DomusMind backup restored on Wednesday
- **WHEN** a member asks about it
- **THEN** it does not appear, because the ledger and the scan after the restore keep it closed

#### Scenario: Recovered from the bin

- **WHEN** the deleted file is recovered from the Nextcloud trash
- **THEN** it is read again and answers use it under a new source generation

### Requirement: Backups cover every set and an older restore is safe

The system SHALL document and qualify an encrypted, versioned backup of Nextcloud data, its database and its configuration, the DomusMind databases and the removals ledger, copied to the second home over the private network. A restore SHALL keep the ledger untouched, restore DomusMind, restore Nextcloud and run the scan before documents are readable.

<!-- pdac:cite id="QR-DOCUMENTS-RECOVERY" digest="sha256:b501f0f1eb2a0a10044df2d8863e75d1a60a6e8ddece0c5ab96b4a84ce8c7b56" -->
<!-- pdac:cite id="BR-REMOVAL-SURVIVES-RESTORE" digest="sha256:6b1bbf811d41788dbc997df91d551f7ad0bde50a3f63749c190179012b0870ba" -->

#### Scenario: DomusMind older than Nextcloud

- **GIVEN** a DomusMind database restored from a backup older than Nextcloud
- **WHEN** the scan has finished
- **THEN** no document that was deleted or is no longer shared can be asked about and every original's digest matches its revision

#### Scenario: Restore on another machine

- **WHEN** the five sets are restored on a different machine
- **THEN** originals, folders and shares are intact and the duration is recorded

### Requirement: Files are validated before a revision exists

The system SHALL run its own PDF structure and size checks on every file before its first revision is recorded, and SHALL remove staging files that no operation needs. Malware scanning is a deployment control of Nextcloud and is not claimed by this requirement.

<!-- pdac:cite id="QR-DOCUMENTS-FILE-SAFETY" digest="sha256:a1f1bf61f45874e5b3ceb7485627d985cc08be07fa8e331eeae52049973cbbd0" -->

#### Scenario: Invalid PDF

- **WHEN** a file that is not a valid PDF is saved
- **THEN** it is refused before a revision exists and no staging file remains in Nextcloud

#### Scenario: Staging left behind

- **GIVEN** a staging file older than the operation journal says it can be
- **WHEN** the scan runs
- **THEN** the staging file is removed and counted
