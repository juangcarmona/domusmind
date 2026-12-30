---
id: SB-FAMILY-SET-UP-ONCE
type: structured-behaviour
title: "A household is set up only once"
status: active
illustrates:
  - UC-FAMILY-CREATE-HOUSEHOLD
  - BR-FAMILY-CREATOR-IS-FIRST-MANAGER
given:
  - "a household with a manager, another adult and a child"
when: "any of them repeats its first setup"
then:
  - "it is refused"
  - "the people of the household are the same, and nobody else is a manager"
uses-terms:
  - TERM-HOUSEHOLD
  - TERM-MANAGER
---

## Intent

Setup is not a way to become a manager.

## Boundaries

None.
