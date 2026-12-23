---
id: BR-REMOVAL-SURVIVES-RESTORE
type: business-rule
title: "Removed and restricted content stays removed after a restore"
status: draft
applies-to:
  - BC-KNOWLEDGE
---

## Rule

- Deletion, restriction, withdrawal, expiry and revocation take effect at once for every read, search, answer and handoff.
- They MUST stay in effect after an index is rebuilt or an older backup is restored. Reads stay closed until the latest removal record has been applied. If that record is missing, they stay closed.
- A removal record alone never grants access.
- A source can be permanently retired, even before it is first published. Nothing can be published again under that identity. Ordinary withdrawal still allows a new version.
- Summaries and memories derived from a removed source are blocked with it.

## Rationale

People must be able to trust that something they removed does not return after a repair.

## Examples

- A contract is deleted on Tuesday and Monday's backup is restored on Wednesday. The contract does not appear.

## Exceptions

Text already delivered outside DomusMind cannot be recalled.
