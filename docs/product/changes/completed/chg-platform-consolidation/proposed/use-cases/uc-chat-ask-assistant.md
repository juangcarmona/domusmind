---
id: UC-CHAT-ASK-ASSISTANT
type: use-case
title: "Ask the household's agents in private"
status: active
primary-actor: ACT-HOUSEHOLD-MEMBER
bounded-context: BC-CHATS
governed-by:
  - BR-CHAT-MEMBER-ACCESS
  - BR-FAMILY-ACTION-CONFIRMATION
  - BR-INTERPRETATION-HAS-NO-AUTHORITY
  - BR-HOUSEHOLD-CONTENT-PROCESSING
uses-terms:
  - TERM-CHAT-THREAD
  - TERM-CHAT-MESSAGE
  - TERM-ASSISTANT-RESPONSE
  - TERM-FAMILY-ACTION-OFFER
  - TERM-ASSISTANT-PROVIDER-TARGET
---

## Goal

Ask the household's agents something in private, or have them make a change, without writing it in the family group.

## Trigger

A member writes to the agents in one of their conversations in Chats.

## Preconditions

The member is signed in and has access to the household.

## Main Flow

1. The member writes a question or request. No mention is needed. A child sees that household managers can read the conversation.
2. DomusMind works out what is asked and gives the agents only what this member may access.
3. For a question, the agents answer in the conversation and say where the answer comes from.
4. For a supported change, the same rules as in the group apply: small shopping changes are immediate with Undo, and a Plan is confirmed once.
5. The conversation shows the answer or the result, the agent and the provider that handled it.

## Alternative Flows

- The answer uses something only this member can see, such as their own external calendar: it may be included, because the conversation is theirs.
- The member wants others to see the answer: they ask in a Telegram conversation with those people. DomusMind does not forward it.
- Something is missing or ambiguous: the agents ask.

## Failure Conditions

- The agents cannot answer from the information allowed: they say so and invent nothing.
- The agents or models are unavailable: the message stays in the conversation, nothing changes, and the member is told.
- The change is not supported: the agents say so and link to the screen where the member can make it.

## Postconditions

Only this member can read the exchange, or also the household managers when the member is a child. A household change happened only if they asked for it.
