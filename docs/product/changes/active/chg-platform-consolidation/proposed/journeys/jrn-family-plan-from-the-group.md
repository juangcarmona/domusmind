---
id: JRN-FAMILY-PLAN-FROM-THE-GROUP
type: journey
title: "Put a commitment on the Agenda from the group chat"
status: draft
primary-actor: ACT-HOUSEHOLD-MEMBER
steps:
  - use-case: UC-TELEGRAM-REQUEST-HOUSEHOLD-ACTION
  - use-case: UC-AGENDA-VIEW-HOUSEHOLD-AGENDA
  - use-case: UC-AGENDA-VIEW-MEMBER-AGENDA
---

## Intended Outcome

A member's new commitment appears in the household Agenda without opening another app or repeating the request.

## Entry Conditions

The group is verified, a manager has allowed this change and the household time zone is confirmed.

## Journey Narrative

1. Marcos writes "@bot añade que hoy tengo ensayo a las 8".
2. The bot offers 08:00 and 20:00. He taps 20:00.
3. It shows the Plan and any commitment of his that overlaps. He confirms once.
4. The Plan appears in the household and member Agenda, in the Day, Week and Month views.

## Variants and Branches

- He gives no duration: the Plan has none, and the product does not invent one.
- He decides against it after seeing the overlap: he cancels and nothing changes.
- The Plan is for someone else: the bot says it cannot do that and links to the web app.

## Completion Conditions

The Agenda shows exactly one Plan with the time he chose.
