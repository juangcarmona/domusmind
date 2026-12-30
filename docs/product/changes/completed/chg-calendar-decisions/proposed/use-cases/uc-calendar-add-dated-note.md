---
id: UC-CALENDAR-ADD-DATED-NOTE
type: use-case
title: "Write a note on a day"
status: active
primary-actor: ACT-HOUSEHOLD-MEMBER
supporting-actors: []
bounded-context: BC-CALENDAR
governed-by: []
uses-terms:
  - TERM-HOUSEHOLD-TIMELINE
---

## Goal

Remember something about a day that is neither a plan nor work, for example the day on which the boiler was serviced.

## Trigger

A person wants to keep a fact with its date.

## Preconditions

- The person belongs to the household.

## Main Flow

1. The person chooses the day and writes the note.
2. DomusMind keeps it and shows it on that day of the household Agenda.

## Alternative Flows

None.

## Failure Conditions

- The note has no text: rejected.
- The person does not belong to the household: denied.

## Postconditions

- Everyone in the household sees the note on its day. No plan, task or list changed.
