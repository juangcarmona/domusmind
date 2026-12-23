---
id: BR-CHAT-MEMBER-ACCESS
type: business-rule
title: "A conversation with the agents belongs to one member"
status: active
uses-terms:
  - TERM-CHAT-THREAD
  - TERM-CHAT-MESSAGE
---

## Rule

A Chat thread belongs to one member of one household. Only that member can write in it or continue it, and only while they have access to the household. Nobody can be added to it.

Nobody else can read an adult's conversation, including household managers. Household managers can read the conversations of a member with the Child role (BR-CHILD-INFORMATION-OPEN-TO-MANAGERS). The product MUST tell the child so before their first message and keep it visible in Chats. A manager reads only; they cannot write, act or undo in the child's name.

Earlier shared threads and Inbox records MUST NOT be shown on any interface or used by any agent. They stay stored under their previous access rules until the owner decides on their deletion.

## Rationale

Conversation history may contain private household information and must follow household membership boundaries.

## Examples

- Ana continues a conversation she started last week.
- Luis, who is a manager, cannot read it or see that it exists.
- Luis opens the conversations of his ten-year-old daughter. She was told on her first visit that her parents could read them.
- A member whose household access has been removed cannot continue to access their threads in it.

## Exceptions

None.
