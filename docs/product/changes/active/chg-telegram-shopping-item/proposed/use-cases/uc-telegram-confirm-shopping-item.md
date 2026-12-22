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

A household manager has consented to this separate action for the verified group. The verified audience, proposing member, identity binding and eligible list are current.

## Main Flow

1. Show the proposed item, the exact list and the bot mention with the one-use confirmation and cancellation code. The code lasts ten minutes.
2. The proposing member sends the confirmation with a real bot mention in the same group. Revalidate the actor, proposal, group, list and current permission.
3. Add the item through the normal list action and consume the proposal in the same transaction.
4. Report the result and link to the authorized list.

## Alternative Flows

If more than one candidate matches, show the available shared shopping list names and ask for an exact name in quotes. If the receipt is uncertain, the member checks the authenticated list. Repeating the same code never appends a second item.

## Failure Conditions

A revoked binding or permission, changed audience, expired proposal, archived list or mismatched approver leaves the list unchanged. Cancellation consumes the proposal without creating an item. Proposals issued before a receiver continuity change require a fresh request.

## Postconditions

A successful approval creates one unchecked item in the selected shared list.
