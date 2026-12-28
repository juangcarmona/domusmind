---
id: FR-DOCUMENTS-ORGANIZE-ON-REQUEST
type: functional-requirement
title: "Move, rename and delete files on request"
status: draft
derived-from:
  - BR-DOCUMENT-FILE-CHANGES-CONFIRMED
verification:
  - scenario: "A member asks to move three files and confirms; the three are moved once, also if the button is pressed twice."
  - scenario: "A move would let more people open a file; the bot says who before the confirmation."
  - scenario: "A file changed after the proposal; it is not touched, and the bot shows it again."
  - scenario: "A member asks to delete a file through the bot and must confirm the deletion."
uses-terms:
  - TERM-HOUSEHOLD-FILES
---

## Requirement

A member MUST be able to ask the bot to move, rename or delete files that they are allowed to change in DomusMind. Each request MUST follow BR-DOCUMENT-FILE-CHANGES-CONFIRMED.

## Rationale

The person who receives the paper in the chat should be able to put it in order there.
