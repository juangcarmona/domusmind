---
id: SB-ASSIGNMENT-SHARED-AGENDA
type: structured-behaviour
title: "One confirmation covers successive family Agenda editions"
status: draft
illustrates: [UC-MANAGE-RECURRING-AGENT-ASSIGNMENT, BR-RECURRING-AGENT-ASSIGNMENT]
given:
  - "A current household manager asks from Chats or Telegram for the daily family Agenda and a joke at 08:00 Europe/Madrid"
  - "The group is verified and eligible to receive the shown shared Agenda and permitted per-person projections"
  - "The preview shows sources and permitted detail, the next occurrences and group recipients, and sends nothing"
  - "The manager confirms the shown assignment"
when: "The next two eligible local days reach 08:00"
then:
  - "The group receives one publication for each day without another confirmation"
  - "Every permitted entry appears with its time and participants at the allowed level of detail"
  - "A joke is separate from the Agenda and private calendar details are never disclosed"
  - "Agents shows each work occurrence and its delivery status"
uses-terms: [TERM-RECURRING-AGENT-ASSIGNMENT]
---

## Intent

One confirmation covers successive family Agenda editions.

## Boundaries

Verify both scheduled editions against the same confirmation and two separate checked Agenda snapshots.
