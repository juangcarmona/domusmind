---
id: TERM-TELEGRAM-EXPLICIT-MENTION
type: domain-term
title: "Explicit bot mention"
status: active
defined-in: BC-CHATS
synonyms: []
uses-terms:
  - TERM-TELEGRAM-BOT-IDENTITY
---
## Definition

An actual Telegram mention identifying this paired bot anywhere in an original text message, rather than a plain name, quoted text, forwarded attribution or mention of a different bot.

## Distinguish From

Threads in Chats and a Telegram conversation with only one person need no mention: every message there is for the bot. A reply without a mention does not start a new kind of request. A member may answer a question or offer that the bot addressed to them, by replying to that exact message or pressing its button. Replying, without a mention, to one of their own earlier shopping results continues with that list while the product still keeps the delivery record of that message.

## Usage

A mention starts assistance only when the human sender is individually bound and authorized and the audience of the conversation is currently valid. Scheduled publication uses a separate explicit job grant, not a fabricated mention.
