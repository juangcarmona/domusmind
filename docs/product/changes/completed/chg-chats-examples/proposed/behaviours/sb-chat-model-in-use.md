---
id: SB-CHAT-MODEL-IN-USE
type: structured-behaviour
title: "Members know which model processes what they ask"
status: active
illustrates:
  - UC-CHAT-ASK-ASSISTANT
  - BR-HOUSEHOLD-CONTENT-PROCESSING
given:
  - "the installation uses a local model"
  - "it also has a hosted one that no manager has selected"
when: "a member opens Settings, and a manager allows the assistant in Telegram"
then:
  - "both see the local model, and that it is local"
  - "the hosted one does not appear and receives nothing"
  - "a change of model makes Telegram ask the manager again"
uses-terms:
  - TERM-ASSISTANT-PROVIDER-TARGET
---

## Intent

Nobody has to guess where the words of the family go.

## Boundaries

None.
