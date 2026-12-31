---
id: SB-TELEGRAM-HELP-EXAMPLES
type: structured-behaviour
title: "The bot shows what the group can ask"
status: active
illustrates:
  - UC-TELEGRAM-ASK
  - BR-TELEGRAM-CLOSED-AUDIENCE
given:
  - "the family group is verified and Ana is linked"
  - "saving PDFs from Telegram is not turned on"
when: "Ana mentions the bot and writes /help"
then:
  - "the bot replies to her in the group with short examples: the Agenda, the shared lists, the shopping, the inventory and the documents"
  - "it says which of them need something to be turned on first"
  - "no model is used and the reply holds no household information"
uses-terms:
  - TERM-TELEGRAM-EXPLICIT-MENTION
---

## Intent

Nobody has to remember how to ask.

## Boundaries

The words and the order of the examples are free. Telegram does not guarantee that the reply arrives once.
