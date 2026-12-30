---
id: CHG-TELEGRAM-EXPLICIT-DIRECT-READS
type: product-change
title: 'Use explicit Telegram controls for direct reads'
status: proposed
base-revision: '41b0ec1cadaa41ace14d64a668c5979e63dcebe8'
operations:
  add: []
  modify:
    - BR-DIRECT-READS-WITHOUT-AGENTS
    - BR-TELEGRAM-CLOSED-AUDIENCE
    - UC-TELEGRAM-ASK
    - BR-CALENDAR-SHARED-EXTERNAL-ENTRIES
  remove: []
---

## Problem

The Telegram outage example promises to interpret a natural-language request even when its interpreter is unavailable. The current own-day exception can also disclose a person's private calendar information to the group.

## Intended Product Outcome

Members can open today's Agenda, tomorrow's Agenda and shared lists from explicit Telegram commands or buttons without agents, search or models. For free text requiring interpretation, Telegram states that interpretation is unavailable and shows the direct controls. It applies the same verified group scope and permissions to either route.

A Telegram group receives calendar data only at the level every recipient is authorized to see, even when the owner asks. A one-person conversation continues to follow the personal calendar rule.

## Rationale

Explicit controls preserve access during an outage without interpreting free text. Group disclosure should depend on authority for the whole audience.

## Affected Product Areas

Telegram conversations, direct Agenda and shared-list reads, and conversational calendar disclosure.

## Product Acceptance

- With the model unavailable, today's Agenda opens from its command or button, and a free-text request displays the direct controls and explains the outage.
- Asking about one's own day in a group cannot expose a private calendar title or private event details.

## Open Questions

Approve the replacement for the outage example and the removal of the group exception for one's private calendar details.

## Out of Scope

Web Agenda visibility, calendar connections, grant lifetime, Telegram receiver ownership and release.
