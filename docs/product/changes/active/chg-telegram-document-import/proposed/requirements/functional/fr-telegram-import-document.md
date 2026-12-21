---
id: FR-TELEGRAM-IMPORT-DOCUMENT
type: functional-requirement
title: Import one attachment after authenticated confirmation
status: active
derived-from: [UC-TELEGRAM-IMPORT-DOCUMENT]
verification:
  - scenario: "The active member’s confirmed import creates one available revision across duplicate updates and confirmations."
  - scenario: "Revoked linking, an unknown audience, an unbound member or interruption prevents an available document and a group receipt."
---

## Requirement

A real mention of the configured bot and an explicit import caption on an original PDF initiate a bounded review in the verified group. Download and custody require revalidated group and household authority, the sender’s active identity binding, and their authenticated confirmation of a private document. A fully validated revision becomes available after commit. Import status is visible in the sender’s Documents session.

## Rationale

The selection and successful transfer are separate facts. The accepted web journey determines when the original and its audience are available.
