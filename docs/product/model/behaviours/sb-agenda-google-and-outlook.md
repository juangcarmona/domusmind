---
id: SB-AGENDA-GOOGLE-AND-OUTLOOK
type: structured-behaviour
title: A member sees Google and Outlook calendars in Agenda
status: active
illustrates:
  - UC-CALENDAR-CONNECT-GOOGLE
given:
  - "the member has selected calendars across three Google accounts and an Outlook account"
  - "one Google calendar refresh has failed"
  - "one selected calendar is visible only to the owner and another is shared with reduced detail"
when: "the member opens their personal Agenda"
then:
  - "entries from successful sources are shown with their origins"
  - "the failed source is identified with its freshness"
  - "imported entries remain read-only"
  - "on a household Agenda read the owner-only calendar is absent and the shared calendar uses its allowed detail"
---

## Intent

Agenda combines selected sources and makes a gap visible.

## Boundaries

The scenario covers the member’s current source access.
