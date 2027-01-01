---
id: SB-LISTS-PRIVATE-CONVERSATIONS
type: structured-behaviour
title: "Agents and Telegram preserve the current private audience"
status: active
illustrates:
  - UC-LISTS-MAKE-LIST-PRIVATE
  - BR-LISTS-PRIVATE-LIST
given:
  - "Mira has a private list"
  - "an agent has an admitted request or current grant covering Mira list"
when: "the agent prepares an answer or notice for a Telegram conversation"
then:
  - "a private answer is permitted only when current requester, grant and every recipient may receive it"
  - "a family-group request or notice reveals no private list content or metadata to unauthorized recipients"
  - "mentioning the bot, remembered content or another agent message grants no access"
---

## Intent

Agents and Telegram preserve the current private audience.

## Boundaries

Existing action, lifecycle, agent-grant and conversation-audience rules continue to apply.
