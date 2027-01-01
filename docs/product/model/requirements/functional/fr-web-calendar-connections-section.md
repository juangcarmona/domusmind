---
id: FR-WEB-CALENDAR-CONNECTIONS-SECTION
type: functional-requirement
title: Manage calendar connections inline in My account
status: active
derived-from:
  - UC-WEB-MANAGE-SETTINGS
  - UC-CALENDAR-VIEW-EXTERNAL-CALENDAR-CONNECTIONS
  - UC-CALENDAR-CONNECT-OUTLOOK
  - UC-CALENDAR-CONNECT-GOOGLE
  - UC-CALENDAR-SYNC-EXTERNAL-CALENDAR
  - UC-CALENDAR-CONFIGURE-EXTERNAL-CALENDAR
verification:
  - scenario-ref: SB-WEB-CONNECTION-IS-READABLE
  - scenario-ref: SB-WEB-SYNC-ALL-SHOWS-FAILURE
  - scenario-ref: SB-WEB-CHANGE-CONNECTION
uses-terms:
  - TERM-EXTERNAL-CALENDAR-CONNECTION
  - TERM-EXTERNAL-CALENDAR-FEED
  - TERM-SYNC-HORIZON
  - TERM-EXTERNAL-CALENDAR-SYNC
provenance:
  source: 'openspec/specs/web-app/spec.md (Outlook Calendar Connection Management); docs/_legacy/00_product/surfaces/settings.md (Calendar Connections Section, Interaction Rules, Mobile Behavior, Success Criteria); interview: product owner decision Q-0049 (E-0158); product owner, 2026-11-14: "Las tres recomendadas" (CHG-STATE-MODEL-COMPLETION)'
  confidence: high
  recovered-from: documentation
---

## Requirement

In the calendars of My account the product MUST let a person connect, configure, sync and disconnect their own Outlook calendars (observed: openspec/specs/web-app/spec.md, Outlook Calendar Connection Management):

- The section header MUST offer Connect Outlook, and Sync calendars when more than one connection exists (observed: docs/_legacy/00_product/surfaces/settings.md, Header actions).
- Each connection row MUST show the provider, account email, included calendar count, sync horizon, last sync time and current status, with Sync now, Edit and Disconnect actions (observed: openspec/specs/web-app/spec.md; docs/_legacy/00_product/surfaces/settings.md, Connection rows).
- After the Outlook sign-in flow the new connection MUST appear and be configurable immediately (calendar selection and horizon) (observed: openspec/specs/web-app/spec.md, Connect).
- Editing MUST happen inline on desktop or in a pushed section on mobile, covering included calendars, each calendar owner’s default family sharing detail, the horizon (30 / 90 / 180 / 365 days), scheduled refresh and the last sync and error summary (observed: docs/_legacy/00_product/surfaces/settings.md, Detail / edit state).
- Sync now MUST show progress and its success or failure inline without leaving the section; Sync calendars MUST show aggregate progress without hiding any single connection's failure (observed: openspec/specs/web-app/spec.md, Sync now, Sync calendars).
- With no connection, the section MUST explain briefly that imported Outlook items appear read-only in the Agenda (observed: docs/_legacy/00_product/surfaces/settings.md, Empty state).

Adult members MUST also be able to connect Google Calendar and manage those connections in the same section. Editing a Google calendar MUST show the audience choice alongside its sharing detail. Each row reflects its own source and refresh state.

The section MUST use the seven product states in FR-CALENDAR-SHOW-CONNECTION-STATUS. It MUST show failure details under Failed or Authorization expired. A full reload remains part of Syncing; Needs attention and Rehydrating are no longer independent product states (CHG-STATE-MODEL-COMPLETION).

## Rationale

A person must be able to connect Outlook without confusion and see at a glance whether sync is healthy and what to do about it (observed: settings.md, Success Criteria).
