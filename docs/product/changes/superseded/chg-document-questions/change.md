---
id: CHG-DOCUMENT-QUESTIONS
type: product-change
title: Answer questions about household documents
status: superseded
base-revision: e7f70fb07949b4c3e4195138ce92a2f4245a445d
operations:
  add:
  - UC-DOCUMENTS-ASK-QUESTION
  - FR-DOCUMENTS-ANSWER-WITH-EVIDENCE
  modify: []
  remove: []
---

## Problem

A saved PDF does not imply that every page is indexed or that the bot can answer a date-specific question. The long school menu currently exceeds the synopsis input budget; earlier passage and small-scan tests do not qualify that whole file.

## Intended Product Outcome

Members ask Herd in Telegram about authorized family documents without selecting a PDF or opening a second chat in DomusMind. Documents remains the web surface for upload, organization, processing state, metadata search and authenticated originals.

## Rationale

The owner selected Telegram and Herd as the conversational surface. A menu or invitation question should return a verifiable answer with little setup.

## Affected Product Areas

Document intake, indexing/extraction readiness, family-question admission and current page citations. Tracking: <https://github.com/juangcarmona/domusmind/issues/438>

## Open Questions

- Choose bounded page/layout processing and its retry/coverage contract with Herd; preserve the local route.
- Agree OCR/layout coverage and local work budgets; do not broaden disclosure or revive private files.

## Product Acceptance

- One upload exposes saved, processing, ready, partial or failed states without manual indexing.
- Today, yesterday and an explicit date select the correct menu day; invitation date/time/place come from the right page.
- A synopsis is metadata, not evidence that the full document is indexed; replacement, restriction and deletion fence answers.
- A wedding invitation returns supported ceremony date, time and place; absent facts stay absent. The menu states what was planned, not proof of what children actually ate.

## Out of Scope

A second web question/chat interface, autonomous household writes, generic Drive access and treating a short synopsis as indexed evidence.

## Consolidated planning

The owner selected one DomusMind platform and monorepo in [#442](https://github.com/juangcarmona/domusmind/issues/442). CHG-PLATFORM-CONSOLIDATION and its source map preserve and refine this proposal. Supersession does not mean every historical idea is accepted, implemented or removed from the current product.
