---
id: SB-FAMILY-DIRECTORY-ACTIONS
type: structured-behaviour
title: "The directory offers only what the viewer may do"
status: active
illustrates:
  - UC-FAMILY-VIEW-MEMBER-DIRECTORY
  - BR-FAMILY-MANAGERS-ADMINISTER
given:
  - "a household with a person without access, and a pet"
when: "a manager and a child view its directory"
then:
  - "the manager can edit permitted details for everybody and offer first access only to the person without it"
  - "the child can edit only their own details, and gives access to nobody"
uses-terms:
  - TERM-MEMBER-DIRECTORY
  - TERM-MEMBER-ACCESS
---

## Intent

Nobody finds a button that will be refused.

## Boundaries

None.
