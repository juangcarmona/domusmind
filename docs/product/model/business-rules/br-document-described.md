---
id: BR-DOCUMENT-DESCRIBED
type: business-rule
title: "Every document is described, and found by what it is about"
status: draft
applies-to:
  - BC-HOUSEHOLD-DOCUMENTS
uses-terms:
  - TERM-DOCUMENT-DESCRIPTION
---

## Rule

- DomusMind writes a description of each document that it could read, without anybody asking.
- Search uses the description and the text. A member can look for "the papers of the boiler" without knowing a name or a folder.
- A description connects a document to things that the household already has in DomusMind, such as an Asset or a member. DomusMind MUST NOT create an Asset or a member from a document. It may propose one.
- An answer takes its facts from the document and not from the description.
- Who may see a description is who may learn from the document.
- Folders stay as the family orders them. A description moves no file.

## Rationale

People remember what a paper was about, not where they put it.

## Examples

- Juan asks for the papers of the car. He gets the insurance, the last service and the purchase invoice, from three folders.
- DomusMind connects an invoice to the wrong boiler. Ana corrects it, and it stays corrected.

## Exceptions

None.
