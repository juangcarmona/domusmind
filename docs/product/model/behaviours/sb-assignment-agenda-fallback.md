---
id: SB-ASSIGNMENT-AGENDA-FALLBACK
type: structured-behaviour
title: "Unverified Agenda text falls back to the full plain list"
status: draft
illustrates: [UC-MANAGE-RECURRING-AGENT-ASSIGNMENT, BR-RECURRING-AGENT-ASSIGNMENT]
given:
  - "The approved sources return a complete authorized Agenda with three entries"
  - "The agent is unavailable or its output omits, alters, duplicates or invents an entry"
when: "The scheduled result is due for the verified family group"
then:
  - "DomusMind sends the complete plain list with the three permitted entries and their times and participants"
  - "The unverified text and joke are withheld"
  - "The occurrence shows that the plain list was used"
uses-terms: [TERM-RECURRING-AGENT-ASSIGNMENT]
---

## Intent

Unverified Agenda text falls back to the full plain list.

## Boundaries

A valid source read is required. An unavailable source is a different outcome.
