---
id: FR-CHAT-ASK-ASSISTANT
type: functional-requirement
title: "Answer and act in private conversations with the agents"
status: active
derived-from:
  - UC-CHAT-ASK-ASSISTANT
  - BR-FAMILY-ACTION-CONFIRMATION
verification:
  - scenario-ref: SB-CHAT-PRIVATE-STAYS-PRIVATE
  - scenario: A member asks a question without any mention; the agents answer in the same conversation from information the member may access.
  - scenario: A member asks to add milk in Chats and in the group; both are applied at once with Undo and leave the list in the same state.
  - scenario: A member asks in Chats for a Plan; it is created only after one confirmation.
  - scenario: No authorized query result answers the question; the assistant says it cannot answer from available information.
  - scenario: The agents are unavailable; the message is kept, nothing changes and the member is told.
uses-terms:
  - TERM-CHAT-MESSAGE
  - TERM-ASSISTANT-RESPONSE
  - TERM-FAMILY-ACTION-OFFER
  - TERM-ASSISTANT-PROVIDER-TARGET
---

## Requirement

A member MUST be able to ask the household's agents questions and request supported changes in a private conversation in the web app. The supported changes and their rules MUST be the same as in the family group (FR-TELEGRAM-HOUSEHOLD-ACTIONS, BR-FAMILY-ACTION-CONFIRMATION), except where an accepted rule allows a change in only one of them. The family action policy and the group audience do not apply there.

Answers MUST use only current information that this member may access, say where it comes from, and identify the agent and provider that handled them, including any fallback. The agents MUST NOT forward anything from the conversation to the group or another conversation, or show it to anyone whom BR-CHAT-MEMBER-ACCESS does not allow. The only exception is a remembered fact, as BR-REMEMBERED-FACTS allows.

## Rationale

Some questions are not for the whole family. The owner wants the agents inside DomusMind, and one set of rules is easier to trust than two.
