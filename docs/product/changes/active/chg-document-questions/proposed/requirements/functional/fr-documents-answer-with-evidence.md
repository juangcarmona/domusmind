---
id: FR-DOCUMENTS-ANSWER-WITH-EVIDENCE
type: functional-requirement
title: Answer document questions with current evidence
status: draft
derived-from:
  - UC-DOCUMENTS-ASK-QUESTION
verification:
  - scenario: A question about the school lunch timetable returns the correct day's time with a link to the current authorized page and revision.
  - scenario: A question about a ceremony returns the ceremony details from the invitation and withholds an RSVP date absent from the source.
  - scenario: An image-only PDF is downloadable and findable by title and shows that it cannot answer content questions.
  - scenario: Revocation, replacement or audience change while answering prevents the answer and stale citations from being delivered.
uses-terms: []
---

## Requirement

DomusMind MUST identify the supporting current revision and page for each fact in a document answer. It MUST check the current reader or full group audience before disclosing evidence. If it cannot establish a supported fact or an accessible citation, it MUST explain the limitation without revealing inaccessible material. The member retains access to ordinary search and downloads subject to their own permissions.

## Rationale

Families need to verify document answers and keep control of who sees the supporting text. Referencing a date or time never creates a household action.
