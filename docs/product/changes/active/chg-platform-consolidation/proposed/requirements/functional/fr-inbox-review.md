---
id: FR-INBOX-REVIEW
type: functional-requirement
title: "Keep Inbox notes and decisions as a readable archive"
status: active
derived-from:
  - UC-INBOX-CAPTURE-AND-REVIEW
  - BR-INBOX-REVIEW-AND-EXECUTION
verification:
  - scenario-ref: SB-INBOX-UNAUTHORIZED-PROPOSAL
  - scenario-ref: SB-INBOX-APPLIED-PROPOSAL-CANNOT-EXECUTE-AGAIN
  - scenario: A member opens an archived pending proposal; it shows as pending and no interface can approve it.
uses-terms:
  - TERM-INBOX-ITEM
  - TERM-INBOX-PROPOSAL
---

## Requirement

An authorized household member MUST be able to read each retained note, its proposals, whether each one is pending, applied or rejected, and a link to its result. The archive MUST NOT accept a capture, interpretation, refinement, approval or rejection, on any interface.

## Rationale

The records explain earlier decisions. A second approval path beside the family conversation would leave two sets of rules in force.
