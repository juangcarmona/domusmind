---
id: JRN-ASK-THE-AGENTS-IN-PRIVATE
type: journey
title: "Settle something in private with the agents"
status: draft
primary-actor: ACT-HOUSEHOLD-MEMBER
steps:
  - use-case: UC-CHAT-ASK-ASSISTANT
  - use-case: UC-CHAT-USE-CONVERSATIONS
---

## Intended Outcome

A member gets an answer or a change without telling the whole family.

## Entry Conditions

The member has access to the household.

## Journey Narrative

1. Marcos opens Chats and asks whether he is free on Friday afternoon. The agents check the household Agenda and his own external calendar, which the group sees only as busy time.
2. He asks them to add a dentist appointment at 17:00. They show the Plan and he confirms once.
3. The next day he returns to the conversation and asks what they agreed. The Plan has moved since, and the agents give the current time.

## Variants and Branches

- He asks for milk on the shopping list: it is added at once with Undo, as in the group.
- He wants to tell the family: he writes in the group himself.
- The agents are unavailable: he uses the Agenda and Lists screens.

## Completion Conditions

He has his answer or his change, and nobody else saw the conversation. The Plan itself is visible under the usual Agenda rules.
