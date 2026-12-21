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

An enrolled member addresses the bot with a Telegram mention and `importar:` followed by a title in the caption of an original PDF in the verified family group.

## Preconditions

The verified group, originating update, selecting member and binding are current. Authenticated web upload and recovery are available.

## Main Flow

1. Admit the member’s selected attachment for a short-lived review in DomusMind.
2. In their authenticated Documents session, the sender reviews the PDF title and confirms private import.
3. Revalidate group and sender authority, retrieve the selected file and run the web PDF custody policy.
4. Revalidate authority before availability and present the result under the sender’s document permissions.

## Alternative Flows

Offer web upload if the file exceeds the channel’s supported limit. Repeated confirmation resolves to the same import.

## Failure Conditions

Unknown provenance, an invalid binding, revoked authority or unreliable download leaves no available Document. Untrusted content follows the web validation policy.

## Postconditions

The original becomes available as a private Document revision after durable custody and commit. The sender can share it through ordinary document permissions.
