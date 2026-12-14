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

The web @dm convention and its thread behavior do not define Telegram eligibility. A reply to a bot without an actual mention is not an invocation.

## Usage

A mention starts assistance only when the human sender is individually bound and authorized and the group audience is currently valid. Scheduled publication uses a separate explicit job grant, not a fabricated mention.
