---
id: BR-CALENDAR-EXTERNAL-ENTRIES-OWNER-SCOPE-ONLY
type: business-rule
title: "A personal calendar is complete for its owner and busy time for others"
status: active
uses-terms:
  - "TERM-EXTERNAL-CALENDAR-ENTRY"
  - "TERM-AGENDA-SCOPE"
  - "TERM-HOUSEHOLD-TIMELINE"
provenance:
  source: "openspec/specs/calendar/spec.md (Household Timeline Projection, Member Agenda Projection); docs/_legacy/04_contexts/calendar.md (Projection Rule); docs/_legacy/00_product/surfaces/agenda.md (External calendar entry rules)"
  confidence: "high"
  recovered-from: "documentation"
---

## Rule

**In the web app,** imported external calendar entries appear only in the Member-scope Agenda of the person whose connections imported them, never in Household scope or the household timeline (observed: calendar spec; agenda.md).

**When someone asks the bot or the agents about a day:**

- A member who asks about their own day gets the entries of all their connected calendars, complete, in the conversation where they ask. By asking there, they let everyone in that conversation read them in that answer, and only in that answer.
- When someone else asks about that member, or when anyone asks about the whole household, including the owner of the entry, each entry is shown only as busy time: who, from when to when, and that it comes from a personal calendar. Its title, place, participants, notes and link MUST NOT be shown or used to write the answer. An earlier answer to its owner does not change this.
- A household manager who asks about a child gets the entries complete in a conversation where only household managers are present, such as Chats (BR-CHILD-INFORMATION-OPEN-TO-MANAGERS).

## Rationale

A person's external calendar is personal; the household picture shows only household planning (inferred). On 23 December 2026 the owner decided that a member's own answer includes all their calendars, and that the family sees when they are busy but not why.

## Examples

- Ana's Outlook stand-up shows in Ana's Member scope, not in the Household board nor in Leo's scope (observed: calendar spec, household exclusion scenario; inferred for other members).
- Ana asks in the family group "qué tengo hoy". Her stand-up appears with its title. Leo asks "qué toca hoy", and the answer says that Ana is busy from 9:00 to 9:30.

## Exceptions

When the owner has the Child role, household managers also see the entries in that child's Member scope, read-only (BR-CHILD-INFORMATION-OPEN-TO-MANAGERS). In the family group they are shown to others only as busy time, as for any member. The scheduled daily summary contains no external entries.
