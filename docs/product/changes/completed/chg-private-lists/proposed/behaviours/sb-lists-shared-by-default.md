---
id: SB-LISTS-SHARED-BY-DEFAULT
type: structured-behaviour
title: "A new list is shared by default"
status: active
illustrates:
  - UC-LISTS-MAKE-LIST-PRIVATE
  - BR-LISTS-PRIVATE-LIST
given:
  - "Mira creates a list without choosing privacy"
when: "the household opens Lists"
then:
  - "the list is visible under ordinary shared-list permissions"
---

## Intent

A new list is shared by default.

## Boundaries

Existing action, lifecycle, agent-grant and conversation-audience rules continue to apply.
