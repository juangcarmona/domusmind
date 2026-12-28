---
id: QR-DOCUMENT-ANSWER-QUALITY
type: quality-requirement
title: "Document answers are correct, and say when they cannot be"
status: draft
quality-attribute: correctness
applies-to:
  - UC-DOCUMENTS-ASK-QUESTION
verification:
  - scenario: "A set of questions in Spanish, reviewed by the owner, on menus, invitations, contracts, photos of paper and spreadsheets is run, and each answer is recorded as correct, incomplete, not found or wrong."
  - scenario: "The time from a file arriving to ready is recorded by kind and length."
---

## Requirement

A wrong fact MUST be treated as a more serious failure than "not found". Every fact in an answer MUST be supported by the place it cites.

## Measurement

Record correct, incomplete, not found and wrong answers separately, whether each citation supports its fact, and the time to ready.

**There is no baseline for Spanish or household documents.** The nearest measurement is search on English technical text, on 20 and 21 December 2026. For paraphrased questions the right passage was in the first five results at most 5 times out of 10. Everyday questions are usually paraphrases, so this is a risk. The owner agrees the questions and the thresholds before any claim is made.
