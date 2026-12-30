---
id: SB-TELEGRAM-ASSISTANT-PERMISSION-STAYS
type: structured-behaviour
title: "The permission of the assistant lasts until a manager withdraws it"
status: active
illustrates:
  - UC-TELEGRAM-ASK
  - BR-TELEGRAM-JOB-POLICY
given:
  - "the group reads the household Agenda and a daily summary is on"
  - "a manager allowed the assistant two months ago"
when: "a member writes a question to the bot, and later the manager withdraws the permission"
then:
  - "the assistant answers the question"
  - "after the withdrawal, the bot says that it cannot interpret messages and shows the direct controls"
  - "the direct reads and the daily summary go on"
uses-terms:
  - TERM-TELEGRAM-GROUP-ANSWER
---

## Intent

A household does not renew a permission every month.

## Boundaries

None.
