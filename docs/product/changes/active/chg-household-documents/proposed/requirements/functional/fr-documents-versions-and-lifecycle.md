---
id: FR-DOCUMENTS-VERSIONS-AND-LIFECYCLE
type: functional-requirement
title: Replace current revisions and delete documents without an archive
status: draft
derived-from:
  - UC-DOCUMENTS-MANAGE-ACCESS-AND-LIFECYCLE
  - BR-DOCUMENT-REPLACEMENT-PRESERVES-HISTORY
  - BR-DOCUMENT-EXPIRY-DOES-NOT-CREATE-WORK
verification:
  - scenario: "Replacing a file creates a distinct current version without overwriting its prior bytes; renewing a document can create a superseding logical record."
  - scenario: "Deletion immediately excludes application and agent reads, retries permanent source retirement, and survives an older restore; expiry creates no household work."
uses-terms:
  - TERM-DOCUMENT
  - TERM-DOCUMENT-VERSION
---

## Requirement

Replacing a PDF creates an immutable current revision and automatically updates indexing intent for a family document. Retained bytes do not imply a user-visible history browser. A superseded citation must not silently return a different original.

An authorized administrator can delete a family document without designing or entering an archive state. Deletion immediately excludes metadata, original downloads, associations and agent evidence; permanent source retirement and original purge are durable retryable work. Pending remote retirement never restores access. Old creation requests and older database restores cannot silently reactivate the document. Users keep separate copies when needed. Expiry metadata creates no automatic Task, Plan or Agenda event.

## Rationale

Families need simple administration and grounded current answers. Technical tombstones and recovery records enforce removal without creating a household archive/restoration product.
