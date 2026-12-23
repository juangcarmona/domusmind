---
id: SB-DOCUMENT-FROM-GROUP-NOT-SAVED
type: structured-behaviour
title: "An ignored question saves nothing"
status: draft
illustrates:
  - UC-TELEGRAM-IMPORT-DOCUMENT
  - BR-DOCUMENT-SAVE-FROM-GROUP
given:
  - Marcos forwarded a payslip to the family group
  - The bot asked him whether to keep it
when: He does not answer within the time limit
then:
  - No document is created
  - The file was never downloaded or processed
uses-terms:
  - TERM-DOCUMENT
---

## Intent

Keep silence from becoming consent.

## Boundaries

The file stays in Telegram under its own rules.
