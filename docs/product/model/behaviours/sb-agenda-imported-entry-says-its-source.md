---
id: SB-AGENDA-IMPORTED-ENTRY-SAYS-ITS-SOURCE
type: structured-behaviour
title: "An imported entry says where it comes from and is only read"
status: active
illustrates:
  - UC-AGENDA-INSPECT-ENTRY
  - BR-CALENDAR-EXTERNAL-ENTRIES-READ-ONLY
given:
  - "an Outlook event is shared with all its details, and another only as busy time"
when: "a person opens each one"
then:
  - "the first one says Outlook and offers to open it there"
  - "the second one offers nothing more than its time"
  - "neither can be edited"
uses-terms:
  - TERM-AGENDA
  - TERM-EXTERNAL-CALENDAR-ENTRY
---

## Intent

It is clear what belongs to the household and what comes from outside.

## Boundaries

None.
