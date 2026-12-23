---
id: QR-DOCUMENTS-DURABILITY-AND-RECOVERY
type: quality-requirement
title: Keep document metadata and file content recoverable together
status: draft
quality-attribute: reliability
applies-to:
  - BC-HOUSEHOLD-DOCUMENTS
  - UC-DOCUMENTS-UPLOAD-AND-DESCRIBE
  - UC-DOCUMENTS-MANAGE-ACCESS-AND-LIFECYCLE
verification:
  - scenario: "A documented backup is restored into a clean supported self-hosted environment and document metadata, file versions, access policy and associations remain consistent and retrievable."
  - scenario: "Partial upload, storage outage or metadata/content commit failure cannot leave an apparently valid document with missing or unverified bytes."
---
## Requirement

Managed file content, version metadata, authorization state and associations have a defined consistent backup, restore and integrity-check path. Upload/replacement failures do not publish incomplete or unverified state. Acceptable recovery objectives and capacity limits are established before release.

## Measurement

Repeatable backup/restore and corruption/reconciliation tests demonstrate the accepted recovery objectives. Storage and database restore sequencing is documented; orphaned bytes and dangling metadata are detectable and recoverable or safely removable.

The record that survives a database restore MUST cover the sharing decision made when a document arrives, by upload or from the group, as well as every later restriction and deletion.

Restore must retain newer deletion and permission-restriction records independently of the checkpoint. Effective access is the intersection of database policy and the retained recovery restriction; a ledger alone cannot grant access. If the latest records are unavailable, recovered reads remain quarantined pending reconciliation. A deleted source cannot be republished by restoring an older database or retrying an old creation request.
