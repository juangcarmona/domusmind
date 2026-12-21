---
id: UC-TELEGRAM-IMPORT-DOCUMENT
type: use-case
title: Review an explicitly selected Telegram attachment in DomusMind
status: active
primary-actor: ACT-HOUSEHOLD-MEMBER
supporting-actors: [ACT-TELEGRAM-BOT]
bounded-context: BC-CHATS
governed-by: [BR-TELEGRAM-CLOSED-AUDIENCE]
---

## Goal

Keep an explicitly selected attachment under the household’s Document access policy.

## Trigger

An enrolled member explicitly selects one attachment in the verified family group.

## Preconditions

The verified group, originating update, selecting member and binding are current. Authenticated web upload and recovery are available.

## Main Flow

1. Admit the member’s selected attachment for a short-lived review in DomusMind.
2. In their own authenticated session the member approves the file and its audience.
3. Recheck the authority and persist the validated original using the web custody policy.
4. Show the private result in DomusMind.

## Alternative Flows

Offer web upload if the file exceeds the channel’s supported limit. Repeated confirmation resolves to the same import.

## Failure Conditions

Unknown provenance, an invalid binding, revoked authority or unreliable download leaves no available Document. Untrusted content follows the web validation policy.

## Postconditions

An authorized Document revision is available only after durable custody. Its availability creates no Telegram disclosure.
