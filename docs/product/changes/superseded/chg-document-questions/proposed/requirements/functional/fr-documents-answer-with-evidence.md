---
id: FR-DOCUMENTS-ANSWER-WITH-EVIDENCE
type: functional-requirement
title: Answer document questions with current evidence
status: draft
derived-from:
- UC-DOCUMENTS-ASK-QUESTION
verification:
- id: CASE-1
  scenario: One upload exposes saved, processing, ready, partial or failed states without manual indexing.
- id: CASE-2
  scenario: Today, yesterday and an explicit date select the correct menu day; invitation date/time/place come from
    the right page.
- id: CASE-3
  scenario: A synopsis is metadata, not evidence that the full document is indexed; replacement, restriction and
    deletion fence answers.
- id: CASE-4
  scenario: A wedding invitation returns supported date, time and place with page references; a missing RSVP or
    gift detail is not invented.
- id: CASE-5
  scenario: Yesterday and an explicit date use the household civil calendar, including a month/year boundary; a
    scheduled menu is not presented as observed consumption.
- id: CASE-6
  scenario: A replaced, restricted or deleted document, or a changed group audience, fences in-flight answers and
    citations.
uses-terms: []
---

## Requirement

DomusMind MUST route admitted document questions through Telegram/Herd, distinguish processing readiness and evidence coverage, and recheck the current full audience and source revision before disclosure. Each supported fact MUST cite its original page. Missing evidence MUST remain missing rather than becoming an assertion that the document contains no such fact.

## Rationale

The family can verify an answer without managing extraction jobs or another chat surface.
