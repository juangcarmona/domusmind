---
id: SB-LISTS-ARCHIVED-CHANGE-REFUSED
type: structured-behaviour
title: "An archived list keeps its name, kind, colour, Area and Plan"
status: active
illustrates:
  - UC-LISTS-ARCHIVE-LIST
  - BR-LISTS-ARCHIVED-READ-ONLY
given:
  - "an archived list is linked to a Plan"
when: "a person tries to rename it, or to change its kind, colour, Area or linked Plan"
then:
  - "the change is refused"
  - "the list stays as it was"
  - "the same change is accepted after the list is restored"
uses-terms:
  - TERM-ARCHIVED-LIST
  - TERM-LIST
---

## Intent

The list comes back as it was put away.

## Boundaries

Restoring and deleting an archived list are allowed.
