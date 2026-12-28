---
id: BR-CALENDAR-MEMBER-MANAGES-OWN-CONNECTIONS
type: business-rule
title: "People manage only their own external calendar connections; managers see others' status"
status: active
uses-terms:
  - "TERM-EXTERNAL-CALENDAR-CONNECTION"
  - "TERM-MANAGER"
provenance:
  source: "docs/_legacy/06_interfaces/external-calendar-api.md (Authorization and Scope); openspec/specs/calendar/spec.md (Outlook Account Connection, member-scoped); interview: product owner decision Q-0048 (E-0158)"
  confidence: "medium"
  recovered-from: "documentation"
---

## Rule

In Phase 1 each person manages their own provider credentials and connections (observed: external-calendar-api.md, Authorization and Scope). A household manager sees a summary of other people's external calendar connections, showing their status without including calendar entries in that summary, and cannot connect, configure, sync or disconnect them (decided: Q-0048).

## Rationale

Provider accounts are personal and often work accounts (inferred).

## Examples

- Ana cannot connect, configure or disconnect Leo's Outlook (observed: external-calendar-api.md, 403 cases).
- Ana, a household manager, sees that Leo's Outlook connection needs attention. She cannot manage his connection; the visibility of imported entries in Agenda follows BR-CALENDAR-SHARED-EXTERNAL-ENTRIES.

## Exceptions

Visibility of imported entries in the Agenda follows BR-CALENDAR-SHARED-EXTERNAL-ENTRIES; managers' access to a child's information follows BR-CHILD-INFORMATION-OPEN-TO-MANAGERS. Neither rule grants connection management.

The status summary a household manager sees of others' connections (decided: Q-0048). Which fields besides status the summary carries, and where it is shown, are not specified.
