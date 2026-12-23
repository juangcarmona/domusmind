---
id: UC-CHAT-USE-CONVERSATIONS
type: use-case
title: "Keep and continue private conversations"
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

Return to an earlier conversation with the agents and continue it with its context.

## Trigger

A member opens Chats in the web app.

## Preconditions

The member is signed in and has access to the household.

## Main Flow

1. The member sees their own conversations and opens one, or starts a new one.
2. They read what was asked, answered and changed.
3. They write again, and the agents take the earlier messages of that conversation into account.

## Alternative Flows

- A household manager opens a child's conversations: they can read them and nothing else.
- Something the agents said earlier has changed since: the new answer uses the current household record, not the earlier message.

## Failure Conditions

- Someone who may not read it opens the link: they learn neither its content nor that it exists.
- The member loses access to the household: they cannot open their conversations in it.

## Postconditions

The conversation is kept for this member, and household managers can read it if the member is a child.
