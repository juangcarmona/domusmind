---
id: UC-TELEGRAM-REQUEST-HOUSEHOLD-ACTION
type: use-case
title: "Change something in the household from the family group"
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

A linked member mentions the bot in the verified family group and asks for a supported change: create a shopping list, add, remove or mark products, or create a Plan for themselves.

## Preconditions

The group audience is verified and a manager has accepted the family action policy. The member can make the same change in the web app. A child with a linked account may ask for the same changes they can make there.

## Main Flow

1. The member writes the request in their own words.
2. The product works out the change. If something is missing or ambiguous, it asks in the chat.
3. For a shopping change, the product applies it at once and replies with what changed, a link and Undo.
4. For a Plan, the product shows it with Confirm and Cancel. The member confirms with one tap or by replying to that message. The product checks everything again, creates the Plan and replies with a link.

## Alternative Flows

- First use: a manager who asks sees the policy and their own change together and accepts both once. Another member is told that a manager must allow this first.
- The request names no list: the member's current list is used, or the product asks which one.
- The Plan overlaps a known commitment of that member: the product shows the overlap in the same offer, and the member decides.
- The household has no confirmed time zone: the product does not guess a time. It explains how a manager can confirm the zone.
- The member presses Undo: everything that request changed is reversed.
- The member cancels an offer: nothing changes.

## Failure Conditions

- Another member presses Confirm, Cancel or Undo: nothing happens.
- The offer expired, the list was archived, or access changed: nothing changes and the product says why.
- Someone changed the same item before Undo: the product says so and undoes nothing.
- The request is not supported, for example a Plan for somebody else: the product says so and links to the web app.
- Interpretation is unavailable: the product says so. Direct Agenda and list reads still work.
- The receipt may not have arrived: the change is not repeated, and the list or Agenda shows the truth.

## Postconditions

The request produced one household change, or none. The affected area records who asked for it, and who confirmed or undid it. No conversation history was stored.
