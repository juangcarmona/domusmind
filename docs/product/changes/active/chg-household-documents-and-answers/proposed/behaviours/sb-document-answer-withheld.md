---
id: SB-DOCUMENT-ANSWER-WITHHELD
type: structured-behaviour
title: "A restricted document stops an answer in progress"
status: draft
illustrates:
  - UC-DOCUMENTS-ASK-QUESTION
  - BR-DOCUMENT-ANSWER-EVIDENCE
given:
  - An answer about a family contract is being prepared for the group
when: A manager restricts the contract to two people before the answer is sent
then:
  - No answer or citation from the contract is sent to the group
uses-terms:
  - TERM-DOCUMENT-ACCESS-POLICY
---

## Intent

Apply a restriction to work that has already started.

## Boundaries

Messages already delivered to Telegram cannot be recalled.
