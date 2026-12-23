---
id: SB-CONVERSATION-STAYS-APART
type: structured-behaviour
title: "A parents-only answer stays with the parents"
status: draft
illustrates:
  - UC-TELEGRAM-START-CONVERSATION
  - BR-TELEGRAM-CONVERSATIONS
given:
  - Juan and Gema have a conversation with the bot and both may read a contract that their children may not
  - They asked there when it ends and the bot answered
when: A child asks the bot in the family group about contracts
then:
  - The answer mentions neither the contract nor the parents' question
uses-terms:
  - TERM-TELEGRAM-CONVERSATION
---

## Intent

Let the same bot serve different people without mixing what they say.

## Boundaries

The parents can still ask again in their own conversation.
