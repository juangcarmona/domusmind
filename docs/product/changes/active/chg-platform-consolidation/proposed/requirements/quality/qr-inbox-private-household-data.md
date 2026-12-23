---
id: QR-INBOX-PRIVATE-HOUSEHOLD-DATA
type: quality-requirement
title: Protect raw Inbox notes and interpretations
status: active
quality-attribute: security
applies-to:
  - UC-INBOX-CAPTURE-AND-REVIEW
verification:
  - scenario-ref: SB-INBOX-UNAUTHORIZED-PROPOSAL
  - scenario: A member of another household cannot retrieve an archived note or its proposals.
uses-terms:
  - TERM-INBOX-ITEM
  - TERM-INBOX-PROPOSAL
---

## Requirement

Raw Inbox text, interpretation results and proposals MUST be accessible only to authorized members of their household. An archived note keeps the record of the provider that interpreted it. A proposal MUST NOT grant access to information beyond the household member's existing permissions. Credentials MUST remain secret and MUST NOT be retrievable by ordinary household members.

## Measurement

- An unrelated household cannot retrieve an Inbox item or its proposals.
- An unauthorized member cannot approve a proposal.
- An archived interpretation still identifies the target that handled it and whether a fallback occurred.
- Provider credentials are not returned in clear text after saving.
