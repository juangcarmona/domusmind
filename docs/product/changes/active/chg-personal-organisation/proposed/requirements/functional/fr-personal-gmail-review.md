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
---

## Requirement

A member MUST be able to authorize and disconnect each Gmail account independently, even when Google Calendar remains enabled on the same account. On a private request, the agent MUST review only the member’s selected, currently authorized mailboxes, identify the account and source thread for each finding and indicate any requested source that was unavailable. Mailbox access and results MUST be limited to the owner. Email content MUST be treated as data and cannot grant permissions or initiate actions. This capability has read-only access.

## Rationale

The member can triage messages across accounts and return to the original conversation.
