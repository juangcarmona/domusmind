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

The member sends a message in a dedicated private web chat bound to their personal agent.

Telegram mail review is deferred to a later delivery.

## Preconditions

- The member is an adult.
- The member has authorized at least one Gmail account.

## Main Flow

1. Resolve the owner and the agent bound to the conversation. Use all enabled accounts unless the owner narrows the request.
2. Search the available message history and read relevant message content. Skip attachments.
3. Return findings with source links and account names. Distinguish commitments the member made from proposals, urgency supported by the message from possible urgency, and a matching reply from related or ambiguous mail.

## Alternative Flows

- If a source is unavailable, return the available findings and identify the gap.

## Failure Conditions

- Refuse access if the audience or current grant does not allow it.

## Postconditions

- The member can open the original threads. The source mail is read-only.
