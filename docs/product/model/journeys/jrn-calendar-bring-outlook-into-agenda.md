---
id: JRN-CALENDAR-BRING-OUTLOOK-INTO-AGENDA
type: journey
title: "Bring my Outlook calendar into my Agenda"
status: active
primary-actor: "ACT-HOUSEHOLD-MEMBER"
steps:
  - use-case: "UC-CALENDAR-CONNECT-OUTLOOK"
  - use-case: "UC-CALENDAR-CONFIGURE-EXTERNAL-CALENDAR"
  - use-case: "UC-CALENDAR-SYNC-EXTERNAL-CALENDAR"
  - use-case: "UC-AGENDA-VIEW-MEMBER-AGENDA"
  - use-case: "UC-CALENDAR-REFRESH-EXTERNAL-CALENDARS"
provenance:
  source: "openspec/specs/calendar/spec.md (Outlook Account Connection through Member Agenda Projection); docs/_legacy/06_interfaces/external-calendar-api.md (Endpoint Catalog); docs/_legacy/00_product/surfaces/agenda.md (External calendar entry rules); owner clarification 28 December 2026 (shared external entries)"
  confidence: "medium"
  recovered-from: "documentation"
---

## Intended Outcome

A person brings eligible Outlook commitments into the shared family and individual Agenda alongside household plans, tasks and routines, with the appropriate level of detail and automatic refresh.

## Entry Conditions

- The person is a household member with access to DomusMind and a Microsoft account with a calendar (observed: calendar spec).

## Journey Narrative

1. The person connects their Outlook account from settings, granting read and continued access; the connection starts with the default horizon of 90 days and hourly refresh (observed: calendar spec).
2. They choose which Outlook calendars to include, their default family sharing detail and optionally the horizon. DomusMind explains the shared-by-default behavior and the Busy representation of Outlook-private events.
3. The first sync imports entries from the selected calendars; the person can also press "Sync now" (observed: calendar spec, "initial data import occurs through a subsequent sync").
4. They open the family or Member-scope Agenda and see eligible Outlook entries, labelled and read-only, beside plans and tasks, with details permitted by the sharing choice.
5. From then on the Calendar Sync Scheduler refreshes the connection hourly, with catch-up when they sign in or open their Agenda with stale data (observed: calendar spec).

## Variants and Branches

- Required access not granted, or the account already connected: the journey stops at step 1 (observed: calendar spec).
- Authorization later expires: syncs fail and the connection shows it until the person reconnects (inferred from external-calendar-api.md and ExternalCalendarConnection.cs).
- The person disconnects: every imported entry disappears immediately (observed: calendar spec).
- Who triggers the first sync (the person or automatically after connecting) is not specified (inferred gap).

## Completion Conditions

The shared family and Member-scope Agenda show eligible current, read-only Outlook entries for the window under BR-CALENDAR-SHARED-EXTERNAL-ENTRIES.
