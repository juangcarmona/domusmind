---
id: SB-AREAS-FILTER-UNOWNED
type: structured-behaviour
title: "The unowned filter shows only the gaps"
status: active
illustrates:
  - UC-AREAS-REVIEW-OWNERSHIP
given:
  - "a household has owned and unowned Areas"
when: "a person applies the unowned filter"
then:
  - "only the Areas without an Owner appear"
uses-terms:
  - TERM-AREA
  - TERM-OWNERSHIP-GAP
---

## Intent

The household can go through its gaps.

## Boundaries

None.
