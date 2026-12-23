---
id: BR-CHAT-MEMBER-ACCESS
type: business-rule
title: Chat threads are limited to their household participants
status: active
uses-terms:
  - TERM-CHAT-THREAD
  - TERM-CHAT-MESSAGE
---

## Rule

A Chat thread belongs to one household and can be read only by its participating members while they have access to that household. The archive accepts no new messages or participants.

## Rationale

Conversation history may contain private household information and must follow household membership boundaries.

## Examples

- A participating household member can read the thread.
- A household member who is not a participant cannot read a private thread.
- A member whose household access has been removed cannot continue to access that household's threads.

## Exceptions

None.
