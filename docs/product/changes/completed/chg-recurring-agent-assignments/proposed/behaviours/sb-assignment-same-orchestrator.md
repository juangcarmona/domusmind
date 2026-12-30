---
id: SB-ASSIGNMENT-SAME-ORCHESTRATOR
type: structured-behaviour
title: "Chats and Telegram address the same named Owl"
status: draft
illustrates: [UC-MANAGE-RECURRING-AGENT-ASSIGNMENT, BR-NAMED-AGENT-INSTANCES]
given:
  - "A manager configures Jeffrey and Atlas as separate instances of type Owl"
  - "The manager selects Jeffrey as the coordinating instance for the verified Telegram family group"
  - "A linked member has a recurring assignment for Jeffrey"
when: "The member addresses Jeffrey in Chats and asks the assistant in that verified Telegram group"
then:
  - "Both channels resolve to Jeffrey’s stable identity and present his display name"
  - "Atlas remains independently selectable and receives none of that work"
  - "Renaming Jeffrey keeps the same assignment and channel references"
  - "Each channel applies its own conversation permissions"
uses-terms: [TERM-AGENT-INSTANCE]
---

## Intent

Chats and Telegram address the same named Owl.

## Boundaries

The scenario does not move conversation history between the channels.
