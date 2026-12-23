---
id: FR-CHAT-MANAGE-THREADS
type: functional-requirement
title: "Keep web conversations as a private readable archive"
status: active
derived-from:
  - UC-CHAT-USE-CONVERSATIONS
  - BR-CHAT-MEMBER-ACCESS
verification:
  - scenario: A participant reads a message posted before the archive closed; no interface accepts a new one.
  - scenario: A member who is not a participant cannot retrieve a private conversation.
  - scenario: A participant loses access to conversations when their household access is removed.
uses-terms:
  - TERM-CHAT-THREAD
  - TERM-CHAT-MESSAGE
---

## Requirement

The product MUST let a participant read their retained web conversations, including stored assistant responses and their provider attribution. It MUST limit each private thread to its participants and their current household access. It MUST NOT accept a new conversation, message or assistant request, on any interface.

## Rationale

Members keep their history. New conversation happens in the family group.
