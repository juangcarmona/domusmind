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

A linked member mentions the bot in the verified family group and asks for a supported change: create a shopping list, add products, mark products bought or create a Plan for themselves.

## Preconditions

The group audience is verified. The member can make the same change in DomusMind.

## Main Flow

1. The member writes the request in their own words.
2. The product works out the change. If something is missing or ambiguous, it asks in the chat.
3. The product shows the exact change with Confirm and Cancel.
4. The member confirms with one tap or by replying to that message.
5. The product checks everything again and the owning area applies the change once.
6. The product replies with what changed and a link to it.

## Alternative Flows

- First use: a manager who asks sees the policy and their own change together and confirms both. Another member is told that a manager must allow this first.
- The request names no list: the member's current list is used, or the product asks which one.
- A new Plan overlaps a known commitment of that member: the product shows the overlap, and the member may still confirm.
- The household has no confirmed time zone: the product does not guess a time. It explains how a manager can confirm the zone.
- The member cancels: nothing changes.

## Failure Conditions

- Another member presses the button: nothing happens and the offer stays open for the person who asked.
- The offer expired, the list was archived, or access changed: nothing changes and the product says why.
- The request is not supported, for example a Plan for somebody else: the product says so and links to the web app.
- Interpretation is unavailable: the product says so. Direct Agenda and list reads still work.
- The receipt may not have arrived: the change is not repeated, and the list or Agenda shows the truth.

## Postconditions

One confirmation produced one household change, or none. The affected area records who requested and confirmed it. No conversation history was stored.
