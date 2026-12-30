---
id: SB-TELEGRAM-MODEL-DOWN-SHOWS-CONTROLS
type: structured-behaviour
title: "Without a model the bot says so and shows the direct reads"
status: active
illustrates:
  - UC-TELEGRAM-ASK
  - BR-DIRECT-READS-WITHOUT-AGENTS
given:
  - "the assistant is allowed and no model is available"
when: "a member writes 'Añade 2 litros de leche' to the bot"
then:
  - "the bot says that it cannot interpret the message now"
  - "it shows buttons for the Agenda of today, the Agenda of tomorrow and the shared lists"
  - "nothing changes"
uses-terms:
  - TERM-TELEGRAM-GROUP-ANSWER
---

## Intent

Nobody takes a failure for an empty answer.

## Boundaries

None.
