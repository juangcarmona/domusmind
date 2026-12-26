---
id: SB-DOCUMENT-FROM-GROUP-NOT-SAVED
type: structured-behaviour
title: "An ignored question saves nothing"
status: draft
illustrates:
  - UC-TELEGRAM-IMPORT-DOCUMENT
  - BR-DOCUMENT-SAVE-FROM-GROUP
given:
  - Juan forwarded a payslip to the family group by mistake
  - The bot asked him whether to save it
when: He does not answer within the time limit
then:
  - No file is created in the configured family storage
  - The file was never downloaded or read
uses-terms:
  - TERM-HOUSEHOLD-FILES
---

## Intent

Keep silence from becoming consent.

## Boundaries

The file stays in Telegram under its own rules.
