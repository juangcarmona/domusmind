---
id: SB-TELEGRAM-ASSISTANT-PERMISSION-STAYS
type: structured-behaviour
title: "The decision about the bot lasts until a manager ends it"
status: active
illustrates:
  - UC-TELEGRAM-ASK
  - BR-TELEGRAM-JOB-POLICY
given:
  - "a manager let the bot help in the group two months ago, and the daily summary is on"
when: "a member writes a question to the bot, and later the manager ends the decision"
then:
  - "the bot answers the question"
  - "after that, the bot answers nothing more in the group and the daily summary stops"
  - "the group stays linked, and the manager can let the bot help again with one decision"
uses-terms:
  - TERM-TELEGRAM-GROUP-ANSWER
---

## Intent

A household does not renew a permission every month.

## Boundaries

None.
