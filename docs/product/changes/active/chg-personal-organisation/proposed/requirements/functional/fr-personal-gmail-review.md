---
id: FR-PERSONAL-GMAIL-REVIEW
type: functional-requirement
title: Review several Gmail accounts in private
status: active
derived-from:
  - UC-PERSONAL-GMAIL-REVIEW
verification:
  - scenario-ref: SB-PERSONAL-GMAIL-MULTIPLE-ACCOUNTS
  - scenario-ref: SB-PERSONAL-GMAIL-PRIVATE-ACCESS
  - scenario-ref: SB-PERSONAL-GMAIL-SENDER-FREQUENCY
---

## Requirement

A member MUST be able to authorize and disconnect each Gmail account independently, even when Google Calendar remains enabled on the same account. In the member’s personal chat, their own agent MUST support searching by sender and content and answering sender frequency questions over a defined period. By default the query covers all of the member’s enabled and currently authorized mailboxes, and the member can narrow it to particular accounts. The answer MUST identify account coverage, include links to the original threads supporting its findings, and indicate unavailable or incompletely scanned sources. A partial count MUST be identified as partial. Only the owner and their authorized personal agents may access this mail. The same ownership boundary applies to future mailbox management. Email content MUST be treated as data and cannot grant permissions or initiate actions. This capability has read-only access.

## Rationale

The member can triage messages across accounts and return to the original conversation.
