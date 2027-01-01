---
id: SB-LISTS-PRIVACY-CHANGED-PENDING-WORK
type: structured-behaviour
title: "Pending work rechecks visibility"
status: active
illustrates:
  - UC-LISTS-MAKE-LIST-PRIVATE
  - BR-LISTS-PRIVATE-LIST
given:
  - "Mira list was shared when an agent started an answer or notice for Noel"
when: "Mira makes it private before the result is disclosed or a write executes"
then:
  - "the next read, write and disclosure uses current privacy"
  - "pending work reveals no list content or metadata to Noel and performs no unauthorized write"
  - "the product does not claim to recall content already shared"
---

## Intent

Pending work rechecks visibility.

## Boundaries

Existing action, lifecycle, agent-grant and conversation-audience rules continue to apply.
