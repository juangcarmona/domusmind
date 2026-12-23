---
id: FR-PLATFORM-EVIDENCE-AND-RETRIEVAL
type: functional-requirement
title: Complete cited menu and invitation answers in the platform
status: draft
derived-from:
- UC-USE-FAMILY-PLATFORM
- CON-PRODUCT-CURRENT-SCOPE
verification:
- id: CASE-1
  scenario: One upload saves the original durably, then shows saved/processing/ready/partial/failed without manual
    indexing.
- id: CASE-2
  scenario: Today, yesterday and an explicit civil date select the correct menu day; a scan preserves page/table/date
    relationships and distinguishes planned meals from observed consumption.
- id: CASE-3
  scenario: Invitation date/time/place come from supported pages; absent facts stay absent and a synopsis never
    substitutes for indexed evidence.
- id: CASE-4
  scenario: Replacement, restriction, deletion or a changed audience fences work and delivery; retrieval readiness/coverage
    remains source-revision scoped.
---

## Requirement

Knowledge retrieval MUST distinguish durable originals, current authorized derived evidence, coverage, processing readiness and generated summaries. Every supported answer fact MUST retain source/revision/page provenance. Generic engine contracts MUST remain isolated from household business rules and enforce current scope before ranking. Revocation, deletion and retirement MUST fence in-flight answers and remain effective after rebuild or restore.

## Rationale

Complete the school-menu and scanned invitation journey through Telegram with current evidence, clear processing state and useful page citations. Tracking: [#438](https://github.com/juangcarmona/domusmind/issues/438)
