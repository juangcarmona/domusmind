---
id: BR-CALENDAR-ONE-CONNECTION-PER-ACCOUNT
type: business-rule
title: "One active connection per person and provider account"
status: active
uses-terms:
  - "TERM-EXTERNAL-CALENDAR-CONNECTION"
provenance:
  source: "openspec/specs/calendar/spec.md (Outlook Account Connection); docs/_legacy/04_contexts/calendar.md (External Calendar Connection Integrity); docs/_legacy/06_interfaces/external-calendar-api.md (Connect Outlook account, 409)"
  confidence: "high"
  recovered-from: "documentation"
---

## Rule

A person may have several external calendar connections, but not two active connections to the same provider account (observed: calendar spec; legacy calendar.md). Connecting the same account again MUST use the connection that exists, with its calendars and sharing choices, and MUST NOT create another one. An account that is connected to somebody else in the product MUST be rejected.

## Rationale

Duplicate connections would import every entry twice (inferred).

## Examples

- The authorization of the work Outlook of Ana has expired. She connects the same account again: her connection works again with the calendars that she had chosen.
- Luis tries to connect the account that Ana has connected: rejected.
- Ana connects her work and her personal Outlook accounts: allowed (inferred from "zero to many" connections).

## Exceptions

None.
