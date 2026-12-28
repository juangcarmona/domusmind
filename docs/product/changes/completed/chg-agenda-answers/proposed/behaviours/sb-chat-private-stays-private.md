---
id: SB-CHAT-PRIVATE-STAYS-PRIVATE
type: structured-behaviour
title: "A private question stays out of the group"
status: draft
illustrates:
  - UC-CHAT-ASK-ASSISTANT
  - BR-CHAT-MEMBER-ACCESS
given:
  - Marcos asked the agents in Chats about an appointment on his own external calendar
when: Ana asks the bot in the group what Marcos has that day
then:
  - The answer contains only what the group may see
  - It says at most that Marcos is busy at that time, without what the appointment is, and does not mention the conversation
uses-terms:
  - TERM-CHAT-THREAD
---

## Intent

Keep private conversations private when the same agents serve the group.

## Boundaries

A household Plan he created from Chats is visible under the usual Agenda rules.
