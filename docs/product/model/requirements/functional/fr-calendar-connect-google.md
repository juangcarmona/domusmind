---
id: FR-CALENDAR-CONNECT-GOOGLE
type: functional-requirement
title: Import selected Google calendars into the personal Agenda
status: active
derived-from:
  - UC-CALENDAR-CONNECT-GOOGLE
verification:
  - scenario-ref: SB-AGENDA-GOOGLE-AND-OUTLOOK
---

## Requirement

An adult member MUST be able to connect several Google accounts independently of mail authorization, select calendars for read-only import and see their entries in the same personal Agenda as Outlook. Entries MUST retain their provider and calendar origin. Agenda MUST indicate an unavailable or stale source independently. Newly selected Google calendars MUST be shared with the household by default, as Outlook calendars are. Existing explicit audience choices MUST be retained. The owner MUST be able to exclude each calendar, include it in their personal Agenda only, or also include it in the household’s Agenda views. Household visibility MUST respect provider privacy, the calendar’s detail setting and any event-level detail override. Other members MUST NOT see entries from an owner-only calendar. Managed child accounts cannot connect Google Calendar in this release.

## Rationale

Commitments in Google and Outlook can be reviewed together and traced to their sources.
