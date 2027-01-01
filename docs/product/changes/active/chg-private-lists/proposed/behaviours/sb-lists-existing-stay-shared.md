---
id: SB-LISTS-EXISTING-STAY-SHARED
type: structured-behaviour
title: "Existing lists remain shared"
status: active
illustrates:
  - UC-LISTS-MAKE-LIST-PRIVATE
  - BR-LISTS-PRIVATE-LIST
given:
  - "a household has existing shared lists, including lists without a known creator"
when: "private lists become available"
then:
  - "those lists remain shared"
  - "their items and ordinary shared-list access are preserved"
---

## Intent

Existing lists remain shared.

## Boundaries

BR-LISTS-PRIVATE-LIST remains the audience authority.
