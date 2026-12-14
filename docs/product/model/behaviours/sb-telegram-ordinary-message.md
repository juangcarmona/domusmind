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
  - No message content is ingested into DomusMind history or retained operational content
  - No assistant answer is produced for that message
uses-terms:
  - TERM-TELEGRAM-EXPLICIT-MENTION
---
## Intent

Pairing is not consent for passive listening or full-history mirroring.

## Boundaries

Minimal transport eligibility filtering is not model processing or permission to retain ordinary content. An independently authorized scheduled publication is not a reply to this ordinary message.
