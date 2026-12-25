# Proposal

<!-- pdac-scope: cited -->

## Why

Issue #248 moves the family's files into Nextcloud and keeps DomusMind's document identity, relationships, audience, revisions and processing state. The owner decided on 23 December 2026 that Nextcloud holds the files and who can open them, and said on 25 December 2026 that previous data does not matter: no document is migrated, the private volume is retired and the new storage starts empty. This change refines the issue until it can be built in small slices. It is a refinement: no code, schema or Product Change is included, and [ADR-0029](../../../docs/architecture/09-architecture-decisions/ADR-0029-store-family-files-in-nextcloud-behind-a-storage-port.md) is Proposed until the owner accepts it.

Impacted product artifacts, all read in full, with neighbours checked through `prodshape impact`:

<!-- pdac:cite id="BC-HOUSEHOLD-DOCUMENTS" digest="sha256:8ec0e67e13db0a321701c8415e5a6b5fa41366fd7c8aef317c38f7a0b80d7ea3" -->
<!-- pdac:cite id="BR-DOCUMENT-WHO-MAY-ASK" digest="sha256:5a4a20175fb3c0429096db5e5f1571449c78ee3a235ee9bc48cebde8aa807d7a" -->
<!-- pdac:cite id="BR-DOCUMENT-FOLLOWS-ITS-FILE" digest="sha256:1243a42797df86f21f70cc0d6c5f968b629a6c646e6ae517996d14b4385c26f8" -->
<!-- pdac:cite id="BR-DOCUMENT-SAVE-FROM-GROUP" digest="sha256:f4a44cf13448b5747478d99f58d406f92ff74bfafcb5b31dc5b549a42e67091f" -->
<!-- pdac:cite id="BR-DOCUMENT-FILE-CHANGES-CONFIRMED" digest="sha256:c1b60bd369dd3073de0b1bf79d4ca7e968558b7c5a1265a0d7d7b736abc6d90d" -->
<!-- pdac:cite id="BR-REMOVAL-SURVIVES-RESTORE" digest="sha256:6b1bbf811d41788dbc997df91d551f7ad0bde50a3f63749c190179012b0870ba" -->
<!-- pdac:cite id="FR-DOCUMENTS-KNOW-FOLDERS" digest="sha256:597b61b1ceb29fd35c2a82cd39f3dc1043a1908f608b18200b354dd55cf2a20b" -->
<!-- pdac:cite id="FR-DOCUMENTS-ONE-ACCOUNT" digest="sha256:fcdf35abb6d8e23b0f36f3ce535c75ca9f4a8aa56bebc78f37fc3fe17d7d8a5e" -->
<!-- pdac:cite id="FR-DOCUMENTS-SCREEN" digest="sha256:213318a4a66cd249c484187eb8568e76db7795cb64fb8c380d56a117347d8054" -->
<!-- pdac:cite id="QR-DOCUMENTS-RECOVERY" digest="sha256:b501f0f1eb2a0a10044df2d8863e75d1a60a6e8ddece0c5ab96b4a84ce8c7b56" -->
<!-- pdac:cite id="QR-DOCUMENTS-FILE-SAFETY" digest="sha256:a1f1bf61f45874e5b3ceb7485627d985cc08be07fa8e331eeae52049973cbbd0" -->

Left out after checking: `FR-DOCUMENTS-ORGANIZE-ON-REQUEST` (acting on members' files is deferred, see the owner questions) and `UC-DOCUMENTS-CHOOSE-FOLDERS` (the screen to choose known folders belongs to the Documents refinement, #438).

## Product definition drift

The accepted model describes the end state: known folders chosen in Nextcloud, no upload from the Documents screen, audience that only Nextcloud decides. The running Documents module has web upload, DomusMind-owned readers and a local volume. This change reaches the end state in two steps: a managed area that replaces the volume and keeps the current screen (slices 1 to 6), then detection of change in Nextcloud (slice 7). Known folders and removal of the upload button are not in this change.

<!-- pdac-drift ids="FR-DOCUMENTS-SCREEN, BR-DOCUMENT-WHO-MAY-ASK" summary="The model forbids upload and DomusMind-owned sharing on the Documents screen; the managed area keeps both, with sharing stored in Nextcloud, until known folders exist. Owner question 1." -->

No Product Change is needed for slices 1 to 8. Owner questions 3 and 4 would need one if answered in the other direction.

## What changes

- An asynchronous `IFileStore` port and an in-memory adapter; `IDocumentStorage` loses the files, the deletion ledger and the access snapshots.
- A Nextcloud adapter (WebDAV and OCS Share) used through one technical account, with staged, verified, idempotent writes.
- A provider reference and an operation journal in the Documents schema; reconciliation of partial transfers and duplicate intake.
- Audience as a snapshot derived from Nextcloud shares, live confirmation on use, fail closed when unconfirmed or unavailable.
- A reconciliation scan that detects change, deletion, restore and revocation, and writes the removal ledger.
- Backup and older-restore qualification for the five sets; Nextcloud added to local development.

## What does not change

Document ids, revisions and citations; the 10 MiB per file and 100 MiB per household pilot limits; the Documents HTTP routes; no migration of existing documents; no second writable provider at any time.

## Capabilities

- `document-storage` (new): storage in Nextcloud, provider identity, intake, audience, change detection, outage, backup.

## Owner questions

1. Keep web upload and DomusMind-side sharing during the transition (recommended), or make known folders a precondition of the cutover?
2. A file shared by public link, e-mail, federation or Talk: not confirmable, so not used (recommended), or treated as the whole household?
3. May a member's request to save, move or rename a file be carried out by the technical account when the computed audience allows it (recommended), or must each member grant DomusMind access once in Nextcloud (a Product Change to FR-DOCUMENTS-ONE-ACCOUNT)?
4. How long must Nextcloud keep trash and old versions? Recommended: its defaults, written down, with the retention counted in the backup size.
5. What capacity does the first budget assume? The proposal discussed 80 GiB, conditional on measured space at both homes; the figures themselves stay in the private infrastructure repository.
