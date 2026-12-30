---
id: SB-PERSONAL-GMAIL-SENDER-FREQUENCY
type: structured-behaviour
title: A member asks how often a sender emailed
status: active
illustrates:
  - UC-PERSONAL-GMAIL-REVIEW
given:
  - "the member has enabled three Gmail accounts"
  - "the sender has emailed several of those accounts"
when: "the member asks their personal agent how often the sender emailed them last month"
then:
  - "the reply identifies the date range and which accounts were covered"
  - "the reply reports the count of matching messages and links to supporting threads"
  - "if an account cannot be fully scanned the reply labels the count partial"
---

## Intent

The member can verify frequency and inspect the underlying correspondence.

## Boundaries

The count refers to messages in the member’s authorized mailboxes and distinguishes inspected results from missing coverage.
