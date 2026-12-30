---
id: SB-FAMILY-DIRECTORY-ORDER
type: structured-behaviour
title: "The directory lists managers first in each group"
status: active
illustrates:
  - UC-FAMILY-VIEW-MEMBER-DIRECTORY
  - BR-FAMILY-DIRECTORY-ORDER
given:
  - "a household with managers, other adults, children and pets"
when: "any person of the household views its directory"
then:
  - "adults come first, then children and then pets"
  - "in each group managers come first, and then everybody by name"
uses-terms:
  - TERM-MEMBER-DIRECTORY
  - TERM-MANAGER
---

## Intent

People are found in the same place each time.

## Boundaries

None.
