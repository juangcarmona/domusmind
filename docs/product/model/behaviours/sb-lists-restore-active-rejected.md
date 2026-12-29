---
id: SB-LISTS-RESTORE-ACTIVE-REJECTED
type: structured-behaviour
title: "A list that is not archived cannot be restored"
status: active
illustrates:
  - UC-LISTS-RESTORE-LIST
  - BR-LISTS-ARCHIVE-STATE
given:
  - An active list exists
when: a person tries to restore it
then:
  - The restore is rejected
  - The list and its items stay as they were
uses-terms:
  - TERM-ARCHIVED-LIST
---

## Intent

Restore is only the way back from the archive.

## Boundaries

None.
