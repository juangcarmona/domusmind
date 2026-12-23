---
id: SB-TELEGRAM-ORDINARY-MESSAGE
type: structured-behaviour
title: "Ordinary family conversation stays outside assistant processing"
status: active
illustrates:
  - UC-TELEGRAM-ASK
given:
  - A family group is paired
when: A person posts an ordinary message without an actual mention of the paired bot
then:
  - No model is invoked
  - No household data is queried
  - The message is not added to the conversation history; it stays only among the last 100 recent messages
  - No assistant answer is produced for that message
uses-terms:
  - TERM-TELEGRAM-EXPLICIT-MENTION
---
## Intent

What people say to each other starts nothing. DomusMind keeps the last 100 messages so that an agent can look back if someone later asks for something.

## Boundaries

Keeping recent messages does not permit an agent to read them without a request (BR-RECENT-MESSAGES). An independently authorized scheduled publication is not a reply to this ordinary message.
