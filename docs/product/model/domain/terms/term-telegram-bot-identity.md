---
id: TERM-TELEGRAM-BOT-IDENTITY
type: domain-term
title: "Bot integration identity"
status: active
defined-in: BC-CHATS
synonyms: []
uses-terms:
  - TERM-HOUSEHOLD
  - TERM-MEMBER
---
## Definition

A separately authorized nonhuman identity bound to the bot and household, with explicit revocable read and destination-disclosure scope.

## Distinguish From

It is neither a household Person nor a human sign-in account. A person's Telegram numeric identity binding attributes their request; it does not give the bot that person's password or all their permissions.

## Usage

Every operation checks current integration authority. An existing grant restricted to selected children's agenda remains restricted until a separately accepted grant expansion is explicitly issued; pairing alone does not broaden it.
