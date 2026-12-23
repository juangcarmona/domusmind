---
id: FR-AGENT-MEMORY
type: functional-requirement
title: "Keep agent memory useful, current and removable"
status: draft
derived-from:
  - UC-CONTINUE-AGENT-WORK
  - BR-MEMORY-IS-NOT-AUTHORITY
  - BR-REMOVAL-SURVIVES-RESTORE
verification:
  - scenario: "Two sessions with different models exchange a handoff; the second receives every listed entry and none of the first session's private notes."
  - scenario: "A handoff lists an entry that has expired; it is reported as incomplete."
  - scenario: "An older backup is restored; withdrawn, expired and revoked memories stay unavailable."
  - scenario: "A household record is corrected; a memory that came from it is not used until it is checked."
  - scenario: "A result is acknowledged by its recipient; it is still a proposal until an authorized person accepts it."
uses-terms:
  - TERM-AGENT-MEMORY
---

## Requirement

The product MUST store agent memory by type, with owner, source, audience and end date, and apply BR-MEMORY-IS-NOT-AUTHORITY on every read. Listing and direct reading of memory MUST work without a model. A handoff MUST be delivered complete, not as a selection of similar passages.

How memory learns that household information changed is not decided. Until it is, agent memory MUST NOT hold household facts as current truth.

## Rationale

Continuity saves the owner from repeating context. Unmarked, outdated memory would cost more than it saves.
