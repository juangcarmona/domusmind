---
id: SB-AREAS-ARCHIVED-CHANGE-REFUSED
type: structured-behaviour
title: "An archived Area refuses changes"
status: active
illustrates:
  - UC-AREAS-ARCHIVE-AREA
  - BR-AREAS-ARCHIVED-READ-ONLY
given:
  - "an archived Area"
when: "a person tries to change its name, colour, Owner or Support"
then:
  - "the change is refused"
  - "the Area stays as it was"
uses-terms:
  - TERM-AREA
---

## Intent

The Area comes back as it was put away.

## Boundaries

None.
