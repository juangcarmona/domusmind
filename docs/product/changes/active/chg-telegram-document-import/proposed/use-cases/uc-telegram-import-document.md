---
id: UC-TELEGRAM-IMPORT-DOCUMENT
type: use-case
title: Save a PDF from an explicit Telegram caption
status: active
primary-actor: ACT-HOUSEHOLD-MEMBER
supporting-actors: [ACT-TELEGRAM-BOT]
bounded-context: BC-CHATS
governed-by: [BR-TELEGRAM-CLOSED-AUDIENCE]
---

## Goal

Keep an explicitly selected attachment under the household’s Document access policy.

## Trigger

An enrolled member addresses the bot with a real mention and a save instruction followed by a title in the caption of an original PDF in the verified family group.

## Preconditions

The verified group, originating update, selecting member and binding are current. Authenticated web upload and recovery are available.

## Main Flow

1. Read the eligible caption as the sender's instruction for the private or current-family audience.
2. Revalidate verified group, actor binding and household access before requesting the attachment.
3. Validate and durably store the original PDF with its first revision and exact grants.
4. Revalidate authority and send a generic receipt with an authenticated link. Show the outcome in the sender's Documents history.

## Alternative Flows

Offer web upload if the file exceeds the channel’s supported limit. An uncertain receipt leaves the result available from Documents. A repeated update resolves to the same import.

## Failure Conditions

Unknown provenance, an invalid binding, revoked authority or unreliable download leaves no available Document. Untrusted content follows the web validation policy.

## Postconditions

The original becomes available with the caption’s explicit reader grants after durable custody and commit. Future members receive access through an explicit document permission.
