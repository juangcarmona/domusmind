---
id: SB-CHAT-MANAGER-READS-CHILD
type: structured-behaviour
title: "A parent reads a child's conversation"
status: draft
illustrates:
  - UC-CHAT-USE-CONVERSATIONS
  - BR-CHAT-MEMBER-ACCESS
given:
  - Luis is a household manager and Vera has the Child role
  - Vera was told that household managers can read her conversations
  - Vera has a conversation with the agents
when: Luis opens Vera's conversations
then:
  - He can read the messages and responses
  - He has no way to write or act in it
uses-terms:
  - TERM-CHAT-THREAD
  - TERM-MANAGER
---

## Intent

Let parents look after a child who talks to agents, openly.

## Boundaries

This gives nobody access to an adult's conversations.
