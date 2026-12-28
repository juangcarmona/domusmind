---
id: CHG-TELEGRAM-SHOPPING-ITEM
type: product-change
title: Confirm one shopping item proposed in Telegram
status: superseded
base-revision: a3a7b3004c65b05cb65a1ec3fe7f17ec418e86a7
operations:
  add:
  - UC-TELEGRAM-CONFIRM-SHOPPING-ITEM
  modify: []
  remove: []
---

## Problem

A request such as «Añade leche» can point to Inbox, but the family member has to repeat the item and pick the list again.

## Intended Product Outcome

In an opted-in verified group, an explicitly addressed request can prepare one proposed item for an active shared shopping list. The person sees the exact list and item and explicitly approves once in the same Telegram group. They get confirmation after DomusMind commits the item under the normal shopping-list rules.

## Rationale

Reuse the member's list authority and the existing add-item action. Treat the proposal and its approval as distinct from the read permission that lets the group ask what is missing.

## Affected Product Areas

Telegram group interaction, shopping lists, and the existing authenticated list and Inbox paths.

## Candidate interaction

The member sends «@familia_bot añade leche a la compra». If more than one active shared shopping list qualifies, the bot shows available names and asks for an exact name, as in «@familia_bot añade leche a "Compra semanal"». Duplicate names can be distinguished in DomusMind.

The proposal shows the item and exact list. The same member confirms in the same verified group with «@familia_bot confirma compra <código>» or cancels with «@familia_bot cancela compra <código>». The one-use code expires after ten minutes and is bound to the proposing member, their current Telegram binding, the verified group and that exact proposal.

DomusMind commits the item with the consumed proposal. If delivery of the receipt is uncertain, the member can check the authenticated list through its normal access rules before making a new proposal.

## Authority

A household manager explicitly enables or revokes the shopping action in Telegram settings. When confirming, the proposing member still needs an active household account, the same proved Telegram identity and authority to add to that active shared shopping list. DomusMind rechecks those conditions, the current action consent and the verified audience before committing. Reading permission neither grants the action nor follows from granting it.

## Open Questions

Juan reviews this proposed Product Change. The same-chat candidate has been qualified with PostgreSQL and a synthetic Bot API. The runtime flag defaults to off. Operation with a real group requires separate authorization and acceptance.

## Product Acceptance

From the same verified group, an explicit «Añade leche» presents one proposed item on the named list. An ambiguous request asks which list to use. Ordinary chat does not create an item. Duplicate confirmation and replay for one proposal converge on one item. An uncertain delivery results in no automatic repeat of the write or reply. Another member cannot approve on the sender's behalf. List archive, lost membership, changed group authority, cancellation or expiry prevent approval. A successful confirmation appears in the shared list and in the next pending-shopping query when the group also has read access.

## Out of Scope

Generic writes, background capture of ordinary chat, private lists, model-driven mutations, and task or reminder creation. The current authenticated Inbox path remains available while this change is under review.

## Delivery tracking

<https://github.com/juangcarmona/domusmind/issues/391>

## Consolidated planning

The owner selected one DomusMind platform and monorepo in [#442](https://github.com/juangcarmona/domusmind/issues/442). CHG-PLATFORM-CONSOLIDATION and its source map preserve and refine this proposal. Supersession does not mean every historical idea is accepted, implemented or removed from the current product.
