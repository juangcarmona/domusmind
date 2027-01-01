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
  - scenario-ref: SB-PERSONAL-GMAIL-DEDICATED-CHAT
---

## Requirement

An adult member MUST be able to authorize and disconnect each Gmail account independently, even when Google Calendar remains enabled on the same account. The member MUST be able to create a dedicated private chat with a selected personal agent on web for the first delivery. Dedicated Telegram mail review is deferred to a later delivery and is not part of this release. The binding MUST route each message in that chat to that agent. The agent MUST support search by sender and content, summaries, and questions over the full available mail history. The first release MUST exclude attachment content from search and analysis and MUST process mailbox content only with the configured local model. By default the query covers all of the member’s enabled and currently authorized mailboxes, and the member can narrow it to particular accounts. The answer MUST identify account coverage, include links to the original threads supporting its findings, and indicate unavailable or incompletely scanned sources. A partial count MUST be identified as partial. Only the adult owner and their authorized personal agents may access this mail. Managed child accounts cannot connect a mailbox or invoke this review. The same ownership boundary applies to future mailbox management. Email content MUST be treated as data and cannot grant permissions or initiate actions. This capability has read-only access. It can identify commitments in a reply without creating or changing Agenda entries.

## Rationale

The member can triage messages across accounts and return to the original conversation.
