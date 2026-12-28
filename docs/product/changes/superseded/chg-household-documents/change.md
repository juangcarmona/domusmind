---
id: CHG-HOUSEHOLD-DOCUMENTS-001
type: product-change
title: Store, find and safely share household documents
status: superseded
base-revision: a3a7b3004c65b05cb65a1ec3fe7f17ec418e86a7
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
  reason: The scope now includes Household Documents. Existing Agenda, Telegram, Assets, identity and other linking
    or ownership behavior remains as accepted.
---

## Problem

The accepted Household Assets model supports authorized paperwork references for an asset. Household members also need to keep and find documents that have no asset, such as a school menu, and sometimes need DomusMind to hold the original.

## Intended Product Outcome

Through the authenticated mobile web, a member can upload and later open a supported original, or register an HTTPS reference to a file held by its external provider. The first delivery proposes a PDF-only upload and a metadata-only reference. It can be accepted independently of Household Assets. New uploads clearly default to family documents, with automatic indexing and current-family access. Existing Adult managers administer sharing, restriction and deletion. An explicit private path and all existing private/selected-reader rows retain their prior policy; migration does not publish them. Conversation takes place through the separately approved Telegram/agent capability. Asset visibility never grants document access.

Household Documents owns Document identity, metadata, revisions, document grants, and typed Document associations. Household Assets retains the Asset and the meaning of its paperwork, obligations and history. The accepted reference-only Asset Document behavior remains the first Assets release. An association created after Documents is available joins the two authorizations and refers to a Document by identity. It duplicates neither bytes nor sensitive metadata. Removing the association preserves the Document, Asset history and external original. Direct access to a Document still goes through its own policy.

## Reconciliation

Retain the IDs and proposed context from [draft PR #246](https://github.com/juangcarmona/domusmind/pull/246) at head `bb834cd71eaa26ed871c2a4573e43bce41d15b17`. The [review delta and decision table](drafts/reconciliation-pr-246.md) traces this candidate to that exact head and the existing [Documents epic #245](https://github.com/juangcarmona/domusmind/issues/245). The attachment's custody and disclosure rules map to the proposed Documents access, upload and association artifacts here. This proposed revision retires three overlapping low-confidence entries from the live Roadmap draft. The reviewed base revision retains their original text. BC-DOCUMENTS maps to BC-HOUSEHOLD-DOCUMENTS, TERM-IMPORTANT-DOCUMENT to TERM-DOCUMENT, and UC-ROADMAP-TRACK-IMPORTANT-DOCUMENTS to the dedicated upload and retrieval use cases. Apply at most one Documents definition.

[CHG-HOUSEHOLD-ASSETS-001](../../completed/chg-household-assets/change.md) is already accepted. [#360](https://github.com/juangcarmona/domusmind/issues/360) covers reference-only paperwork. [#252](https://github.com/juangcarmona/domusmind/issues/252) covers the candidate typed link from a Document to an Asset once the target can be resolved and authorized. Use [#362](https://github.com/juangcarmona/domusmind/issues/362) for its exposure in the Asset inspector. The synthetic candidate now has an authorized target from the delivered #356/#357 code. Review the projection and production acceptance in [#247](https://github.com/juangcarmona/domusmind/issues/247).

## Rationale

The same library serves a shared menu and restricted paperwork. An owned original can be retrieved without relying on search infrastructure. A provider-controlled reference preserves the provider’s access decision.

## Affected Product Areas

The core delivery covers Household Documents, its authenticated library and current household access. The optional pilot includes the typed link to Household Assets and the inspector projection.

## Candidate readiness

| Scope | Candidate and remaining work |
| --- | --- |
| Proposed target | Manage access and the complete document lifecycle. [FR-DOCUMENTS-VERSIONS-AND-LIFECYCLE](proposed/requirements/functional/fr-documents-versions-and-lifecycle.md) now proposes current-revision replacement and deletion without an archive or restoration screen, reflecting the owner decisions of 22 December 2026. The requirement and the Product Change remain drafts. |
| Core implementation | On mobile, upload and download a PDF, record an HTTPS reference, find by title, manage explicit readers, and replace the PDF without losing the previous bytes. The download checks the member and the current file revision; asking for a superseded revision returns a conflict. The implementation adds administrator deletion with technical tombstones and retryable permanent source retirement; there is no history browser, archive or user restoration action. |
| Optional pilots | An authorized Document can link to an Asset from #235 and appear under that Asset for current readers. An explicitly enrolled PDF can be searched via Yaker against its exact published revision and page map. Both were qualified with synthetic data. Attachment import from an explicit Telegram request has its own proposed Product Change and activation. |
| Scanned PDF | A synthetic PDF of a single image passed the mobile upload and byte-for-byte download. It remains findable by title, and the content search reports that it has no extractable text. The pilot does not perform OCR. |
| Input and custody | Qualification covers synthetic files only. PdfPig performs synchronous structural parsing in the application process, without internal isolation or malware scanning. The private volume holds original and retained bytes; PostgreSQL holds revisions and grants. Decide how to handle real input and protect originals and derivatives at rest before accepting real custody. |

## Open Questions

Resolve these decisions before promotion beyond the synthetic profile.

1. Confirm formats and quotas, handling of active or hostile PDFs, the process isolation/resource budget and the scanning or quarantine policy. The [synthetic qualification](drafts/synthetic-pilot.md) records the current limits and the behavior of an image-only PDF.
2. The owner chose administrator sharing/revocation and deletion without archive. Reconcile retained replacement bytes and operational backup expiry in [#247](https://github.com/juangcarmona/domusmind/issues/247). Preserve the current download policy until these decisions are approved.
3. Approve protection at rest and key custody, the operator responsible for the private Node-Home volume, and RPO/RTO in [#248](https://github.com/juangcarmona/domusmind/issues/248) and [proposed ADR-0017](../../../../architecture/09-architecture-decisions/archive/ADR-0017-own-documents-and-project-search.md). Qualify a coordinated DB/volume restore, reapply later permission changes and reconcile Yaker withdrawals before restoring search.
4. Record the pinned image and additive migrations, the tested backup and rollback, and the flags selected for each optional surface. Qualify the exact candidate before enabling real data or Telegram intake. See [infra.homelab #25](https://github.com/juangcarmona/infra.homelab/pull/25).

## Product Acceptance

Use the [mobile journey and acceptance matrix](drafts/design/surfaces/documents.md). Qualify a managed PDF and an external reference with two distinct members. Show restriction, explicit read grant and live revocation. Test interrupted upload, retry, failed replacement and coordinated recovery in the first delivery. Review the independently qualified Asset association and unlink against its joint acceptance criteria. Route product and access decisions through [#247](https://github.com/juangcarmona/domusmind/issues/247) and storage and recovery through [#248](https://github.com/juangcarmona/domusmind/issues/248).

## Out of Scope

Other cross-context targets, image uploads, OCR for indexed evidence, external-folder sync, general assistant or MCP access to content, and automated expiry actions remain outside this delivery. Registering a reference opens the external provider under the member's own credentials. DomusMind performs no backend fetch or preview of that URL. Telegram attachment import follows accepted web upload under its own Product Change.


## Owner-directed family administration increment — proposed

The 22 December owner decisions select automatic family indexing at upload, current-member family access, existing Adult-manager administration, immediate revocation/deletion for future answers and no document archive. Preserve all old private/explicit-grant rows as such. New family documents can be restricted; the uploader has no unrevocable private-owner bypass in that scope. A retained filesystem deletion/permission ledger intersects database access after recovery; positive grants are never issued by the ledger alone. Permanent source retirement uses a distinct Yaker receipt; unsupported servers keep retirement pending and the application keeps the document unavailable. The owner retains their recovery key; no independent custodian role is required. The optional server-local fallback remains undecided. This increment and its ADR remain proposals, not accepted model changes or permission to deploy.

## Owner-directed automatic synopsis increment — 22 December 2026

The owner authorized automatic background synopses, editable under the current document management policy and bound to the exact revision and current permissions. The metadata requirement now covers this increment. Native text and bounded rendered PDF pages may be processed by the approved local workload; direct image uploads and replacing indexed source text with generated descriptions remain outside this increment. This source candidate leaves model enrollment and deployment to the platform's explicit release approval.

## Next ingestion increment

DomusMind should own local PDF rendering, OCR, layout extraction and the citation map. Run the proposed experiment at the existing ingestion boundary with bounded page count, time and memory. Keep the original unchanged and publish only derived text under a new extraction profile and exact revision. Yaker owns indexing and revision retirement. Herd receives authorized excerpts for answers.

Record coverage per original revision independently of retrieval readiness. Track pages with usable text and pages still unresolved. Keep legacy coverage unknown. Preserve typed failures with a safe stage, code and retryability. A ready Yaker operation establishes that its published passages are searchable. It cannot certify complete extraction or the layout of a table.

Qualify a synthetic school calendar with native and scanned pages, neighboring days and two diets. Require an exact civil date, menu variant, dish and current page citation for an answer. Missing or ambiguous cells must report insufficient evidence or partial coverage. Include interrupted extraction, inaccessible originals and retirement of the previous revision. OCR is a proposed follow-up.

## Delivery tracking

<https://github.com/juangcarmona/domusmind/issues/245>

## Consolidated planning

The owner selected one DomusMind platform and monorepo in [#442](https://github.com/juangcarmona/domusmind/issues/442). CHG-PLATFORM-CONSOLIDATION and its source map preserve and refine this proposal. Supersession does not mean every historical idea is accepted, implemented or removed from the current product.
