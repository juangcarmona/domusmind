---
id: FR-DOCUMENTS-FIND-BY-SUBJECT
type: functional-requirement
title: "Find papers by what they are about"
status: draft
derived-from:
  - BR-DOCUMENT-DESCRIBED
  - UC-DOCUMENTS-ASK-QUESTION
verification:
  - scenario: "A member asks for the papers of the boiler; they come from different folders and none has 'boiler' in its name."
  - scenario: "A member opens the car in Household Assets and sees its papers, except those that they cannot open."
  - scenario: "A member connects a paper to an Asset by hand and removes it; the file does not change."
  - scenario: "A member corrects a description; the next reading of the same file does not undo it."
uses-terms:
  - TERM-DOCUMENT-DESCRIPTION
  - TERM-ASSET-DOCUMENT
---

## Requirement

A member MUST be able to find documents by kind, person, thing, organisation or date, from the bot, from Documents and from the Asset they are about. A member MUST be able to connect a document to an Asset and to remove that connection.

## Rationale

The household has few things and many papers about them.
