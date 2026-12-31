---
id: UC-TELEGRAM-ASK
type: use-case
title: "Ask DomusMind a question in Telegram"
status: active
primary-actor: ACT-HOUSEHOLD-MEMBER
supporting-actors:
  - ACT-TELEGRAM-BOT
bounded-context: BC-CHATS
governed-by:
  - BR-TELEGRAM-CLOSED-AUDIENCE
  - BR-TELEGRAM-DELIVERY
  - BR-DIRECT-READS-WITHOUT-AGENTS
  - BR-AGENDA-ANSWER
  - BR-HOUSEHOLD-CONTENT-PROCESSING
  - BR-OWL-SPEAKS
uses-terms:
  - TERM-TELEGRAM-EXPLICIT-MENTION
  - TERM-TELEGRAM-GROUP-ANSWER
  - TERM-TELEGRAM-ATTRIBUTION
---

## Goal

Get a useful answer in the conversation where the question came up, suitable for everyone in it.

## Trigger

A linked member mentions the bot in one of the household's Telegram conversations, or writes to it in a conversation where they are the only person.

## Preconditions

Every person in the conversation is a known, linked member. The member may read what they ask for.

## Main Flow

1. DomusMind checks the member and the people in the conversation before any model is used.
2. It works out what is asked and which agent should answer.
3. It reads only what everyone in the conversation may see.
4. It answers there, as Owl. If someone asks who worked on it, Owl names the other agents.
5. The question and the answer are added to the history of that conversation.

## Alternative Flows

- The member writes /help: the bot answers with examples of what the group can ask and what has to be turned on first. It uses no model and gives no household information.
- The request depends on what was just being said: the agent opens the recent messages of that conversation, and its answer says so.
- A detail is still missing: the agent asks, and the same person answers by replying.
- The member asks for a change: UC-TELEGRAM-REQUEST-HOUSEHOLD-ACTION applies.
- The member asks about a day, or about the Agenda without a day: the agent gives the complete day in the form it finds most useful, by time or by person, and may add what matters in the next days. A member with nothing scheduled is free.
- The member asks about their own day: it includes all their connected calendars.
- The member asks about somebody else or the whole household: personal calendars appear only as busy time.
- Someone in the conversation may not read part of the answer: that part is left out, and the member is told that they can ask in Chats.

## Failure Conditions

- Interpretation is unavailable: the bot explains this and shows direct Agenda and shared-list controls.
- The information does not answer the question: the product says so and invents nothing.
- The people in the conversation cannot be confirmed: the bot explains that it is paused and gives no household information.
- A definite sending failure may be retried with the same result within policy; an uncertain one is not sent again automatically.

## Postconditions

No household record changed. Nothing from this conversation can appear in another, except a remembered fact, as BR-REMEMBERED-FACTS allows.
