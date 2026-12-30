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
    - UC-TELEGRAM-ASK
  remove: []
---

## Problem

The Telegram outage example promises to interpret a natural-language request even when its interpreter is unavailable.

## Intended Product Outcome

Members can open today's Agenda, tomorrow's Agenda and shared lists from explicit Telegram commands or buttons without agents, search or models. For free text requiring interpretation, Telegram states that interpretation is unavailable and shows the direct controls. It applies the same verified group scope and permissions to either route.

## Rationale

Explicit controls preserve access during an outage without interpreting free text.

## Affected Product Areas

Telegram conversations and direct Agenda and shared-list reads.

## Open Questions

None. The owner approved the commands and buttons on 30 December 2026 and rejected a proposed change to the calendars that a member sees in a group: the existing rule stays.

## Product Acceptance

- With the model unavailable, today's Agenda opens from its command or button, and a free-text request displays the direct controls and explains the outage.

## Out of Scope

The calendars shown when a member asks about their own day, web Agenda visibility, calendar connections, grant lifetime, Telegram receiver ownership and release.
