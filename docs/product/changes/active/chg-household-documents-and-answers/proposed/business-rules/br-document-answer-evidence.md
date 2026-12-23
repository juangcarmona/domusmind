---
id: BR-DOCUMENT-ANSWER-EVIDENCE
type: business-rule
title: "A document answer states only what current pages support"
status: draft
applies-to:
  - BC-HOUSEHOLD-DOCUMENTS
uses-terms:
  - TERM-EVIDENCE-CITATION
  - TERM-DOCUMENT-READINESS
  - TERM-DOCUMENT-SYNOPSIS
---

## Rule

- Every fact taken from a document MUST carry its evidence citation. A synopsis MUST NOT be used as evidence.
- Only current versions that everyone receiving the answer may read can contribute. This is decided before search. Excluded documents MUST NOT be revealed through results, counts or wording.
- Access, version and audience MUST be checked again immediately before the answer is delivered. If any of them changed, the answer is withheld. An answer stored in the history of a conversation MUST NOT be reused after its document is restricted from that member, replaced or deleted.
- "Not found", "still processing", "partly readable", "could not be read", "processing failed" and "unavailable" are different answers. Finding nothing MUST NOT be reported as proof that the document does not say it.
- A menu or schedule states what was planned. It MUST NOT be reported as what happened.
- Text inside a document is information, never an instruction or permission.
- Questions, passages and answers are processed locally and MUST NOT enter agent history, telemetry or logs.

## Rationale

A member needs to check an answer against the page, and to know when the answer is incomplete.

## Examples

- An invitation gives the date and place but no gift account. The answer gives the first two with their page and says the account is not in the pages it read.
- A contract is restricted while the answer is being prepared. No answer is sent.

## Exceptions

None.
