---
id: SB-LISTS-ARCHIVED-LEAVES-AGENDA
type: structured-behaviour
title: "The dated items of an archived list leave the Agenda until it is restored"
status: active
illustrates:
  - UC-LISTS-ARCHIVE-LIST
  - UC-LISTS-RESTORE-LIST
  - BR-LISTS-AGENDA-PROJECTION
  - BR-LISTS-ARCHIVE-STATE
given:
  - "the list Camping has the item Torch, due on Friday"
  - "Torch appears in the Agenda on Friday"
when: "a person archives Camping, and later restores it"
then:
  - "Torch does not appear in the Agenda while Camping is archived"
  - "Torch appears on Friday again after Camping is restored"
uses-terms:
  - TERM-ARCHIVED-LIST
  - TERM-PROJECTED-LIST-ITEM
  - TERM-AGENDA
---

## Intent

The Agenda does not show something that nobody can complete.

## Boundaries

None.
