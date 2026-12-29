---
id: SB-TASKS-ARCHIVED-AREA-CLEARED
type: structured-behaviour
title: "Work loses its Area when the Area is archived"
status: active
illustrates:
  - BR-TASKS-ARCHIVED-AREA-CLEARED
  - UC-AREAS-ARCHIVE-AREA
given:
  - "a task and a routine belong to the Area Pets"
when: "a person archives Pets"
then:
  - "the task and the routine have no Area"
  - "the rest of both stays the same"
uses-terms:
  - TERM-TASK
  - TERM-ROUTINE
  - TERM-AREA
---

## Intent

Work does not depend on an Area that was put away.

## Boundaries

None.
