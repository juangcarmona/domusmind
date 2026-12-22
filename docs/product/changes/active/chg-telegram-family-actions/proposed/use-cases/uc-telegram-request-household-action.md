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

The verified group has a current manager approval for the operation and the member can perform the same action in DomusMind.

## Main Flow

1. Interpret the request as a supported action and identify any missing detail.
2. Resolve clarification or required confirmation in the same group with the same member.
3. Recheck the actor, audience and action authority. Commit through the ordinary domain command and record the result once.
4. Report the result and an authenticated link the member can reopen.

## Alternative Flows

Ask for an explicit hour when it could mean morning or evening. If the proposed time overlaps a known timed commitment, explain the conflict and await the member's decision under the approved scheduling policy. If the outcome is uncertain, provide the available verification path.

## Failure Conditions

An unrecognized action, missing consent, changed group, expired approval or revoked member does not commit a change. Replayed updates or confirmations cannot commit twice.

## Postconditions

A confirmed result corresponds to one domain change. The household can review its provenance from the affected feature.
