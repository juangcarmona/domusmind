---
id: FR-TELEGRAM-PRIVATE-SHEPHERD
type: functional-requirement
title: Receive an authorized private Shepherd answer
status: active
derived-from: [UC-TELEGRAM-PRIVATE-ASK, BR-TELEGRAM-PRIVATE-BINDING]
verification:
  - scenario: A member links after authenticating and receives one authorized agenda answer in the enrolled private chat.
  - scenario: Disable membership after the read and before delivery and observe no household disclosure to the chat.
  - scenario: Duplicate delivery, forwarded content and a different chat produce no additional admitted household work.
---

## Requirement

Provide a scoped, explicitly linked private read-only channel after the scheduled family Agenda has been verified. Keep invocation, evidence and output transient across all product-managed processing. Explain Telegram visibility, local and hosted processors if used, and revocation before activation. A private channel must have separate delivery authority from the family group.

## Rationale

A household member needs a private place to ask the agent without opening operator access or widening group disclosure.
