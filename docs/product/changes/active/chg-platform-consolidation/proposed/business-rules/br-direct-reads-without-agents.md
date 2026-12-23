---
id: BR-DIRECT-READS-WITHOUT-AGENTS
type: business-rule
title: "Agenda and shared lists answer without agents"
status: draft
applies-to:
  - BC-CHATS
  - BC-CALENDAR
  - BC-LISTS
---

## Rule

A member MUST be able to read the household Agenda and shared lists, in the web app and in the family group, while agents, search or models are unavailable. The product MUST say that a request needing interpretation is unavailable. It MUST NOT present that as an empty answer.

## Rationale

The family needs today's plan most when something else has failed.

## Examples

- The specialist agents are down. "@bot qué toca hoy" still returns today's Agenda.
- "Añade 2 litros de leche" receives a clear "not available now" and changes nothing. The member can still add it in the web app.

## Exceptions

None.
