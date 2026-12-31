---
id: SB-WEB-OLD-ADDRESS
type: structured-behaviour
title: "An old address leads to the new place"
status: active
illustrates:
  - UC-WEB-MOVE-BETWEEN-SURFACES
given:
  - "a person saved the address of Recipes before it became a section of Meals"
when: "they open it"
then:
  - "Meals opens on its Recipes section"
  - "the navigation marks Meals as the current surface"
---

## Intent

Links saved in browsers and sent in messages keep working.

## Boundaries

A person without permission for the new place is refused there as usual.
