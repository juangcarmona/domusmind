---
id: CHG-TELEGRAM-FAMILY-ACTIONS
type: product-change
title: Handle household requests in the family Telegram group
status: superseded
base-revision: 93c31040a2db45bc7005df52deb6f34bcfd6ba7a
operations:
  add:
  - UC-TELEGRAM-REQUEST-HOUSEHOLD-ACTION
  modify: []
  remove: []
---

## Problem

The family can read shared information in Telegram, but routine changes often send the member to Inbox to repeat the request. A misspelling can fall through to generic help. The group also needs to distinguish a list catalog from list items and a document still being indexed from a search with insufficient evidence.

## Intended Product Outcome

The verified group is the everyday conversational entry. A real bot mention admits one request. The bot answers or asks for the missing detail in the same chat and links to the authenticated result when a change commits. Juan extended the scope on 22 December 2026 to creating named shopping lists, adding products and marking them purchased in Telegram without further settings. A bound household manager sees the exact first action and one policy that allows linked members to create named shopping lists, add and purchase products, and create Plans for themselves. One expiring inline confirmation approves the policy and the displayed action together. Later proposals use a concrete action button and Cancel. Only the original requester can reply «sí» or «cancelar» to the exact pending bot message. Membership, audience, private data and command permissions still apply to every request. On 22 December 2026 Juan directed that neither action requires Inbox or web setup.

## Rationale

Reuse normal domain commands and keep clarification, confirmation and result in the chat that began the request.

The proposal narrows visible attribution for these write prompts and receipts. Telegram identifies the bot and the reply links back to the requester or the exact proposal. DomusMind keeps producer and execution attribution internally. The review should reconcile this presentation with [FR-TELEGRAM-REPLY](../../../model/requirements/functional/fr-telegram-reply.md), [group result attribution](../../../model/domain/terms/term-telegram-attribution.md) and the [Telegram spec](https://github.com/juangcarmona/domusmind/blob/313e1b39/openspec/specs/telegram/spec.md). Read answers, document citations and publications keep their own attribution.

## Affected Product Areas

Telegram, Agenda, shared lists, Mis cosas, document questions and contextual review.

## Open Questions

- Review the updated household-write disclosure. The previous list and Plan approval keeps its original scope. The first add or purchase can activate the expanded scope and execute that exact batch in one manager confirmation. The legacy single-item grant is neither needed nor enabled. Reads retain their own permissions. Immediate execution with a real Undo is a separate proposal.
- Decide the product response to an actual schedule conflict and simultaneous point events. A date-only reminder contributes no timed interval, and a missing duration stays missing. The existing web conflict suggestion assumes a duration for point events. The Telegram preview only reports a proposed instant inside a known interval assigned to the actor.
- Juan authorised Owl to maintain separate Agenda and Shopping topics and delegate these tasks through Herd. The existing bot mention remains the entry point. A member can name a different shopping list, switch focus without writing, or reply to their own earlier delivered result. An Agenda turn preserves Shopping focus. The receiver verifies the member and current permissions on every turn.
- Establish current site and room mappings through Herd before offering a temperature query. Review contextual proposal history and navigation through [the existing conversations change](../chg-contextual-review-and-conversations/change.md).

## Product Acceptance

| Request | Expected result |
| --- | --- |
| «Qué toca hoy» and «resumen de hoy de toda la familia, miembro a miembro» | Show the authorized Agenda for the household civil day. The proposed member view groups eligible commitments and can show an empty day for a member. The web Agenda keeps its existing views. |
| «añade que hoy tengo ensayo a las8» | Offer 08:00 and 20:00 buttons as well as an exact-time reply. Resolve either against the original actor, message and live intent. |
| «añade ensayo hoy a las20:00 para mí» | Use the member's own identity and the normal Plan command. Return the committed result. Check timed commitments and preserve the distinction between an exact time and a known interval. |
| «CVrea una lsita de la comrpa para navbidad» | Interpret the request, confirm the proposed name in the group and create one shared shopping list. Duplicate updates or confirmations create no additional list. |
| «Añade 2 litros de leche y turrón» | Use the requester's recent list or ask which list in the chat. Show the named products and stated quantities together. One confirmation adds both or adds neither. |
| «Marca la leche como comprada» | Resolve the exact product on the chosen shared list. Ask when names collide. Confirmation leaves it purchased even if another member already checked it. Show the committed result and link to the list. |
| «Volvamos a Navidad» after using «Compra semanal» | Switch this member's Shopping focus without changing a list. A reply to an older delivered result resumes that list. An explicit list name takes priority. |
| «Qué toca hoy» between two Shopping turns | Owl delegates the Agenda request and DomusMind reads the authorised household day. The next Shopping request keeps its focus. |
| «qué listas hay activas» and «qué falta por comprar» | Catalog active shared lists, including empty ones, separately from their products. Distinguish no lists, no pending products and denied access. |
| «qué casas tenemos» | Show household Property assets subject to current access. |
| Temperature in a named living room | Resolve an authorized Home Assistant connection, site, room and sensor. Ask when ambiguous and report unavailable when there is no verified route. |
| «Qué comieron ayer» | Use the household date and authorized document evidence. Indexing in progress, unavailable indexing and insufficient evidence have distinct replies. A quotation can establish a fact on a covered page. |

The local candidate covers named shopping-list creation and a self Plan at a specific time. The prompt shows the actual proposal. Its result has an authenticated link to the committed list or Agenda date. A cancellation consumes the proposal without a domain write. A known interval assigned to that member can block the action at preview or confirmation. Member-by-member presentation remains open.

First use by a bound manager starts with a local Herd preview of the explicit request. A single confirmation records the group policy, executes the displayed action and consumes the offer atomically. Incomplete time requests receive a clarification first. Only the original actor can clarify, confirm or cancel a live proposal. A confirmed shopping result can resume a topic for that same actor within the current verified pairing. Topic hints can survive the receiver epoch. A pending action still expires and cannot be confirmed after an epoch change. An explicitly named list takes precedence. Capitalization does not distinguish lists. If multiple shared lists match the name, the member chooses one in the chat. The bot attempts to clear consumed or expired buttons. A replay, a stale button or an uncertain acknowledgement cannot commit a second write. Previously delivered typed codes stay valid within their original expiry and authority. Existing read and document approval cannot activate writes. Deployment remains default-off.

## Out of Scope

Receiver transfer, automatic monitoring of ordinary chat, private-data disclosure, arbitrary tools, OCR and changes to the web Agenda.


## Tracking

<https://github.com/juangcarmona/domusmind/issues/440>

## Consolidated planning

The owner selected one DomusMind platform and monorepo in [#442](https://github.com/juangcarmona/domusmind/issues/442). CHG-PLATFORM-CONSOLIDATION and its source map preserve and refine this proposal. Supersession does not mean every historical idea is accepted, implemented or removed from the current product.
