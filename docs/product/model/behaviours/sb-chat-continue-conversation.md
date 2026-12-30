---
id: SB-CHAT-CONTINUE-CONVERSATION
type: structured-behaviour
title: "A member returns to a conversation and nobody else finds it"
status: active
illustrates:
  - UC-CHAT-USE-CONVERSATIONS
  - BR-CHAT-MEMBER-ACCESS
given:
  - "Ana asked the agents something last week in Chats"
  - "Luis is a household manager"
when: "Ana opens her history and writes again in that conversation, and Luis looks for it"
then:
  - "the earlier questions and answers are there, in order, and the new one follows them"
  - "Luis cannot read it or write in it, and learns nothing about it"
uses-terms:
  - TERM-CHAT-THREAD
  - TERM-CHAT-MESSAGE
  - TERM-ASSISTANT-RESPONSE
---

## Intent

A conversation is worth keeping only while it is private.

## Boundaries

None.
