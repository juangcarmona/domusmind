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

In an opted-in verified group, an explicitly addressed request can prepare one proposed item for an active shared shopping list. The person sees the exact list and item, then approves once. They get confirmation after DomusMind commits the item under the normal shopping-list rules.

## Rationale

Reuse the member's list authority and the existing add-item action. Treat the proposal and its approval as distinct from the read permission that lets the group ask what is missing.

## Affected Product Areas

Telegram group interaction, shopping lists, and the authenticated Inbox path.

## Open Questions

Approve this single action and choose where the sender confirms. The smallest candidate uses an authenticated link to the exact proposal, with an explicit confirm button. A same-chat confirmation would require a separately agreed interaction bound to the proposing member.

## Product Acceptance

From the same verified group, an explicit «Añade leche» presents one proposed item on the named list. An ambiguous request asks which list to use. Ordinary chat does not create an item. Two clicks, a retried message or an uncertain receipt converge on one item. Another member cannot approve on the sender's behalf. List archive, lost membership, changed group authority, cancellation or expiry prevent approval. A successful confirmation appears in the shared list and the next pending-shopping query.

## Out of Scope

Generic writes, background capture of ordinary chat, private lists, model-driven mutations, and task or reminder creation. The current authenticated Inbox path remains available while this change is under review.
