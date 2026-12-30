---
id: SB-FAMILY-LAST-MANAGER-STAYS
type: structured-behaviour
title: "The only manager who can enter keeps the role"
status: active
illustrates:
  - UC-FAMILY-UPDATE-MEMBER-DETAILS
  - BR-FAMILY-KEEPS-A-MANAGER
given:
  - "Ana is the only manager with active access"
  - "another manager has a pending invitation"
when: "Ana gives up the role, before and after the other manager accepts"
then:
  - "the first time it is refused, and Ana stays a manager"
  - "the second time Ana is no longer a manager"
uses-terms:
  - TERM-MANAGER
  - TERM-MEMBER-ACCESS
---

## Intent

Somebody can always administer the household.

## Boundaries

None.
