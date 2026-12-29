---
id: SB-LISTS-PLAN-SHOWS-LIST-CUE
type: structured-behaviour
title: "A Plan shows a cue of its list, not the items"
status: active
illustrates:
  - UC-LISTS-SEE-ITEMS-IN-AGENDA
  - UC-AGENDA-VIEW-HOUSEHOLD-AGENDA
  - BR-LISTS-PLAN-LINK-DOES-NOT-PROJECT
given:
  - The Plan Beach trip is linked to the list Packing
  - Packing has four unchecked items without a date, and one checked
when: a person views the Agenda on the day of the trip and selects the cue of the Plan
then:
  - The Plan shows the name Packing and the number 4
  - The items of Packing do not appear in the Agenda
  - The cue opens Packing in Lists
uses-terms:
  - TERM-PLAN
  - TERM-LIST
  - TERM-AGENDA
---

## Intent

Reach the list of a Plan without turning the Agenda into a list of errands.

## Boundaries

None.
