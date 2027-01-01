---
id: SB-LISTS-PRIVATE-WRITES
type: structured-behaviour
title: "Private-list writes require current access"
status: active
illustrates:
  - UC-LISTS-MAKE-LIST-PRIVATE
  - BR-LISTS-PRIVATE-LIST
given:
  - "Mira has a private list"
  - "Noel knows its list and item identifiers"
when: "Noel submits list or item writes directly or through an agent or Telegram"
then:
  - "the server refuses all changes without modifying the list or items"
  - "the refusal covers editing, adding, toggling, timing, reordering, removal, archive, restore, permanent deletion and visibility"
---

## Intent

Private-list writes require current access.

## Boundaries

Existing action, lifecycle, agent-grant and conversation-audience rules continue to apply.
