---
id: TERM-RECENT-MESSAGES
type: domain-term
title: "Recent messages"
status: draft
defined-in: BC-CHATS
uses-terms:
  - TERM-TELEGRAM-CONVERSATION
---

## Definition

The last 100 text messages of one Telegram conversation, including those not addressed to the bot, kept so that an agent can look back when it needs context to answer.

## Distinguish From

**Conversation history**: what members asked the bot and what it answered. History is kept until someone deletes it. Recent messages are replaced as new ones arrive.

## Usage

Telegram does not let a bot read earlier messages, so DomusMind keeps them as they arrive. An agent never sees more than these 100.
