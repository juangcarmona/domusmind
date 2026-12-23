---
id: FR-DOCUMENTS-METADATA-AND-ACCESS
type: functional-requirement
title: Describe documents and manage their permitted audience
status: draft
derived-from:
  - UC-DOCUMENTS-UPLOAD-AND-DESCRIBE
  - UC-DOCUMENTS-MANAGE-ACCESS-AND-LIFECYCLE
  - BR-DOCUMENT-ACCESS-INTERSECTION
verification:
  - scenario: "A member chooses a document audience and only household-authorized members allowed by that policy can discover title, category, dates, filename, preview or content."
  - scenario: "An authorized member saves an HTTPS external reference; the provider independently authorizes access to its original."
  - scenario: "A document with missing, revoked or unresolved audience policy is denied by default."
  - scenario: "A committed PDF queues a revision-bound automatic synopsis without delaying original retrieval. Native text or bounded images are processed only by the approved local workload."
  - scenario: "A current document manager corrects a synopsis; a later generation or stale edit cannot overwrite that correction. Readers without management permission cannot edit it."
  - scenario: "Replacement, permission narrowing or deletion during generation prevents stale publication. Library search and synopsis reads enforce the same current document policy."
uses-terms:
  - TERM-DOCUMENT
  - TERM-DOCUMENT-ACCESS-POLICY
---
## Requirement

Members can record useful descriptive metadata and set or change an explicit household-shared or member-restricted audience according to an accepted policy. Every library query, contextual projection, preview and download enforces household authorization and document policy; context-based access is additionally checked with the target owner. Restricted metadata must not leak through search, counts, errors, logs or linked surfaces. A Document can hold a locally managed original or an external HTTPS reference. Registering the reference stores authorized metadata and the URL. The external provider retains custody and authorizes opening the original.

## Rationale

Household documents can be more sensitive than the household's ordinary shared operational data. Document visibility therefore needs a policy narrower than household membership when appropriate.

## Automatic synopsis increment

A stored PDF schedules a separate durable background description, limited to 240 characters. Household Documents owns the description, its source, file revision, generation profile, state and edit version. Existing managers administer family descriptions; existing private-owner administration remains unchanged. Current authorized readers may discover the description alongside the title. Search may match either field only within readable current documents.

An unavailable model never rolls back a saved original or prevents manual description. Use native text when sufficient, otherwise render the complete bounded PDF for the approved local model. Unreadable or over-budget input has an explicit non-ready state; partial coverage must not be presented as complete. No external reference is fetched. Human corrections belong to the exact file revision and survive retries. The next revision starts with a new description. Deletion removes descriptions, and the independent deletion/access ledger still fences older database restores.

A synopsis is generated metadata, not original evidence. Its availability does not mark the content index ready, change permissions, create an Asset association or authorize Telegram delivery. Page citations continue to use extracted source text and their existing map.
