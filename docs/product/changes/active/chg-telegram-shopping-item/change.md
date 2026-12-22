---
id: CHG-TELEGRAM-SHOPPING-ITEM
type: product-change
title: Confirm one shopping item proposed in Telegram
status: draft
base-revision: 'a3a7b3004c65b05cb65a1ec3fe7f17ec418e86a7'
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

## Open Questions

The candidate uses an explicit real bot mention and a one-use code that lasts ten minutes. For example, «@familia_bot añade leche» offers a proposal and «@familia_bot confirma compra <código>» confirms it. The bot also shows how to cancel. A person managing the household explicitly enables or revokes the action in Telegram settings. The action is independent of permission to read and only applies to the verified group and its current authority. The runtime flag defaults to off pending operational approval.

If several active shared shopping lists qualify, the bot shows available names and the syntax «@familia_bot añade leche a "Compra semanal"». Duplicate names require clarification in DomusMind. A receipt may be uncertain after an item commits. The member checks the authenticated list before making a new proposal.

The candidate has passed synthetic qualification with PostgreSQL and a local Bot API transport. Product acceptance and activation in a real group are separate decisions.

## Product Acceptance

From the same verified group, an explicit «Añade leche» presents one proposed item on the named list. An ambiguous request asks which list to use. Ordinary chat does not create an item. Duplicate confirmation and replay for one proposal converge on one item. An uncertain delivery results in no automatic repeat of the write or reply. Another member cannot approve on the sender's behalf. List archive, lost membership, changed group authority, cancellation or expiry prevent approval. A successful confirmation appears in the shared list and the next pending-shopping query.

## Out of Scope

Generic writes, background capture of ordinary chat, private lists, model-driven mutations, and task or reminder creation. The current authenticated Inbox path remains available while this change is under review.
