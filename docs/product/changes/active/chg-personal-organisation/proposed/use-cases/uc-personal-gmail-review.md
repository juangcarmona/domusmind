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

Answer the member’s questions about messages, senders and message frequency across their Gmail accounts, with links to the original threads.

## Trigger

The member asks their own agent a question about mail in their personal chat.

## Preconditions

- The member has authorized at least one Gmail account.

## Main Flow

1. Resolve the owner, their personal agent, and all enabled accounts unless the owner narrows the request.
2. Read authorized threads relevant to the request.
3. Return findings with source links and account names.

## Alternative Flows

- If a source is unavailable, return the available findings and identify the gap.

## Failure Conditions

- Refuse access if the audience or current grant does not allow it.

## Postconditions

- The member can open the original threads. The source mail is read-only.
