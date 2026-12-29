---
id: SB-AREAS-RESTORE-AREA
type: structured-behaviour
title: "A restored Area comes back as it was"
status: active
illustrates:
  - UC-AREAS-RESTORE-AREA
  - BR-AREAS-ARCHIVED-READ-ONLY
given:
  - "an archived Area with a colour, an Owner and a Support person"
when: "a person restores it"
then:
  - "the Area is among the active ones again"
  - "its name, colour, Owner and Support are the same"
  - "an Area that is not archived cannot be restored"
uses-terms:
  - TERM-AREA
  - TERM-AREA-OWNER
  - TERM-AREA-SUPPORT
---

## Intent

Putting an Area away has no cost.

## Boundaries

None.
