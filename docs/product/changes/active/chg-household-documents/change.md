---
id: CHG-HOUSEHOLD-DOCUMENTS-001
type: product-change
title: Store, find and safely share household documents
status: draft
base-revision: 'a3a7b3004c65b05cb65a1ec3fe7f17ec418e86a7'
operations:
  add:
    - BC-HOUSEHOLD-DOCUMENTS
    - TERM-DOCUMENT
    - TERM-DOCUMENT-VERSION
    - TERM-DOCUMENT-ASSOCIATION
    - TERM-DOCUMENT-ACCESS-POLICY
    - BR-DOCUMENT-HOUSEHOLD-BOUNDARY
    - BR-DOCUMENT-ACCESS-INTERSECTION
    - BR-DOCUMENT-ASSOCIATION-DOES-NOT-TRANSFER-MEANING
    - BR-DOCUMENT-REPLACEMENT-PRESERVES-HISTORY
    - BR-DOCUMENT-EXPIRY-DOES-NOT-CREATE-WORK
    - UC-DOCUMENTS-UPLOAD-AND-DESCRIBE
    - UC-DOCUMENTS-ASSOCIATE-WITH-CONTEXT
    - UC-DOCUMENTS-FIND-AND-RETRIEVE
    - UC-DOCUMENTS-MANAGE-ACCESS-AND-LIFECYCLE
    - JRN-DOCUMENTS-LOCATE-AND-USE-PAPERWORK
    - FR-DOCUMENTS-UPLOAD-AND-RETRIEVE
    - FR-DOCUMENTS-METADATA-AND-ACCESS
    - FR-DOCUMENTS-CONTEXTUAL-ASSOCIATIONS
    - FR-DOCUMENTS-SEARCH
    - FR-DOCUMENTS-VERSIONS-AND-LIFECYCLE
    - QR-DOCUMENTS-ACCESS-CONTROL
    - QR-DOCUMENTS-UPLOAD-SAFETY
    - QR-DOCUMENTS-DURABILITY-AND-RECOVERY
    - QR-DOCUMENTS-SEARCH-AND-RESPONSIVE-USE
    - CON-DOCUMENTS-OWNERSHIP-BOUNDARY
  modify:
    - CON-PRODUCT-CURRENT-SCOPE
  remove: []
unaffected:
  - scope: product
    cause: CON-PRODUCT-CURRENT-SCOPE
    relationship: applies-to
    cause-digest: sha256:cebe2e79587ee88f3aaf82509687efc2fd7a2e474f0798f71ca527f462f0d56a
    reason: "The scope now includes Household Documents. Existing Agenda, Telegram, Assets, identity and other linking or ownership behavior remains as accepted."
---

## Problem

The accepted Household Assets model supports authorized paperwork references for an asset. Household members also need to keep and find documents that have no asset, such as a school menu, and sometimes need DomusMind to hold the original.

## Intended Product Outcome

Through the authenticated mobile web, a member can upload and later open a supported original, or register an HTTPS reference to a file held by its external provider. The first delivery proposes a PDF-only upload and a metadata-only reference. It can be accepted independently of Household Assets. The uploader explicitly confirms their audience, with only the uploader selected initially. Selected active members may read the title and active revision. Household membership and asset visibility alone convey no document grant.

Household Documents owns Document identity, metadata, revisions, document grants, and typed Document associations. Household Assets retains the Asset and the meaning of its paperwork, obligations and history. The accepted reference-only Asset Document behavior remains the first Assets release. An association created after Documents is available joins the two authorizations and refers to a Document by identity. It duplicates neither bytes nor sensitive metadata. Removing the association preserves the Document, Asset history and external original. Direct access to a Document still goes through its own policy.

## Reconciliation

Retain the IDs and proposed context from [draft PR #246](https://github.com/juangcarmona/domusmind/pull/246) at head `bb834cd71eaa26ed871c2a4573e43bce41d15b17`. The [review delta and decision table](drafts/reconciliation-pr-246.md) traces this candidate to that exact head and the existing [Documents epic #245](https://github.com/juangcarmona/domusmind/issues/245). The attachment's custody and disclosure rules map to the proposed Documents access, upload and association artifacts here. This proposed revision retires three overlapping low-confidence entries from the live Roadmap draft. The reviewed base revision retains their original text. BC-DOCUMENTS maps to BC-HOUSEHOLD-DOCUMENTS, TERM-IMPORTANT-DOCUMENT to TERM-DOCUMENT, and UC-ROADMAP-TRACK-IMPORTANT-DOCUMENTS to the dedicated upload and retrieval use cases. Apply at most one Documents definition.

[CHG-HOUSEHOLD-ASSETS-001](../../completed/chg-household-assets/change.md) is already accepted. [#360](https://github.com/juangcarmona/domusmind/issues/360) covers reference-only paperwork. [#252](https://github.com/juangcarmona/domusmind/issues/252) covers the candidate typed link from a Document to an Asset once the target can be resolved and authorized. Use [#362](https://github.com/juangcarmona/domusmind/issues/362) for its exposure in the Asset inspector. Agree that projection contract in [#247](https://github.com/juangcarmona/domusmind/issues/247) before delivering it.

## Rationale

The same library serves a shared menu and restricted paperwork. An owned original can be retrieved without relying on search infrastructure. A provider-controlled reference preserves the provider’s access decision.

## Affected Product Areas

The first delivery covers Household Documents, its authenticated library and current Household access. The draft retains a separate later extension to the Household Assets inspector.

## Open Questions

Approve file type and size, quota, scanning failure policy, rights to administer a document, access when its uploader leaves, version retention, encryption and backup and deletion policy before enabling upload. The candidate private filesystem belongs to infrastructure. Keep the deployment and consistency mechanism in proposed ADR-0017.

## Product Acceptance

Use the [mobile journey and acceptance matrix](drafts/design/surfaces/documents.md). Qualify a managed PDF and an external reference with two distinct members. Show restriction, explicit read grant and live revocation. Test interrupted upload, retry, failed replacement and coordinated recovery in the first delivery. Test association and independent unlink in the separately scheduled Assets delivery. Route product and access decisions through [#247](https://github.com/juangcarmona/domusmind/issues/247) and storage and recovery through [#248](https://github.com/juangcarmona/domusmind/issues/248).

## Out of Scope

Defer Asset association until #235 provides an available authorized target slice. Defer other cross-context targets, image formats, OCR, full-text indexing, external-folder sync, assistant or MCP access to content, and automated expiry actions. Registering a reference opens the external provider under the member's own credentials. DomusMind performs no backend fetch or preview of that URL. Telegram attachment import follows accepted web upload under its own Product Change.
