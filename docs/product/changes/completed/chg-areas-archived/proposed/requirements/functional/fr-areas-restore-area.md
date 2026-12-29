---
id: FR-AREAS-RESTORE-AREA
type: functional-requirement
title: "Restore an archived Area as it was"
status: active
derived-from:
  - UC-AREAS-RESTORE-AREA
  - BR-AREAS-ARCHIVED-READ-ONLY
verification:
  - scenario-ref: SB-AREAS-RESTORE-AREA
  - scenario-ref: SB-AREAS-ARCHIVED-CHANGE-REFUSED
uses-terms:
  - TERM-AREA
---

## Requirement

The product MUST let the household restore an archived Area with its name, colour, Owner and Support. While it is archived, the product MUST show it as read-only and refuse any change to it.

## Rationale

Areas come back with the seasons and with the projects of the household.
