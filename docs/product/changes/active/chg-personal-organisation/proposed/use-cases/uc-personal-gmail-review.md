---
id: UC-PERSONAL-GMAIL-REVIEW
type: use-case
title: Review personal Gmail
status: active
primary-actor: ACT-HOUSEHOLD-MEMBER
supporting-actors: []
bounded-context: BC-CHATS
governed-by:
  - BR-AGENT-WORK-IS-GRANTED
---

## Goal

Identify mail requiring the member’s attention across their Gmail accounts.

## Trigger

The member asks for a review in an eligible private conversation.

## Preconditions

- The member has authorized at least one Gmail account.

## Main Flow

1. Resolve the member and the selected accounts.
2. Read authorized threads relevant to the request.
3. Return findings with source links and account names.

## Alternative Flows

- If a source is unavailable, return the available findings and identify the gap.

## Failure Conditions

- Refuse access if the audience or current grant does not allow it.

## Postconditions

- The member can open the original threads. The source mail is read-only.
