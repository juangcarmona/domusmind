---
id: UC-ASK-ABOUT-THE-HOME
type: use-case
title: "Ask about the state of a home"
status: draft
primary-actor: ACT-HOUSEHOLD-MEMBER
supporting-actors:
  - ACT-TELEGRAM-BOT
  - ACT-AGENT-WORKLOAD
bounded-context: BC-HOMES-AND-OPERATION
governed-by:
  - BR-HOME-ACCESS
  - BR-CONFIGURED-IS-NOT-AUTHORIZED
  - BR-TELEGRAM-CLOSED-AUDIENCE
  - BR-CHAT-MEMBER-ACCESS
  - BR-KNOWLEDGE-CLASSIFICATION
uses-terms:
  - TERM-INTEGRATION-CONNECTION
---

## Goal

Know what is happening in one of the family's homes without opening another app.

## Trigger

A linked member asks in a Telegram conversation or in Chats, for example "¿qué temperatura hace en el salón?" or "¿hay alguien en casa?".

## Preconditions

A manager has opened the home to the family and has not restricted what is asked. In Telegram, everyone in the conversation is a known, linked member.

## Main Flow

1. The product works out the home, the room and what is being asked.
2. It reads the matching sensor, device or camera.
3. It answers with the value or image, the home, the room and when it was last reported.

## Alternative Flows

- Two homes have a living room, or a room has two sensors: the product asks which one.

## Failure Conditions

- The sensor is unavailable: the product says so. It never gives the outside temperature or a guess instead.
- The last reading is from some time ago: the product gives it with its time. No age makes it count as old.
- A manager restricted it: the product says that it is not available.
- Nobody has classified it yet: the product says that it is not available until a manager classifies it.
- The home cannot be reached: the product says so. Presence is then unknown, not "nobody".

## Postconditions

Nothing in the home changed.
