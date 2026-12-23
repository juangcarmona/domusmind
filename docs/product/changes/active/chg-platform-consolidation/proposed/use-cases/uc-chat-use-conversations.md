---
id: UC-CHAT-USE-CONVERSATIONS
type: use-case
title: "Read retained web conversations"
status: active
primary-actor: ACT-HOUSEHOLD-MEMBER
bounded-context: BC-CHATS
governed-by:
  - BR-CHAT-MEMBER-ACCESS
uses-terms:
  - TERM-CHAT-THREAD
  - TERM-CHAT-MESSAGE
---

## Goal

Read an earlier web conversation, including any assistant responses in it.

## Trigger

A participant opens the conversation archive from Settings or an existing link.

## Preconditions

- The member is authenticated and has access to the household.
- The member participated in the conversation.

## Main Flow

1. The member opens a conversation they participated in.
2. They read its messages. Assistant responses show which provider produced them.

## Alternative Flows

- To talk or ask something new, the member uses the family group. The archive has no message box and no assistant.

## Failure Conditions

- A member who did not participate cannot read a private conversation or learn that it exists.
- A member without access to the household cannot read its conversations.

## Postconditions

Reading changes nothing and starts no inference.
