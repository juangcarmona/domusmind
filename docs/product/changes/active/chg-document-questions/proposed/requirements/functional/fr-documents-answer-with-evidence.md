---
id: FR-DOCUMENTS-ANSWER-WITH-EVIDENCE
type: functional-requirement
title: Answer document questions with current evidence
status: draft
derived-from:
  - UC-DOCUMENTS-ASK-QUESTION
verification:
  - scenario: A signed-in member submits one question after seeing the local processing explanation and can proceed without a further confirmation.
  - scenario: An explicit request in a verified group with the document capability enabled can search across the indexed documents shared with its current audience.
  - scenario: A household manager enables and disables group document answers from one Telegram settings card. Disabling or changing the verified audience prevents delivery under the earlier approval.
  - scenario: A question across the authorized library about the school lunch timetable returns the correct day's time with a link to the current authorized page and revision.
  - scenario: A question about today or tomorrow uses the configured household date. A missing or invalid time zone, or an unsupported period, prompts for a concrete date before retrieval.
  - scenario: A question about a ceremony returns the ceremony details from the invitation and withholds an RSVP date absent from the source.
  - scenario: An image-only PDF is downloadable and findable by title and shows that it cannot answer content questions.
  - scenario: Revocation, replacement or audience change while answering prevents the answer and stale citations from being delivered.
uses-terms: []
---

## Requirement

DomusMind MUST identify the supporting current revision and page for each fact in a document answer. It MUST check the current reader or full group audience before disclosing evidence. If it cannot establish a supported fact or an accessible citation, it MUST explain the limitation without revealing inaccessible material. The member retains access to ordinary search and downloads subject to their own permissions.

A voluntary authenticated web submission after the processing and source explanation MUST suffice for one attempt when local policy and current access permit it. The product MUST use local processing for this capability. Group use MUST rely on a separate decision saved by a household manager in Telegram settings and on actual document sharing with all current recipients. The manager MUST be able to disable the capability there. A replacement pairing or a changed verified audience MUST require a new decision. Question submission cannot widen existing grants.

## Rationale

Families need to verify document answers and keep control of who sees the supporting text. Referencing a date or time never creates a household action.
