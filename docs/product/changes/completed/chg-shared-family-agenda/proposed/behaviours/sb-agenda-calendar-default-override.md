---
id: SB-AGENDA-CALENDAR-DEFAULT-OVERRIDE
type: structured-behaviour
title: A calendar owner can override the default sharing detail for an event
status: active
illustrates:
  - UC-CALENDAR-CONFIGURE-EXTERNAL-CALENDAR
  - BR-CALENDAR-SHARED-EXTERNAL-ENTRIES
given:
  - a member owns a connected calendar with eligible non-private events
when: the owner chooses Work as that calendar's reduced-detail default and shares one event with full detail
then:
  - household members see the other events as Work at their scheduled times
  - household members see the chosen event with its permitted full details
  - no provider event is changed
uses-terms:
  - TERM-EXTERNAL-CALENDAR-FEED
  - TERM-EXTERNAL-CALENDAR-ENTRY
  - TERM-AGENDA
---

## Intent

A person can share their calendar with the family at an appropriate default level without losing the ability to share an individual event differently.

## Boundaries

An Outlook event marked private or whose provider privacy is unknown is represented as Busy with its time. When the provider presents an event as a new identity that cannot be reliably matched, the destination calendar default applies and the prior event override may be lost; a full-detail default can expose its original details. Explain this beside the event control. Conversational and scheduled audiences follow their own rules.
