---
id: UC-ASK-ABOUT-THE-HOME
type: use-case
title: "Ask about the state of a home"
status: draft
primary-actor: ACT-HOUSEHOLD-MEMBER
supporting-actors:
  - ACT-TELEGRAM-BOT
  - ACT-AGENT-WORKLOAD
bounded-context: BC-AGENTS
governed-by:
  - BR-CONFIGURED-IS-NOT-AUTHORIZED
  - BR-KNOWLEDGE-CLASSIFICATION
  - BR-AGENT-WORK-IS-GRANTED
  - BR-TELEGRAM-CLOSED-AUDIENCE
uses-terms:
  - TERM-INTEGRATION-CONNECTION
---

## Goal

Know a reading from one of the family's homes without opening another app.

## Trigger

A member asks in the family group, for example "¿qué temperatura hace en el salón?".

## Preconditions

The group audience is verified. The home has a verified connection. A manager has allowed readings from that home to be shared with the group; consent for the Agenda, lists or documents does not include them.

## Main Flow

1. The product works out the home, the room and what is being asked.
2. It reads the matching sensor.
3. It answers with the value, unit, home, room and when the sensor last reported.

## Alternative Flows

- Two homes have a living room, or a room has two sensors: the product asks which one.

## Failure Conditions

- The sensor is unavailable or its reading is old: the product says so. It never gives the outside temperature or a guess instead.
- The connection is down or not allowed: the product says the home cannot be read.
- The member asks to change something, such as the heating: the product says it cannot do that.

## Postconditions

Nothing in the home changed.
