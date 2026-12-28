---
id: SB-DOCUMENT-SHARED-WITH-TWO
type: structured-behaviour
title: "A folder for two stays between two"
status: draft
illustrates:
  - UC-DOCUMENTS-ASK-QUESTION
  - BR-DOCUMENT-WHO-MAY-ASK
given:
  - Juan shares a known folder with the mortgage contract only with Ana
  - Juanito is also in the family group
when: Juan asks in the family group what the mortgage contract says
then:
  - The bot answers that it found nothing it can share there
  - It does not say that the contract exists
  - The same question in the conversation of Juan and Ana gets the answer with its page
uses-terms:
  - TERM-DOCUMENT
---

## Intent

Use the current document permissions, wherever the question is asked.

## Boundaries

Juan may tell the family himself.
