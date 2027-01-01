---
id: SB-LISTS-PRIVATE-CHILD-MANAGER
type: structured-behaviour
title: "Managers may read child lists without publishing or writing as the child"
status: active
illustrates:
  - UC-LISTS-MAKE-LIST-PRIVATE
  - BR-LISTS-PRIVATE-LIST
given:
  - "Ivo has the Child role and a private list"
  - "Celia is a household manager"
  - "Noel is not a manager"
when: "Celia inspects Ivo list and Member Agenda"
then:
  - "Celia may read under BR-CHILD-INFORMATION-OPEN-TO-MANAGERS"
  - "Ivo is told about manager access in child-friendly words"
  - "the list is not disclosed to Noel or the family group"
  - "the read exception grants no write as Ivo or visibility change"
  - "dated items do not enter Celia Member Agenda or Household Agenda"
---

## Intent

Managers may read child lists without publishing or writing as the child.

## Boundaries

Existing action, lifecycle, agent-grant and conversation-audience rules continue to apply.
