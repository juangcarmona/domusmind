---
id: UC-CALENDAR-CONNECT-GOOGLE
type: use-case
title: Connect a Google calendar account
status: active
primary-actor: ACT-HOUSEHOLD-MEMBER
supporting-actors: []
bounded-context: BC-CALENDAR
governed-by:
  - BR-CALENDAR-ONLY-SELECTED-FEEDS-IMPORT
---

## Goal

See Google events alongside Outlook in the personal Agenda.

## Trigger

The member chooses to connect a Google account in settings.

## Preconditions

- The signed-in member is an adult.
- The signed-in member grants Google Calendar access for the selected account.

## Main Flow

1. Associate the authorized account with the member.
2. Let the member choose which calendars appear in their personal Agenda and which also appear in household Agenda views, and set shared-event detail.
3. Import the selected calendars and show source and freshness in Agenda.

## Alternative Flows

- Reconnecting the same account preserves the selected calendars and visibility settings.

## Failure Conditions

- A managed child account is refused before consent.
- Missing consent or an account owned by another member prevents connection. A refresh failure affects only its own source.

## Postconditions

- The imported events are read-only and keep their provider origin.
