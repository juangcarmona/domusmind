---
id: SB-CALENDAR-CONNECT-DUPLICATE-ACCOUNT
type: structured-behaviour
title: "Connecting the same Outlook account again uses the same connection"
status: active
illustrates:
  - "UC-CALENDAR-CONNECT-OUTLOOK"
  - "BR-CALENDAR-ONE-CONNECTION-PER-ACCOUNT"
given:
  - "a member has a connection to an Outlook account, and its authorization has expired"
  - "they had chosen two calendars"
when: "the member connects the same account again"
then:
  - "there is still one connection, and it no longer says that its authorization expired"
  - "it keeps the two calendars and refreshes them again by itself"
  - "another person who connects that account is rejected"
covers-transition:
  lifecycle: LC-EXTERNAL-CALENDAR-CONNECTION
  transition: REAUTHORIZE
uses-terms:
  - "TERM-EXTERNAL-CALENDAR-CONNECTION"
provenance:
  source: "openspec/specs/calendar/spec.md (Outlook Account Connection: Duplicate connection for the same account is rejected)"
  confidence: "high"
  recovered-from: "documentation"
---

## Intent

A person recovers an expired account in one step, without choosing everything again.

## Boundaries

None.
