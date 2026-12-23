---
id: FR-CHAT-MANAGE-THREADS
type: functional-requirement
title: "Keep private conversations with the agents"
status: active
derived-from:
  - UC-CHAT-USE-CONVERSATIONS
  - BR-CHAT-MEMBER-ACCESS
verification:
  - scenario: A member starts a conversation, returns the next day and continues it with its context.
  - scenario: Another member, including a manager, cannot list, read or write in an adult's conversation.
  - scenario-ref: SB-CHAT-MANAGER-READS-CHILD
  - scenario: A child opens Chats for the first time; before writing, they see that household managers can read their conversations.
  - scenario: A manager tries to write, confirm or undo in a child's conversation; nothing happens.
  - scenario: A member whose household access ended cannot open their conversations.
  - scenario: A Plan changed after the agents mentioned it; a follow-up question receives the current time.
uses-terms:
  - TERM-CHAT-THREAD
  - TERM-CHAT-MESSAGE
---

## Requirement

A member MUST be able to start, reopen and continue their own conversations with the agents. Reading MUST follow BR-CHAT-MEMBER-ACCESS: the member alone, or also the household managers when the member is a child, who MUST be told. The product MUST NOT offer conversations between members or with other households.

When a member continues a conversation, the agents MUST use current household information and current permissions, not what an earlier message said.

## Rationale

A conversation is useful later only if it is still private and does not repeat old facts as if they were current.
