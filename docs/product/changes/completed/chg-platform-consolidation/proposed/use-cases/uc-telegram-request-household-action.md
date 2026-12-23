---
id: UC-TELEGRAM-REQUEST-HOUSEHOLD-ACTION
type: use-case
title: "Change something in the household from Telegram"
status: draft
primary-actor: ACT-HOUSEHOLD-MEMBER
supporting-actors:
  - ACT-TELEGRAM-BOT
  - ACT-HOUSEHOLD-MANAGER
bounded-context: BC-CHATS
governed-by:
  - BR-FAMILY-ACTION-CONFIRMATION
  - BR-INTERPRETATION-HAS-NO-AUTHORITY
  - BR-HOUSEHOLD-CONTENT-PROCESSING
  - BR-TELEGRAM-CLOSED-AUDIENCE
  - BR-TELEGRAM-CONVERSATIONS
  - BR-CALENDAR-WHO-PLANS-FOR-WHOM
  - BR-TELEGRAM-DELIVERY
uses-terms:
  - TERM-FAMILY-ACTION-OFFER
  - TERM-FAMILY-ACTION-POLICY
  - TERM-CURRENT-LIST
  - TERM-LIST
  - TERM-PLAN
---

## Goal

Get a small household change done in the conversation where it came up.

## Trigger

A linked member asks for a supported change in one of the household's Telegram conversations: create a shopping list, add, remove or mark products, or create, change or cancel a Plan or its reminders.

## Preconditions

Every person in the conversation is a known, linked member, and a manager has accepted the family action policy. Adults may plan for anyone; children only for themselves. The member can make the same change in the web app. A child with a linked account may ask for the same changes they can make there.

## Main Flow

1. The member writes the request in their own words.
2. The product works out the change. If something is missing or ambiguous, it asks in the chat.
3. For a shopping change, the product applies it at once and replies with what changed, a link and Undo.
4. For a Plan, the product shows it, who takes part and what will change, with Yes and No. The member confirms with one tap or by replying to that message. The product checks everything again, applies the change and replies with a link.
5. If the Plan affects somebody who is not in the conversation, the family group is told. Step 4 said so before asking.

## Alternative Flows

- First use: a manager who asks sees the policy and their own change together and accepts both once. Another member is told that a manager must allow this first.
- The request names no list: the member's current list is used, or the product asks which one.
- The Plan overlaps a known commitment of someone who takes part: the product shows the overlap in the same offer, and the member decides.
- The household has no confirmed time zone: the product does not guess a time. It explains how a manager can confirm the zone.
- The member presses Undo: everything that request changed is reversed.
- The member cancels an offer: nothing changes.

## Failure Conditions

- Another member presses Confirm, Cancel or Undo: nothing happens.
- The offer expired, the list was archived, or access changed: nothing changes and the product says why.
- Someone changed the same item before Undo: the product says so and undoes nothing.
- A child asks for a Plan for somebody else, or to change one that an adult created: the product says that an adult can do it.
- The request is not supported, for example inviting a new person: the product says so and links to the web app.
- Interpretation is unavailable: the product says so. Direct Agenda and list reads still work.
- The receipt may not have arrived: the change is not repeated, and the list or Agenda shows the truth.

## Postconditions

The request produced one household change, or none. The affected area records who asked for it, and who confirmed or undid it. The request and its result are in the history of that conversation.
