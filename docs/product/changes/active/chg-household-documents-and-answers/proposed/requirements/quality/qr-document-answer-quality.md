---
id: QR-DOCUMENT-ANSWER-QUALITY
type: quality-requirement
title: "Document answers are correct, and say when they cannot be"
status: draft
quality-attribute: correctness
applies-to:
  - UC-DOCUMENTS-ASK-QUESTION
verification:
  - scenario: "An owner-reviewed set of Spanish questions on menus, invitations and contracts, including scans, is run and each answer is recorded as correct, incomplete, not found or wrong."
  - scenario: "The time from saving a document to ready is recorded by page count and by whether it is a scan."
uses-terms:
  - TERM-EVIDENCE-CITATION
---

## Requirement

A wrong fact MUST be treated as a more serious failure than "not found". Every fact in an answer MUST be supported by the page it cites.

## Measurement

Record correct, incomplete, not found and wrong answers separately, whether each citation supports its fact, and the time from saving to ready.

**There is no baseline for Spanish or household documents.** The nearest measurement is search on English technical text on 20 and 21 December 2026, with labels the owner has not reviewed. For paraphrased questions, the right passage was in the first five results at most 5 times out of 10, with the current embedding model and no reranking. Everyday questions are usually paraphrases, so this is a risk. The owner agrees the question set and the thresholds before any claim is made. CHG-HOUSEHOLD-DOCUMENTS-AND-ANSWERS proposes values.
