---
id: SB-PERSONAL-GMAIL-DEDICATED-CHAT
type: structured-behaviour
title: A dedicated chat routes successive questions to the owner’s agent
status: active
illustrates:
  - UC-PERSONAL-GMAIL-REVIEW
given:
  - "the member has bound a dedicated private chat to their personal agent"
  - "the member has authorized Gmail for that agent"
when: "the member asks about an insurance reply and follows up without naming the agent"
then:
  - "the same personal agent handles both messages"
  - "matching answers link to the original thread"
  - "the agent skips attachment contents"
---

## Intent

The member can talk naturally with the selected agent about their mail.

## Boundaries

Run the scenario on web for the first delivery. Telegram mail review remains deferred. A destination that is shared or whose owner binding cannot be verified grants no mailbox access.
