---
id: SB-AGENDA-SCOPE-KEEPS-MODE-AND-DATE
type: structured-behaviour
title: "Changing the scope keeps the mode and the date"
status: active
illustrates:
  - UC-AGENDA-NAVIGATE
  - BR-AGENDA-SCOPE-SWITCH-KEEPS-CONTEXT
given:
  - "a person looks at next week for the household, in Week mode"
when: "they choose Marta, and then the household again"
then:
  - "the same week of Marta appears, in Week mode"
  - "the same week of the household appears again"
uses-terms:
  - TERM-AGENDA
  - TERM-AGENDA-SCOPE
  - TERM-AGENDA-MODE
---

## Intent

A person compares the household and somebody in it over the same days.

## Boundaries

None.
