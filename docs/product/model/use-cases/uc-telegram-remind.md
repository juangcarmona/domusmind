---
id: UC-TELEGRAM-REMIND
type: use-case
title: "Remind the family in time"
status: draft
primary-actor: ACT-TELEGRAM-PUBLICATION-SCHEDULER
supporting-actors:
  - ACT-TELEGRAM-BOT
bounded-context: BC-CHATS
governed-by:
  - BR-REMINDER-DELIVERY
  - BR-QUIET-HOURS
  - BR-TELEGRAM-CLOSED-AUDIENCE
  - BR-TELEGRAM-DELIVERY
uses-terms:
  - TERM-REMINDER
  - TERM-QUIET-HOURS
---

## Goal

The family remembers a Plan without anyone having to remind the others.

## Trigger

The time of a Plan reminder arrives.

## Preconditions

The Plan is scheduled. The family group is verified.

## Main Flow

1. DomusMind checks that the Plan still exists, its time and who takes part.
2. The bot publishes the reminder in the family group.
3. The delivery is recorded once.

## Alternative Flows

- The time falls in quiet hours: BR-REMINDER-DELIVERY says what happens.
- The reminder is late after an outage: it is sent and says so, if the Plan has not started.

## Failure Conditions

- The Plan was cancelled: nothing is sent.
- The group is paused: nothing is sent, and a manager can see why.
- The delivery is uncertain: it is not sent again automatically.

## Postconditions

The reminder appeared once, or the reason why not is known. No household record changed.
