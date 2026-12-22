---
id: CHG-TELEGRAM-FAMILY-ACTIONS
type: product-change
title: Handle household requests in the family Telegram group
status: draft
base-revision: '93c31040a2db45bc7005df52deb6f34bcfd6ba7a'
operations:
  add:
    - UC-TELEGRAM-REQUEST-HOUSEHOLD-ACTION
  modify: []
  remove: []
---

## Problem

The family can read shared information in Telegram, but routine changes often send the member to Inbox to repeat the request. A misspelling can fall through to generic help. The group also needs to distinguish a list catalog from list items and a document still being indexed from a search with insufficient evidence.

## Intended Product Outcome

The verified group is the everyday conversational entry. A real bot mention admits one request. The bot answers or asks for the missing detail in the same chat and links to the authenticated result when a change commits. A bound household manager sees the exact first action and one policy that allows linked members to create named shopping lists and Plans for themselves. Confirm both in the same chat with one expiring code. Membership, audience, private data and command permissions still apply to every request. On 22 December 2026 Juan directed that neither action requires Inbox or web setup.

## Rationale

Reuse normal domain commands and keep clarification, confirmation and result in the chat that began the request.

## Affected Product Areas

Telegram, Agenda, shared lists, Mis cosas, document questions and contextual review.

## Open Questions

- Review one revocable group policy for household writes and the proposed rule for accepting a complete, explicit, reversible command without a second confirmation. The local candidate retains same-chat confirmation. Existing permissions for document answers, reads and single-item addition cannot imply the new approval.
- Decide the product response to an actual schedule conflict and simultaneous point events. A date-only reminder contributes no timed interval, and a missing duration stays missing. The existing web conflict suggestion assumes a duration for point events. The Telegram preview only reports a proposed instant inside a known interval assigned to the actor.
- Review the scope of named or agent-directed requests. Owl is a coordination candidate. Agent character and household authority are separate concepts.
- Establish current site and room mappings through Herd before offering a temperature query. Review contextual proposal history and navigation through [the existing conversations change](../chg-contextual-review-and-conversations/change.md).

## Product Acceptance

| Request | Expected result |
| --- | --- |
| «Qué toca hoy» and «resumen de hoy de toda la familia, miembro a miembro» | Show the authorized Agenda for the household civil day. The proposed member view groups eligible commitments and can show an empty day for a member. The web Agenda keeps its existing views. |
| «añade que hoy tengo ensayo a las8» | Clarify 08:00 versus 20:00 in Telegram. Resolve the reply against the same actor and intent. |
| «añade ensayo hoy a las20:00 para mí» | Use the member's own identity and the normal Plan command. Return the committed result. Check timed commitments and preserve the distinction between an exact time and a known interval. |
| «CVrea una lsita de la comrpa para navbidad» | Interpret the request, confirm the proposed name in the group and create one shared shopping list. Duplicate updates or confirmations create no additional list. |
| «qué listas hay activas» and «qué falta por comprar» | Catalog active shared lists, including empty ones, separately from their products. Distinguish no lists, no pending products and denied access. |
| «qué casas tenemos» | Show household Property assets subject to current access. |
| Temperature in a named living room | Resolve an authorized Home Assistant connection, site, room and sensor. Ask when ambiguous and report unavailable when there is no verified route. |
| «Qué comieron ayer» | Use the household date and authorized document evidence. Indexing in progress, unavailable indexing and insufficient evidence have distinct replies. A quotation can establish a fact on a covered page. |

The local candidate qualifies named shopping-list creation and a self Plan at a specific time. A reply with an exact time continues the original clarification only for the same bound member and confirmed Telegram prompt. It then asks for confirmation in the same chat. A known interval assigned to that member can block the candidate action at preview or confirmation. The test uses PostgreSQL, a synthetic HTTPS Herd endpoint and simulated Telegram. Member-by-member presentation remains open.

First use by a bound manager starts with a local Herd preview of the explicit request. A single confirmation records the group policy, executes the displayed action and consumes the offer atomically. Incomplete time requests receive a clarification first. Only the original actor can confirm. Existing read and document approval cannot activate writes. Deployment remains default-off.

## Out of Scope

Receiver transfer, automatic monitoring of ordinary chat, private-data disclosure, arbitrary tools, OCR and changes to the web Agenda.
