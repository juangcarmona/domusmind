---
id: SB-AGENDA-ENTRY-OPENS-IN-PLACE
type: structured-behaviour
title: "An entry opens without leaving the Agenda"
status: active
illustrates:
  - UC-AGENDA-INSPECT-ENTRY
given:
  - "a plan appears in the day of the household"
when: "a person selects it on a desktop, closes it, and selects it on a phone"
then:
  - "on the desktop it opens beside the Agenda, ready to be edited"
  - "closing it leaves the Agenda as it was"
  - "on the phone it opens over the Agenda"
uses-terms:
  - TERM-AGENDA
  - TERM-PLAN
---

## Intent

Reading and correcting an entry is one step.

## Boundaries

None.
