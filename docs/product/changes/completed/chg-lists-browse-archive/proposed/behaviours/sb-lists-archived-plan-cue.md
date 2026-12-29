---
id: SB-LISTS-ARCHIVED-PLAN-CUE
type: structured-behaviour
title: "A Plan does not show the cue of its archived list"
status: active
illustrates:
  - UC-LISTS-ARCHIVE-LIST
  - UC-LISTS-RESTORE-LIST
  - BR-LISTS-ARCHIVE-STATE
given:
  - "the Plan Beach trip is linked to the list Packing"
  - "the Plan shows the cue of Packing"
when: "a person archives Packing, and later restores it"
then:
  - "the Plan does not show the cue while Packing is archived"
  - "the link between the Plan and Packing stays"
  - "the Plan shows the cue again after Packing is restored"
uses-terms:
  - TERM-ARCHIVED-LIST
  - TERM-PLAN
  - TERM-AGENDA
---

## Intent

A list that was put away does not ask for attention from the Agenda.

## Boundaries

None.
