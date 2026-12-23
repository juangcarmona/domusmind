---
id: UC-TELEGRAM-REQUEST-HOUSEHOLD-ACTION
type: use-case
title: Request an authorized household action in Telegram
status: active
primary-actor: ACT-HOUSEHOLD-MEMBER
supporting-actors: [ACT-TELEGRAM-BOT]
bounded-context: BC-CHATS
governed-by: [BR-TELEGRAM-CLOSED-AUDIENCE, BR-TELEGRAM-DELIVERY]
uses-terms: [TERM-TELEGRAM-FAMILY-GROUP, TERM-LIST]
---

## Goal

Resolve a household action and obtain its result from the same chat.

## Trigger

A currently bound household member addresses the bot in the verified family group.

## Preconditions

The group is verified and the member can perform the same action in DomusMind. Without current group approval, a bound manager can review the policy and the first proposed action together.

## Main Flow

1. Interpret the request as a supported action and identify any missing detail.
2. Show the proposed action and its inline choices. Accept a button press or a supported reply to that exact message from the original member. If first-use approval is needed, show the policy and offer one combined confirmation to the bound manager.
3. Recheck the actor, audience and action authority. Use the owning commands to create a named list, add a bounded batch, set the selected products to purchased or create a self Plan. Record the result once. A batch commits together.
4. Report the committed result with an authenticated link. Retire the prior choices.

## Alternative Flows

Offer both times when the hour could mean morning or evening. A reply with the exact time also works on that question. When a shopping target is ambiguous, offer matching choices in the chat. A cancellation closes the proposal without changing household data. If the proposed time overlaps a known timed commitment, explain the conflict and await the member's decision under the approved scheduling policy. If the outcome is uncertain, provide the available verification path.

## Failure Conditions

An unrecognized action, missing consent, changed group, expired approval or revoked member does not commit a change. An inaccessible, unrelated or expired bot message cannot authorize a choice. Replayed updates or confirmations cannot commit twice.

## Postconditions

A confirmed result corresponds to one domain change. The household can review its provenance from the affected feature.
