---
id: UC-TELEGRAM-CONFIRM-SHOPPING-ITEM
type: use-case
title: Confirm a proposed shopping item from Telegram
status: active
primary-actor: ACT-HOUSEHOLD-MEMBER
supporting-actors: [ACT-TELEGRAM-BOT]
bounded-context: BC-CHATS
governed-by: [BR-TELEGRAM-CLOSED-AUDIENCE, BR-LISTS-ITEM-NAME-REQUIRED, BR-LISTS-NEW-ITEM-UNCHECKED-APPENDED, BR-LISTS-ARCHIVED-READ-ONLY]
uses-terms: [TERM-LIST-ITEM, TERM-LIST]
---

## Goal

Add a specific item to an active shared shopping list with a single deliberate confirmation.

## Trigger

A member mentions the verified group bot and explicitly requests one shopping item.

## Preconditions

The household has enabled the action. The verified audience, proposing member, identity binding and eligible list are current.

## Main Flow

1. Show the proposed item and the exact list with a way for the proposing member to confirm.
2. On confirmation, resolve the same member, proposal, group and list and verify the current permission.
3. Add the item through the normal list action and record that the proposal has been applied.
4. Report the result and link to the authorized list.

## Alternative Flows

Ask the sender to identify the list if more than one candidate matches. A retry resolves to the same proposal or committed item.

## Failure Conditions

A revoked binding or permission, changed audience, expired proposal, archived list or mismatched approver leaves the list unchanged. Declining a proposal creates no item.

## Postconditions

A successful approval creates one unchecked item in the selected shared list.
