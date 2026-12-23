---
id: UC-DOCUMENTS-UPLOAD-AND-DESCRIBE
type: use-case
title: Add a household document with useful details
status: draft
primary-actor: ACT-HOUSEHOLD-MEMBER
bounded-context: BC-HOUSEHOLD-DOCUMENTS
governed-by:
  - BR-DOCUMENT-HOUSEHOLD-BOUNDARY
  - BR-DOCUMENT-ACCESS-INTERSECTION
uses-terms:
  - TERM-DOCUMENT
  - TERM-DOCUMENT-ACCESS-POLICY
---

## Goal

Save useful family knowledge with its original and a clear audience, without per-question indexing setup.

## Trigger

A member receives a school menu, invitation, invoice, contract or other supported document.

## Preconditions

The member has current household access. PDF size, structural validation and storage limits are enforced.

## Main Flow

1. The family library clearly defaults to a family document. The member supplies a title, provenance and PDF.
2. The system validates and durably promotes an opaque immutable original, commits metadata and family-sharing intent, and records indexing work in the same transaction.
3. Current family members can retrieve the original independently of Yaker availability. Indexing starts or retries automatically after an outage or process restart. An independent durable synopsis job describes the exact file revision; current document managers can correct the description, and model retries preserve their corrections.
4. After the separately approved Telegram capability is active, members ask through Telegram and the agent layer retrieves only current, authorized family evidence with original/page citations.
5. A family administrator can later restrict sharing or delete the document from the same library.

## Alternative Flows

- An explicitly private upload retains private owner/reader access and is not automatically published as family knowledge. Existing private records are not backfilled.
- An HTTPS external reference keeps its bytes and access rules at the provider; no backend fetch, crawling or OCR is implied.
- An image-only PDF remains findable by title and downloadable, with an honest no-extractable-text status.

## Failure Conditions

Invalid identity, unsupported/oversized/malformed input and unavailable storage fail explicitly. A saved original is not rolled back because indexing is delayed. Stable request identity reconciles retries without duplicate originals. A superseded or deleted revision cannot become current evidence through stale work.

## Postconditions

The original and durable family indexing intent exist, or failure is explicit. No family upload is made dependent on a second indexing checkbox, group UUID or web-question panel.
