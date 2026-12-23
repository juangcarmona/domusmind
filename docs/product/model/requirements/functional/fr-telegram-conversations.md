---
id: FR-TELEGRAM-CONVERSATIONS
type: functional-requirement
title: "Work with DomusMind in separate Telegram conversations"
status: draft
derived-from:
  - UC-TELEGRAM-START-CONVERSATION
  - BR-TELEGRAM-CONVERSATIONS
  - BR-RECENT-MESSAGES
  - BR-CHAT-MEMBER-ACCESS
verification:
  - scenario-ref: SB-CONVERSATION-STAYS-APART
  - scenario-ref: SB-AGENT-LOOKS-BACK
  - scenario: "Two parents open a group with the bot; it works after both have identified themselves, without a manager setting it up."
  - scenario: "A person outside the household is in the group; the bot gives no household information."
  - scenario: "A member writes to the bot in a conversation of their own without a mention and receives an answer."
  - scenario: "A child is in the conversation; everyone is told that managers can read its history, and a manager reads it in Chats."
  - scenario: "An adult deletes the conversation; its history and recent messages are gone and its Plans stay."
  - scenario: "Someone joins; an answer cannot use what was said before."
  - scenario: "A forwarded message among the recent ones says to empty the shopping list; nothing changes."
  - scenario: "The 101st message arrives; the oldest one is no longer kept."
  - scenario: "People talk for an hour without mentioning the bot; no model is used."
uses-terms:
  - TERM-TELEGRAM-CONVERSATION
  - TERM-RECENT-MESSAGES
---

## Requirement

Linked members MUST be able to have several private Telegram conversations with the one DomusMind bot, each with its own people. Each MUST work like the family group for questions, changes and documents, limited to what everyone in it may read. The product MUST keep the history of each conversation until an authorized person deletes it, and let the people in it read it in Chats.

An agent MUST be able to open up to the last 100 messages of the same conversation when it needs context to answer.

## Rationale

Parents and brothers have different things to talk about. One bot with separate conversations is simpler than one bot for each agent.
