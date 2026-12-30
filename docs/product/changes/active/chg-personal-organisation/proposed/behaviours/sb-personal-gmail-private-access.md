---
id: SB-PERSONAL-GMAIL-PRIVATE-ACCESS
type: structured-behaviour
title: Only the account owner can review Gmail
status: active
illustrates:
  - UC-PERSONAL-GMAIL-REVIEW
given:
  - "a member has authorized Gmail for private review"
  - "another member is present in the conversation"
when: "the agent is asked to review the owner’s email"
then:
  - "no mailbox is read"
  - "a household agent or another member’s agent cannot use this permission"
  - "no contents or connection details reach the conversation"
---

## Intent

A mailbox connection does not confer access on another member or on a shared conversation.

## Boundaries

The same denial applies to mailbox review requested through a managed child account.
