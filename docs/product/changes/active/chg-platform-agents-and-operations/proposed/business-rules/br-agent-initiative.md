---
id: BR-AGENT-INITIATIVE
type: business-rule
title: "Agents may speak first, and people decide"
status: draft
applies-to:
  - BC-CHATS
uses-terms:
  - TERM-TELEGRAM-FAMILY-GROUP
  - TERM-QUIET-HOURS
  - TERM-FAMILY-ACTION-OFFER
---

## Rule

- Agents may post a notice in the family group without being asked, when something in the household's information is useful to the family now. Owl gives it.
- The first kinds are: what tomorrow needs, in the afternoon; the week ahead, on Sunday; missing meals and shopping; and papers that expire or need something.
- A notice uses only what the whole group may read, except the date and subject of a paper in a family folder (BR-DOCUMENT-DATES-PROPOSED). It MUST NOT come from recent messages, from another conversation or from what is private to one member.
- A notice may propose a change. Nothing changes until an adult, or the member whom the proposal concerns if that member may make the change, presses the button. That applies to small shopping changes too, unless an adult gave a standing permission for them (BR-STANDING-PERMISSION).
- An agent MUST NOT repeat a notice that was already given, ignored or answered.
- Notices respect quiet hours and a daily limit.
- A manager sees this before it starts and can stop it. Any adult can silence one kind of notice.

## Rationale

The owner expects autonomous agents to speak up without being asked. Acting without being asked was offered and not chosen.

## Examples

- "Owl: mañana Vera tiene excursión. ¿Añado bocadillos a la compra?" Gema presses Sí.
- Nobody answers. Nothing is added, and Owl does not ask again.

## Exceptions

A personal agent speaks first only to its owner, in private (BR-PERSONAL-AGENT-LIMITS). Publications and reminders have their own rules.
