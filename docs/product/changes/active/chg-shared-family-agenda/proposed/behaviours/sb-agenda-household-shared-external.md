---
id: SB-AGENDA-HOUSEHOLD-SHARED-EXTERNAL
type: structured-behaviour
title: Connected calendar entries appear in the shared family Agenda
status: active
illustrates:
  - UC-AGENDA-VIEW-HOUSEHOLD-AGENDA
  - BR-CALENDAR-SHARED-EXTERNAL-ENTRIES
given:
  - a household member has an eligible imported external calendar entry shown with its usual details
when: another household member opens the shared Agenda for its date
then:
  - the entry appears in the household view with its usual details
  - it is labelled as an imported read-only entry
uses-terms:
  - TERM-AGENDA
  - TERM-EXTERNAL-CALENDAR-ENTRY
  - TERM-AGENDA-SCOPE
---

## Intent

The family can coordinate using eligible connected calendar entries alongside other household commitments.

## Boundaries

Each member chooses a calendar default and can override it for an event; provider-marked private events are represented as busy time. A separate conversation audience does not inherit web disclosure automatically.
