---
id: SB-LISTS-PRIVATE-AGENDA
type: structured-behaviour
title: "Dated private items stay in their creator Agenda"
status: active
illustrates:
  - UC-LISTS-MAKE-LIST-PRIVATE
  - BR-LISTS-PRIVATE-LIST
given:
  - "Mira has an active private list with due, reminder or repeat occurrences in the viewed period"
when: "Mira and Noel view Member and Household Agendas"
then:
  - "eligible occurrences appear only in Mira Member Agenda"
  - "Household scope and counts exclude them even for Mira"
  - "Noel Member Agenda excludes them"
  - "clearing timing, checking and archiving still follow existing projection rules"
---

## Intent

Dated private items stay in their creator Agenda.

## Boundaries

Existing action, lifecycle, agent-grant and conversation-audience rules continue to apply.
